using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Feedback loop (docs/MATH.md §2.3): summing junction → main path <c>G</c> (or nothing, <c>G = 1</c>) → pickoff node →
/// feedback path <c>H</c> (or nothing, <c>H = 1</c>) → the same junction with sign σ. The loop becomes one block
/// <c>G / (1 − σ·G·H)</c> in place of the main path; the junction keeps its other inputs and the node its other outputs.
/// </summary>
public sealed class FeedbackRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "feedback";

    /// <inheritdoc />
    public string Title => "Sprzężenie zwrotne";

    private sealed record Loop(SumElement Sum, BlockElement? Main, BranchElement Branch, BlockElement? Feedback, Wire IntoSum)
    {
        public ImmutableArray<string> Ids =>
        [
            Sum.Id,
            Branch.Id,
            .. Main is null ? [] : new[] { Main.Id },
            .. Feedback is null ? [] : new[] { Feedback.Id },
        ];

        public Sign Sign => Sum.Inputs[IntoSum.To.Index].Sign;
    }

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Loops(state).Select(loop => new RuleMatch(Id, loop.Ids));
    }

    /// <inheritdoc />
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(match);
        Loop loop = Loops(state).FirstOrDefault(item => item.Ids.SequenceEqual(match.ElementIds))
            ?? throw new ArgumentException("The match does not fit the diagram.", nameof(match));
        Diagram diagram = state.Diagram;
        (string name, ReductionState named) = state.NextSubstituteName();
        RationalFunction transfer = Combined(state, loop)!;

        // Other inputs of the junction keep their signals; the feedback input goes.
        int removed = loop.IntoSum.To.Index;
        List<(PortRef From, int NewIndex)> others = [];
        List<SumInput> inputs = [];
        for (int index = 0; index < loop.Sum.Inputs.Length; index++)
        {
            if (index == removed)
            {
                continue;
            }

            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(loop.Sum.Id, index));
            if (wire is not null)
            {
                others.Add((wire.From, inputs.Count));
            }

            inputs.Add(loop.Sum.Inputs[index]);
        }

        Diagram work = diagram;
        if (loop.Main is not null)
        {
            work = work.RemoveElement(loop.Main.Id);
        }
        else
        {
            work = work.Disconnect(diagram.Wires.First(wire => wire.From == PortRef.Out(loop.Sum.Id)).Id);
        }

        if (loop.Feedback is not null)
        {
            work = work.RemoveElement(loop.Feedback.Id);
        }

        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == loop.Sum.Id && work.Wires.Any(item => item.Id == wire.Id)))
        {
            work = work.Disconnect(wire.Id);
        }

        work = work.ReplaceElement(loop.Sum with { Inputs = [.. inputs] });
        foreach ((PortRef from, int newIndex) in others)
        {
            work = work.Connect(from, PortRef.In(loop.Sum.Id, newIndex));
        }

        GridPoint position = loop.Main is not null
            ? ResultPlacement.ReplacementPosition(diagram, [loop.Main.Id])
            : ResultPlacement.CompensatorPosition(diagram, loop.Sum.Id, loop.Branch.Id);
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, loop.Main?.Orientation ?? Orientation.Right), position);
        string createdId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        work = work.Connect(PortRef.Out(loop.Sum.Id), PortRef.In(createdId)).Connect(PortRef.Out(createdId), PortRef.In(loop.Branch.Id));
        ReductionState after = named.WithDiagram(work).WithTransfer(createdId, transfer, Definition(state, loop));

        string g = loop.Main?.Name ?? "1";
        string h = loop.Feedback?.Name ?? "1";
        bool negative = loop.Sign == Sign.Minus;
        RichTextBuilder description = new RichTextBuilder()
            .AddText(loop.Feedback is null ? "Sygnał z węzła " : "Sygnał z węzła ").AddReference(loop.Branch.Id, loop.Branch.Name)
            .AddText(loop.Feedback is null ? " wraca prosto do sumatora " : " wraca przez blok ")
            .AddReference(loop.Feedback is null ? [loop.Sum.Id] : [loop.Feedback.Id, loop.Sum.Id], loop.Feedback is null ? loop.Sum.Name : $"{loop.Feedback.Name} do sumatora {loop.Sum.Name}")
            .AddText(negative ? " ze znakiem −: to ujemne sprzężenie zwrotne" : " ze znakiem +: to dodatnie sprzężenie zwrotne")
            .AddText(". Zastępujemy pętlę blokiem ").AddReference(createdId, name).AddText(".");
        string op = negative ? "+" : "-";
        MathNode general = MathNode.EquationOf(new MathNode.Text("G_z"), Parse($"G/(1 {op} G*H)"));
        MathNode substitution = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), Parse(Substituted(g, h, op)));
        MathNode result = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), DisplayBuilder.FromRational(transfer));
        List<MathNode> formulas = [general, substitution];
        if (TextFormatter.Format(result) != TextFormatter.Format(substitution))
        {
            formulas.Add(result);
        }

        List<string> removedIds = [];
        removedIds.AddRange(loop.Main is null ? [] : [loop.Main.Id]);
        removedIds.AddRange(loop.Feedback is null ? [] : [loop.Feedback.Id]);
        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, [createdId], removedIds, [loop.Sum.Id, loop.Branch.Id]);
    }

    // G/(1 ± G·H) with every operand written as its simplified transfer function; a missing path is left out.
    private static string Definition(ReductionState state, Loop loop)
    {
        string g = DefinitionOfMain(state, loop);
        string product = loop.Feedback is null ? $"({g})" : $"({g})*({state.TextOf(loop.Feedback.Id)})";
        return $"({g})/(1 {(loop.Sign == Sign.Minus ? "+" : "-")} {product})";
    }

    private static string DefinitionOfMain(ReductionState state, Loop loop) => loop.Main is null ? "1" : state.TextOf(loop.Main.Id);

    private static string Substituted(string g, string h, string op) =>
        g == "1" && h == "1" ? $"1/(1 {op} 1)" : g == "1" ? $"1/(1 {op} {h})" : h == "1" ? $"{g}/(1 {op} {g})" : $"{g}/(1 {op} {g}*{h})";

    private static MathNode Parse(string expression) => DisplayBuilder.FromExpr(ExprParser.Parse(expression).Value!);

    // G / (1 − σ·G·H) in atoms; null when the denominator is zero.
    private static RationalFunction? Combined(ReductionState state, Loop loop)
    {
        RationalFunction g = loop.Main is null ? RationalFunction.One : state.TransferOf(loop.Main.Id);
        RationalFunction h = loop.Feedback is null ? RationalFunction.One : state.TransferOf(loop.Feedback.Id);
        RationalFunction denominator = loop.Sign == Sign.Minus ? RationalFunction.One + (g * h) : RationalFunction.One - (g * h);
        return denominator.IsZero ? null : g / denominator;
    }

    private static IEnumerable<Loop> Loops(ReductionState state)
    {
        Diagram diagram = state.Diagram;
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            // Main path: nothing or one block, then a pickoff node.
            Wire? first = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(sum.Id));
            if (first is null)
            {
                continue;
            }

            Element next = diagram.Elements.First(element => element.Id == first.To.ElementId);
            BlockElement? main = null;
            if (next is BlockElement block)
            {
                main = block;
                Wire? afterBlock = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(block.Id));
                if (afterBlock is null)
                {
                    continue;
                }

                next = diagram.Elements.First(element => element.Id == afterBlock.To.ElementId);
            }

            if (next is not BranchElement branch)
            {
                continue;
            }

            foreach (Wire fromBranch in diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id)))
            {
                Element target = diagram.Elements.First(element => element.Id == fromBranch.To.ElementId);
                if (target is SumElement direct && direct.Id == sum.Id)
                {
                    Loop loop = new(sum, main, branch, null, fromBranch);
                    if (Combined(state, loop) is not null)
                    {
                        yield return loop;
                    }
                }
                else if (target is BlockElement feedback && feedback != main)
                {
                    Wire? back = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(feedback.Id));
                    if (back is not null && back.To.ElementId == sum.Id)
                    {
                        Loop loop = new(sum, main, branch, feedback, back);
                        if (Combined(state, loop) is not null)
                        {
                            yield return loop;
                        }
                    }
                }
            }
        }
    }
}
