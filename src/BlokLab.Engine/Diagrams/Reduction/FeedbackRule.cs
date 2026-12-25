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
/// Feedback loop (docs/MATH.md §2.3): summing junction → main path <c>G</c> (or nothing, <c>G = 1</c>) → pickoff node →
/// feedback path <c>H</c> (or nothing, <c>H = 1</c>) → the same junction with sign σ. The loop becomes one block
/// <c>G / (1 − σ·G·H)</c> in place of the main path; the junction keeps its other inputs and the node its other outputs.
/// </summary>
// Reguła: sprzężenie zwrotne G/(1 ± G·H); realizuje IReductionRule.
public sealed class FeedbackRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "feedback";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Sprzężenie zwrotne";

    // Pętla: sumator, blok toru (albo brak), rozgałęzienie, blok sprzężenia (albo brak), przewód do sumatora.
    internal sealed record Loop(SumElement Sum, BlockElement? Main, BranchElement Branch, BlockElement? Feedback, Wire IntoSum)
    {
        // Id elementów pętli.
        public ImmutableArray<string> Ids =>
        [
            Sum.Id,
            Branch.Id,
            .. Main is null ? [] : new[] { Main.Id },
            .. Feedback is null ? [] : new[] { Feedback.Id },
        ];

        // Znak wejścia sprzężenia.
        public Sign Sign => Sum.Inputs[IntoSum.To.Index].Sign;
    }

    /// <inheritdoc />
    // Wszystkie pętle w schemacie.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowania.
        return Loops(state).Select(loop => new RuleMatch(Id, loop.Ids));
    }

    /// <inheritdoc />
    // Zastępuje pętlę jednym blokiem.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Pętla albo błąd.
        Loop loop = Loops(state).FirstOrDefault(item => item.Ids.SequenceEqual(match.ElementIds))
            ?? throw new ArgumentException("The match does not fit the diagram.", nameof(match));
        // Schemat.
        Diagram diagram = state.Diagram;
        // Nazwa zastępcza.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Transmitancja pętli.
        RationalFunction transfer = Combined(state, loop)!;

        // Other inputs of the junction keep their signals; the feedback input goes.
        int removed = loop.IntoSum.To.Index;
        // Pozostałe źródła.
        List<(PortRef From, int NewIndex)> others = [];
        // Nowe wejścia.
        List<SumInput> inputs = [];
        // Dla każdego wejścia…
        for (int index = 0; index < loop.Sum.Inputs.Length; index++)
        {
            // …sprzężenie…
            if (index == removed)
            {
                // …pomijamy.
                continue;
            }

            // …przewód…
            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(loop.Sum.Id, index));
            // …jest…
            if (wire is not null)
            {
                // …zapamiętujemy.
                others.Add((wire.From, inputs.Count));
            }

            // …wejście zostaje.
            inputs.Add(loop.Sum.Inputs[index]);
        }

        // Kopia robocza.
        Diagram work = diagram;
        // Jest blok toru…
        if (loop.Main is not null)
        {
            // …usuwamy.
            work = work.RemoveElement(loop.Main.Id);
        }
        // Brak…
        else
        {
            // …odłączamy wyjście sumatora.
            work = work.Disconnect(diagram.Wires.First(wire => wire.From == PortRef.Out(loop.Sum.Id)).Id);
        }

        // Jest blok sprzężenia…
        if (loop.Feedback is not null)
        {
            // …usuwamy.
            work = work.RemoveElement(loop.Feedback.Id);
        }

        // Dla każdego starego przewodu do sumatora…
        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == loop.Sum.Id && work.Wires.Any(item => item.Id == wire.Id)))
        {
            // …odłączamy.
            work = work.Disconnect(wire.Id);
        }

        // Sumator bez wejścia sprzężenia.
        work = work.ReplaceElement(loop.Sum with { Inputs = [.. inputs] });
        // Dla każdego źródła…
        foreach ((PortRef from, int newIndex) in others)
        {
            // …podłączamy.
            work = work.Connect(from, PortRef.In(loop.Sum.Id, newIndex));
        }

        // Miejsce nowego bloku.
        GridPoint position = loop.Main is not null
            ? ResultPlacement.ReplacementPosition(diagram, [loop.Main.Id])
            : ResultPlacement.CompensatorPosition(diagram, loop.Sum.Id, loop.Branch.Id);
        // Stawiamy.
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, loop.Main?.Orientation ?? Orientation.Right), position);
        // Jego id.
        string createdId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        // Łączymy: sumator, blok, rozgałęzienie.
        work = work.Connect(PortRef.Out(loop.Sum.Id), PortRef.In(createdId)).Connect(PortRef.Out(createdId), PortRef.In(loop.Branch.Id));
        // Stan z transmitancją.
        ReductionState after = named.WithDiagram(work).WithTransfer(createdId, transfer, Definition(state, loop));

        // Nazwa G.
        string g = loop.Main?.Name ?? "1";
        // Nazwa H.
        string h = loop.Feedback?.Name ?? "1";
        // Czy sprzężenie ujemne.
        bool negative = loop.Sign == Sign.Minus;
        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Pętla: z ").AddReference(loop.Branch.Id, NodeLabel.Genitive(loop.Branch))
            .AddText(loop.Feedback is null ? " wraca do " : " przez blok ")
            .AddReference(loop.Feedback is null ? [loop.Sum.Id] : [loop.Feedback.Id, loop.Sum.Id], loop.Feedback is null ? NodeLabel.Genitive(loop.Sum) : $"{loop.Feedback.Name} do {NodeLabel.Genitive(loop.Sum)}")
            .AddText(negative ? " ze znakiem − (ujemne sprzężenie zwrotne)" : " ze znakiem + (dodatnie sprzężenie zwrotne)")
            .AddText(". Zastępujemy ją blokiem ").AddReference(createdId, name).AddText(".");
        // Znak w mianowniku.
        string op = negative ? "+" : "-";
        // Wzór ogólny.
        MathNode general = MathNode.EquationOf(new MathNode.Text("G_z"), Parse($"G/(1 {op} G*H)"));
        // Podstawienie.
        MathNode substitution = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), Parse(Substituted(g, h, op)));
        // Wynik.
        MathNode result = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), DisplayBuilder.FromRational(transfer));
        // Wzory.
        List<MathNode> formulas = [general, substitution];
        // Wynik inny…
        if (TextFormatter.Format(result) != TextFormatter.Format(substitution))
        {
            // …dopisujemy.
            formulas.Add(result);
        }

        // Usunięte.
        List<string> removedIds = [];
        // Blok toru.
        removedIds.AddRange(loop.Main is null ? [] : [loop.Main.Id]);
        // Blok sprzężenia.
        removedIds.AddRange(loop.Feedback is null ? [] : [loop.Feedback.Id]);
        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, [createdId], removedIds, [loop.Sum.Id, loop.Branch.Id]);
    }

    // G/(1 ± G·H) with every operand written as its simplified transfer function; a missing path is left out.
    private static string Definition(ReductionState state, Loop loop)
    {
        // G.
        string g = DefinitionOfMain(state, loop);
        // G·H.
        string product = loop.Feedback is null ? $"({g})" : $"({g})*({state.TextOf(loop.Feedback.Id)})";
        // Wzór.
        return $"({g})/(1 {(loop.Sign == Sign.Minus ? "+" : "-")} {product})";
    }

    // Tekst G.
    private static string DefinitionOfMain(ReductionState state, Loop loop) => loop.Main is null ? "1" : state.TextOf(loop.Main.Id);

    // Wzór z nazwami (bez zbędnych jedynek).
    private static string Substituted(string g, string h, string op) =>
        g == "1" && h == "1" ? $"1/(1 {op} 1)" : g == "1" ? $"1/(1 {op} {h})" : h == "1" ? $"{g}/(1 {op} {g})" : $"{g}/(1 {op} {g}*{h})";

    // Wzór z tekstu.
    private static MathNode Parse(string expression) => DisplayBuilder.FromExpr(ExprParser.Parse(expression).Value!);

    // G / (1 − σ·G·H) in atoms; null when the denominator is zero.
    private static RationalFunction? Combined(ReductionState state, Loop loop)
    {
        // G (1, gdy brak).
        RationalFunction g = loop.Main is null ? RationalFunction.One : state.TransferOf(loop.Main.Id);
        // H (1, gdy brak).
        RationalFunction h = loop.Feedback is null ? RationalFunction.One : state.TransferOf(loop.Feedback.Id);
        // Mianownik.
        RationalFunction denominator = loop.Sign == Sign.Minus ? RationalFunction.One + (g * h) : RationalFunction.One - (g * h);
        // Wynik albo null.
        return denominator.IsZero ? null : g / denominator;
    }

    // Szuka pętli w schemacie.
    internal static IEnumerable<Loop> Loops(ReductionState state)
    {
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego sumatora z co najmniej dwoma wejściami…
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            // Main path: nothing or one block, then a pickoff node.
            Wire? first = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(sum.Id));
            // …brak…
            if (first is null)
            {
                // …dalej.
                continue;
            }

            // …następny element…
            Element next = diagram.Elements.First(element => element.Id == first.To.ElementId);
            // …blok toru…
            BlockElement? main = null;
            // …jest blok…
            if (next is BlockElement block)
            {
                // …zapamiętujemy…
                main = block;
                // …przewód za nim…
                Wire? afterBlock = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(block.Id));
                // …brak…
                if (afterBlock is null)
                {
                    // …dalej.
                    continue;
                }

                // …element za blokiem.
                next = diagram.Elements.First(element => element.Id == afterBlock.To.ElementId);
            }

            // …nie rozgałęzienie…
            if (next is not BranchElement branch)
            {
                // …dalej.
                continue;
            }

            // …dla każdego wyjścia rozgałęzienia…
            foreach (Wire fromBranch in diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id)))
            {
                // …cel…
                Element target = diagram.Elements.First(element => element.Id == fromBranch.To.ElementId);
                // …prosto do sumatora…
                if (target is SumElement direct && direct.Id == sum.Id)
                {
                    // …pętla bez H…
                    Loop loop = new(sum, main, branch, null, fromBranch);
                    // …mianownik niezerowy…
                    if (Combined(state, loop) is not null)
                    {
                        // …zwracamy.
                        yield return loop;
                    }
                }
                // …blok sprzężenia…
                else if (target is BlockElement feedback && feedback != main)
                {
                    // …przewód za nim…
                    Wire? back = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(feedback.Id));
                    // …wraca do sumatora…
                    if (back is not null && back.To.ElementId == sum.Id)
                    {
                        // …pętla z H…
                        Loop loop = new(sum, main, branch, feedback, back);
                        // …mianownik niezerowy…
                        if (Combined(state, loop) is not null)
                        {
                            // …zwracamy.
                            yield return loop;
                        }
                    }
                }
            }
        }
    }
}
