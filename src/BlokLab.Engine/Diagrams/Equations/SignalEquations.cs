// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds signal equations by tracing diagram inputs through branches and blocks.</summary>
// Równania sygnałów schematu: jedno na sumator i jedno na wyjście.
public sealed record SignalEquations(ImmutableArray<SignalEquation> Equations)
{
    /// <summary>Creates equations for every sum and output in stable main-path order.</summary>
    /// <param name="diagram">Diagram to convert.</param>
    /// <returns>Signal equations in presentation order.</returns>
    /// <exception cref="DiagramException">The diagram is invalid or a required signal source cannot be found.</exception>
    // Buduje równania ze schematu.
    public static SignalEquations Build(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Pierwszy błąd schematu…
        Issue? issue = DiagramValidator.Validate(diagram).FirstOrDefault(candidate => candidate.Severity == IssueSeverity.Error);
        // …jest…
        if (issue is not null)
        {
            // …wyjątek z opisem.
            throw new DiagramException(issue.Message);
        }

        // Sumatory w kolejności toru głównego.
        ImmutableArray<SumElement> sums = OrderSumsOnMainPath(diagram);
        // Wyjście, które nazywa sygnał danego źródła.
        Dictionary<string, OutputElement> outputsBySource = FindRepresentativeOutputs(diagram);
        // Nazwy sygnałów sumatorów.
        Dictionary<string, string> sumNames = AssignSumNames(diagram, sums, outputsBySource);
        // Równania.
        ImmutableArray<SignalEquation>.Builder equations = ImmutableArray.CreateBuilder<SignalEquation>();

        // Dla każdego sumatora…
        foreach (SumElement sum in sums)
        {
            // …składniki…
            ImmutableArray<SignalTerm>.Builder terms = ImmutableArray.CreateBuilder<SignalTerm>(sum.Inputs.Length);
            // …dla każdego wejścia…
            for (int inputIndex = 0; inputIndex < sum.Inputs.Length; inputIndex++)
            {
                // …śledzimy sygnał wstecz.
                terms.Add(TraceInput(diagram, sum.Id, inputIndex, sumNames, outputsBySource, tracedOutputId: null, sum.Inputs[inputIndex].Sign));
            }

            // …równanie sumatora.
            equations.Add(new SignalEquation(sumNames[sum.Id], sum.Id, terms.ToImmutable()));
        }

        // Dla każdego wyjścia…
        foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
        {
            // …jego składnik…
            SignalTerm term = TraceInput(diagram, output.Id, 0, sumNames, outputsBySource, output.Id, Sign.Plus);
            // …wyjście wprost z sumatora o tej samej nazwie…
            if (term.SourceElementId is not null
                && sumNames.TryGetValue(term.SourceElementId, out string? sumName)
                && term.Gain.IsOne
                && sumName == output.Name)
            {
                // …nie powtarzamy równania.
                continue;
            }

            // …równanie wyjścia.
            equations.Add(new SignalEquation(output.Name, output.Id, [term]));
        }

        // Wynik.
        return new SignalEquations(equations.ToImmutable());
    }

    // Sumatory po kolei wzdłuż pierwszej drogi od wejścia do wyjścia.
    private static ImmutableArray<SumElement> OrderSumsOnMainPath(Diagram diagram)
    {
        // Wszystkie sumatory.
        ImmutableArray<SumElement> sums = [.. diagram.Elements.OfType<SumElement>()];
        // Mniej niż dwa albo brak wejścia lub wyjścia…
        if (sums.Length < 2
            || diagram.Elements.OfType<InputElement>().FirstOrDefault() is not InputElement input
            || diagram.Elements.OfType<OutputElement>().FirstOrDefault() is not OutputElement output)
        {
            // …bez zmian.
            return sums;
        }

        // Graf.
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input.Name, output.Name);
        // Źródło.
        SignalFlowNode source = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Source);
        // Ujście.
        SignalFlowNode sink = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Sink);
        // Droga.
        List<string> path = [];
        // Odwiedzone.
        HashSet<string> visited = new(StringComparer.Ordinal);
        // Brak drogi…
        if (!FindFirstPath(graph, source.Id, sink.Id, visited, path))
        {
            // …bez zmian.
            return sums;
        }

        // Sumatory po id.
        Dictionary<string, SumElement> byId = sums.ToDictionary(sum => sum.Id, StringComparer.Ordinal);
        // Wynik.
        ImmutableArray<SumElement>.Builder ordered = ImmutableArray.CreateBuilder<SumElement>(sums.Length);
        // Dodane.
        HashSet<string> added = new(StringComparer.Ordinal);
        // Węzły drogi po kolei…
        foreach (string nodeId in path)
        {
            // …sumator, jeszcze nie dodany…
            if (byId.TryGetValue(nodeId, out SumElement? sum) && added.Add(sum.Id))
            {
                // …dodajemy.
                ordered.Add(sum);
            }
        }

        // Pozostałe sumatory…
        foreach (SumElement sum in sums)
        {
            // …nie dodane…
            if (added.Add(sum.Id))
            {
                // …na koniec.
                ordered.Add(sum);
            }
        }

        // Wynik.
        return ordered.ToImmutable();
    }

    // Pierwsza droga w głąb; zwraca, czy doszła do celu.
    private static bool FindFirstPath(
        SignalFlowGraph graph,
        string currentNodeId,
        string destinationNodeId,
        HashSet<string> visited,
        List<string> path)
    {
        // Już odwiedzony…
        if (!visited.Add(currentNodeId))
        {
            // …nie.
            return false;
        }

        // Na drogę.
        path.Add(currentNodeId);
        // Cel…
        if (currentNodeId == destinationNodeId)
        {
            // …tak.
            return true;
        }

        // Dla każdej gałęzi…
        foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
        {
            // …dalej, sukces…
            if (FindFirstPath(graph, branch.ToNodeId, destinationNodeId, visited, path))
            {
                // …tak.
                return true;
            }
        }

        // Cofamy węzeł.
        path.RemoveAt(path.Count - 1);
        // Zwalniamy go.
        visited.Remove(currentNodeId);
        // Nie.
        return false;
    }

    // Several outputs may read one signal (through branches). The first of them in diagram order names the signal;
    // the others get the equation "W = Y", so no two equations define each other in a circle.
    private static Dictionary<string, OutputElement> FindRepresentativeOutputs(Diagram diagram)
    {
        // Słownik.
        Dictionary<string, OutputElement> outputs = new(StringComparer.Ordinal);
        // Dla każdego wyjścia…
        foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
        {
            // …źródło…
            if (diagram.SignalSource(output.Id, 0) is Element source)
            {
                // …pierwsze wyjście wygrywa.
                outputs.TryAdd(source.Id, output);
            }
        }

        // Wynik.
        return outputs;
    }

    // Nazwy sygnałów sumatorów: wyjście, napis przewodu albo E1, E2…
    private static Dictionary<string, string> AssignSumNames(
        Diagram diagram,
        ImmutableArray<SumElement> sums,
        Dictionary<string, OutputElement> outputsBySource)
    {
        // Słownik.
        Dictionary<string, string> names = new(StringComparer.Ordinal);
        // Zajęte nazwy.
        HashSet<string> usedNames = diagram.Elements.Select(element => element.Name).ToHashSet(StringComparer.Ordinal);
        // Następny numer E.
        int nextIndex = 1;

        // Dla każdego sumatora…
        foreach (SumElement sum in sums)
        {
            // …wyjście wprost…
            OutputElement? directOutput = outputsBySource.GetValueOrDefault(sum.Id);
            // …napis przewodu (gdy brak wyjścia)…
            string? label = directOutput is null ? FindSignalLabel(diagram, sum.Id) : null;
            // …jest wyjście…
            if (directOutput is not null)
            {
                // …nazwa wyjścia…
                names.Add(sum.Id, directOutput.Name);
                // …zajęta…
                usedNames.Add(directOutput.Name);
                // …dalej.
                continue;
            }

            // A label that already names another element or signal would merge two different signals.
            if (!string.IsNullOrWhiteSpace(label) && usedNames.Add(label))
            {
                // …napis…
                names.Add(sum.Id, label);
                // …dalej.
                continue;
            }

            // …nazwa generowana…
            string generated;
            // …powtarzamy…
            do
            {
                // …następna E…
                generated = $"E{nextIndex++}";
            }
            // …aż wolna.
            while (!usedNames.Add(generated));

            // …zapisujemy.
            names.Add(sum.Id, generated);
        }

        // Wynik.
        return names;
    }

    // Napis na przewodzie wychodzącym z elementu (przez rozgałęzienia).
    private static string? FindSignalLabel(Diagram diagram, string sourceElementId)
    {
        // Kolejka przewodów.
        Queue<Wire> pending = new(diagram.OutgoingWires(PortRef.Out(sourceElementId)));
        // Odwiedzone rozgałęzienia.
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        // Dopóki są przewody…
        while (pending.TryDequeue(out Wire? wire))
        {
            // …ma napis…
            if (!string.IsNullOrWhiteSpace(wire.Label))
            {
                // …zwracamy.
                return wire.Label;
            }

            // …rozgałęzienie po raz pierwszy…
            if (FindElement(diagram, wire.To.ElementId) is BranchElement branch && visitedBranches.Add(branch.Id))
            {
                // …jego przewody…
                foreach (Wire outgoing in diagram.OutgoingWires(PortRef.Out(branch.Id)))
                {
                    // …do kolejki.
                    pending.Enqueue(outgoing);
                }
            }
        }

        // Brak napisu.
        return null;
    }

    // Składnik równania: wstecz od wejścia elementu do źródła sygnału.
    private static SignalTerm TraceInput(
        Diagram diagram,
        string targetElementId,
        int inputIndex,
        IReadOnlyDictionary<string, string> sumNames,
        IReadOnlyDictionary<string, OutputElement> outputsBySource,
        string? tracedOutputId,
        Sign sign)
    {
        // Przewody (od końca).
        ImmutableArray<string>.Builder reverseWireIds = ImmutableArray.CreateBuilder<string>();
        // Bloki (od końca).
        ImmutableArray<Symbol>.Builder reverseBlocks = ImmutableArray.CreateBuilder<Symbol>();
        // Odwiedzone rozgałęzienia.
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        // Przewód do wejścia.
        Wire? wire = diagram.IncomingWire(PortRef.In(targetElementId, inputIndex));

        // Dopóki jest przewód…
        while (wire is not null)
        {
            // …zapisujemy…
            reverseWireIds.Add(wire.Id);
            // …źródło…
            Element source = FindElement(diagram, wire.From.ElementId);
            // …rozgałęzienie…
            if (source is BranchElement branch)
            {
                // The signal is named after the output that reads it (E1 = U − H1·Y), except in that output's own equation.
                OutputElement? aliasedOutput = diagram.SignalSource(branch.Id, 0) is Element signal
                    && outputsBySource.TryGetValue(signal.Id, out OutputElement? reader)
                    && reader.Id != tracedOutputId
                    ? reader
                    : null;
                // …sygnał nazwany wyjściem…
                if (aliasedOutput is not null)
                {
                    // …składnik od tego wyjścia.
                    return CreateTerm(aliasedOutput.Name, aliasedOutput.Id, reverseBlocks, sign, reverseWireIds);
                }

                // …drugi raz…
                if (!visitedBranches.Add(branch.Id))
                {
                    // …zamknięty łańcuch: błąd.
                    throw new DiagramException("Nie można zbudować równań: węzły zaczepowe tworzą zamknięty łańcuch.");
                }

                // …przed rozgałęzienie…
                wire = diagram.IncomingWire(PortRef.In(branch.Id));
                // …dalej.
                continue;
            }

            // …blok…
            if (source is BlockElement block)
            {
                // …do wzmocnienia…
                reverseBlocks.Add(new Symbol(block.Name));
                // …przed blok…
                wire = diagram.IncomingWire(PortRef.In(block.Id));
                // …dalej.
                continue;
            }

            // …nazwa źródła…
            string sourceName = source switch
            {
                // …wejście…
                InputElement input => input.Name,
                // …sumator…
                SumElement sum => sumNames[sum.Id],
                // …inne: błąd.
                _ => throw new DiagramException($"Nie można ustalić źródła sygnału dla elementu „{source.Name}”."),
            };
            // …składnik.
            return CreateTerm(sourceName, source.Id, reverseBlocks, sign, reverseWireIds);
        }

        // Brak źródła: błąd.
        throw new DiagramException("Nie można zbudować równania: wejście elementu nie ma źródła sygnału.");
    }

    // Składnik z zebranych bloków i przewodów.
    private static SignalTerm CreateTerm(
        string sourceName,
        string? sourceElementId,
        ImmutableArray<Symbol>.Builder reverseBlocks,
        Sign sign,
        ImmutableArray<string>.Builder reverseWireIds)
    {
        // Wzmocnienie: iloczyn bloków.
        Monomial gain = Monomial.FromFactors(reverseBlocks.Select(block => (block, 1)));
        // Składnik (przewody w kolejności).
        return new SignalTerm(sourceName, sourceElementId, gain, sign, [.. reverseWireIds.ToImmutable().Reverse()]);
    }

    // Element po id albo błąd.
    private static Element FindElement(Diagram diagram, string elementId) => diagram.Elements.FirstOrDefault(element => element.Id == elementId)
        ?? throw new DiagramException($"Nie znaleziono elementu schematu o Id „{elementId}”.");
}
