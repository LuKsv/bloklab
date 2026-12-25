// Kolekcje niezmienne; potem przestrzenie nazw algebry, układu i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Parallel connection (docs/MATH.md §2.2): several branches of one pickoff node, each through a single block or just
/// a wire (gain 1), end in the same summing junction. They become one block <c>σ1·G1 + σ2·G2 + …</c> entering the
/// junction with a <c>+</c> sign.
/// </summary>
// Reguła: połączenie równoległe G = σ₁G₁ + σ₂G₂ + …; realizuje IReductionRule.
public sealed class ParallelRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "parallel";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Połączenie równoległe";

    // Gałąź: przewód z rozgałęzienia, blok (albo brak), przewód do sumatora.
    private sealed record Arm(Wire FromBranch, BlockElement? Block, Wire IntoSum);

    /// <inheritdoc />
    // Szuka gałęzi z jednego rozgałęzienia do jednego sumatora.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dla każdego rozgałęzienia…
        foreach (BranchElement branch in state.Diagram.Elements.OfType<BranchElement>())
        {
            // …gałęzie pogrupowane po sumatorze (co najmniej dwie)…
            foreach (IGrouping<string, Arm> group in Arms(state.Diagram, branch).GroupBy(arm => arm.IntoSum.To.ElementId).Where(group => group.Count() >= 2))
            {
                // …dopasowanie.
                yield return new RuleMatch(Id, [branch.Id, group.Key, .. group.Where(arm => arm.Block is not null).Select(arm => arm.Block!.Id)]);
            }
        }
    }

    /// <inheritdoc />
    // Zastępuje gałęzie równoległe jednym blokiem.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Rozgałęzienie.
        BranchElement branch = (BranchElement)Find(diagram, match.ElementIds[0]);
        // Sumator.
        SumElement sum = (SumElement)Find(diagram, match.ElementIds[1]);
        // Gałęzie do tego sumatora.
        Arm[] arms = [.. Arms(diagram, branch).Where(arm => arm.IntoSum.To.ElementId == sum.Id)];
        // Mniej niż dwie…
        if (arms.Length < 2)
        {
            // …błąd programu.
            throw new ArgumentException("The match does not fit the diagram.", nameof(match));
        }

        // Nazwa zastępcza.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Suma transmitancji.
        RationalFunction transfer = RationalFunction.Zero;
        // Składniki podstawienia.
        List<string> terms = [];
        // Dla każdej gałęzi…
        foreach (Arm arm in arms)
        {
            // …znak wejścia…
            Sign sign = sum.Inputs[arm.IntoSum.To.Index].Sign;
            // …transmitancja (1, gdy bez bloku)…
            RationalFunction armTransfer = arm.Block is null ? RationalFunction.One : state.TransferOf(arm.Block.Id);
            // …dodajemy albo odejmujemy…
            transfer = sign == Sign.Plus ? transfer + armTransfer : transfer - armTransfer;
            // …nazwa…
            string term = arm.Block?.Name ?? "1";
            // …składnik ze znakiem.
            terms.Add(terms.Count == 0 ? (sign == Sign.Plus ? term : $"-{term}") : $"{(sign == Sign.Plus ? "+" : "-")} {term}");
        }

        // Zostające wejście sumatora.
        int kept = arms.Min(arm => arm.IntoSum.To.Index);
        // Usuwane wejścia.
        HashSet<int> gone = [.. arms.Select(arm => arm.IntoSum.To.Index).Where(index => index != kept)];
        // Nowe połączenia.
        Diagram rewired = Rewire(diagram, branch, sum, arms, kept, gone, name, out string createdId);
        // Stan z transmitancją.
        ReductionState after = named.WithDiagram(rewired).WithTransfer(createdId, transfer, Definition(state, arms, sum));

        // Bloki gałęzi.
        BlockElement[] blocks = [.. arms.Where(arm => arm.Block is not null).Select(arm => arm.Block!)];
        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Gałęzie z ").AddReference(branch.Id, NodeLabel.Genitive(branch)).AddText(" schodzą się w ")
            .AddReference(sum.Id, NodeLabel.Locative(sum)).AddText(": łączymy je równolegle w blok ").AddReference(createdId, name).AddText(".");
        // Tekst podstawienia.
        string substituted = string.Join(' ', terms);
        // Podstawienie.
        MathNode substitution = MathNode.EquationOf(Name(name), DisplayBuilder.FromExpr(ExprParser.Parse(substituted).Value!));
        // Wynik.
        MathNode result = MathNode.EquationOf(Name(name), DisplayBuilder.FromRational(transfer));
        // Wzory: ogólny i podstawienie.
        List<MathNode> formulas =
        [
            MathNode.EquationOf(new MathNode.Text("G"), new MathNode.Text("σ₁G₁ + σ₂G₂ + …")),
            substitution,
        ];
        // Wynik inny…
        if (TextFormatter.Format(result) != TextFormatter.Format(substitution))
        {
            // …dopisujemy.
            formulas.Add(result);
        }

        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, [createdId], blocks.Select(block => block.Id), [sum.Id, branch.Id]);
    }

    // Sum of the arms with their signs, nothing simplified.
    private static string Definition(ReductionState state, Arm[] arms, SumElement sum)
    {
        // Składniki.
        List<string> terms = [];
        // Dla każdej gałęzi…
        foreach (Arm arm in arms)
        {
            // …tekst…
            string term = arm.Block is null ? "1" : $"({state.TextOf(arm.Block.Id)})";
            // …znak…
            bool plus = sum.Inputs[arm.IntoSum.To.Index].Sign == Sign.Plus;
            // …składnik.
            terms.Add(terms.Count == 0 ? (plus ? term : $"-{term}") : $"{(plus ? "+" : "-")} {term}");
        }

        // Suma.
        return string.Join(' ', terms);
    }

    // Przebudowuje schemat: bez gałęzi, z nowym blokiem.
    private static Diagram Rewire(Diagram diagram, BranchElement branch, SumElement sum, Arm[] arms, int kept, HashSet<int> gone, string name, out string createdId)
    {
        // The other inputs of the junction, with the port numbers they get once the merged ones are gone.
        List<(PortRef From, int NewIndex)> others = [];
        // Nowe wejścia sumatora.
        List<SumInput> inputs = [];
        // Dla każdego wejścia…
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            // …czy z gałęzi…
            bool isArm = arms.Any(arm => arm.IntoSum.To.Index == index);
            // …usuwane…
            if (isArm && gone.Contains(index))
            {
                // …pomijamy.
                continue;
            }

            // …przewód…
            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(sum.Id, index));
            // …inne źródło…
            if (!isArm && wire is not null)
            {
                // …zapamiętujemy.
                others.Add((wire.From, inputs.Count));
            }

            // …wejście (zostające z plusem).
            inputs.Add(index == kept ? sum.Inputs[index] with { Sign = Sign.Plus } : sum.Inputs[index]);
        }

        // Kopia robocza.
        Diagram work = diagram;
        // Dla każdego bloku gałęzi…
        foreach (BlockElement block in arms.Where(arm => arm.Block is not null).Select(arm => arm.Block!))
        {
            // …usuwamy.
            work = work.RemoveElement(block.Id);
        }

        // Dla każdego starego przewodu do sumatora…
        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id && work.Wires.Any(item => item.Id == wire.Id)))
        {
            // …odłączamy.
            work = work.Disconnect(wire.Id);
        }

        // Sumator z nowymi wejściami.
        work = work.ReplaceElement(sum with { Inputs = [.. inputs] });
        // Dla każdego innego źródła…
        foreach ((PortRef from, int newIndex) in others)
        {
            // …podłączamy.
            work = work.Connect(from, PortRef.In(sum.Id, newIndex));
        }

        // The new block takes the place of the first block of the arms, or the middle of the stretch when there is none.
        BlockElement? first = arms.Select(arm => arm.Block).FirstOrDefault(block => block is not null);
        // Miejsce nowego bloku.
        GridPoint position = first is not null
            ? ResultPlacement.ReplacementPosition(diagram, [first.Id])
            : ResultPlacement.CompensatorPosition(diagram, branch.Id, sum.Id);
        // Nowy blok.
        BlockElement created = new(string.Empty, name, position, null, first?.Orientation ?? Orientation.Right);
        // Stawiamy.
        work = ResultPlacement.Place(work, created, position);
        // Jego id.
        string id = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        // Zwracamy id.
        createdId = id;
        // Z rozgałęzienia do bloku.
        work = work.Connect(PortRef.Out(branch.Id), PortRef.In(id));
        // Z bloku do sumatora.
        return work.Connect(PortRef.Out(id), PortRef.In(sum.Id, IndexAfter(kept, gone)));
    }

    // Port number of a surviving input after the merged ones are removed.
    private static int IndexAfter(int index, HashSet<int> gone) =>
        Enumerable.Range(0, index).Count(item => !gone.Contains(item));

    // Every way out of a pickoff node that reaches a summing junction through nothing or a single block.
    private static IEnumerable<Arm> Arms(Diagram diagram, BranchElement branch)
    {
        // Dla każdego wyjścia rozgałęzienia…
        foreach (Wire fromBranch in diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id)))
        {
            // …następny element…
            Element next = Find(diagram, fromBranch.To.ElementId);
            // …sumator…
            if (next is SumElement)
            {
                // …gałąź bez bloku.
                yield return new Arm(fromBranch, null, fromBranch);
            }
            // …blok…
            else if (next is BlockElement block)
            {
                // …jego wyjścia…
                Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(block.Id))];
                // …jedno, do sumatora…
                if (leaving.Length == 1 && Find(diagram, leaving[0].To.ElementId) is SumElement)
                {
                    // …gałąź z blokiem.
                    yield return new Arm(fromBranch, block, leaving[0]);
                }
            }
        }
    }

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);

    // Symbol z nazwy.
    private static MathNode Name(string name) => MathNode.FromSymbol(new Symbol(name));
}
