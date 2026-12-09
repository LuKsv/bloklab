using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Parallel connection (docs/MATH.md §2.2): several branches of one pickoff node, each through a single block or just
/// a wire (gain 1), end in the same summing junction. They become one block <c>σ1·G1 + σ2·G2 + …</c> entering the
/// junction with a <c>+</c> sign.
/// </summary>
public sealed class ParallelRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "parallel";

    /// <inheritdoc />
    public string Title => "Połączenie równoległe";

    private sealed record Arm(Wire FromBranch, BlockElement? Block, Wire IntoSum);

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (BranchElement branch in state.Diagram.Elements.OfType<BranchElement>())
        {
            foreach (IGrouping<string, Arm> group in Arms(state.Diagram, branch).GroupBy(arm => arm.IntoSum.To.ElementId).Where(group => group.Count() >= 2))
            {
                yield return new RuleMatch(Id, [branch.Id, group.Key, .. group.Where(arm => arm.Block is not null).Select(arm => arm.Block!.Id)]);
            }
        }
    }

    /// <inheritdoc />
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(match);
        Diagram diagram = state.Diagram;
        BranchElement branch = (BranchElement)Find(diagram, match.ElementIds[0]);
        SumElement sum = (SumElement)Find(diagram, match.ElementIds[1]);
        Arm[] arms = [.. Arms(diagram, branch).Where(arm => arm.IntoSum.To.ElementId == sum.Id)];
        if (arms.Length < 2)
        {
            throw new ArgumentException("The match does not fit the diagram.", nameof(match));
        }

        (string name, ReductionState named) = state.NextSubstituteName();
        RationalFunction transfer = RationalFunction.Zero;
        List<string> terms = [];
        foreach (Arm arm in arms)
        {
            Sign sign = sum.Inputs[arm.IntoSum.To.Index].Sign;
            RationalFunction armTransfer = arm.Block is null ? RationalFunction.One : state.TransferOf(arm.Block.Id);
            transfer = sign == Sign.Plus ? transfer + armTransfer : transfer - armTransfer;
            string term = arm.Block?.Name ?? "1";
            terms.Add(terms.Count == 0 ? (sign == Sign.Plus ? term : $"-{term}") : $"{(sign == Sign.Plus ? "+" : "-")} {term}");
        }

        int kept = arms.Min(arm => arm.IntoSum.To.Index);
        HashSet<int> gone = [.. arms.Select(arm => arm.IntoSum.To.Index).Where(index => index != kept)];
        Diagram rewired = Rewire(diagram, branch, sum, arms, kept, gone, name, out string createdId);
        ReductionState after = named.WithDiagram(rewired).WithTransfer(createdId, transfer, Definition(state, arms, sum));

        BlockElement[] blocks = [.. arms.Where(arm => arm.Block is not null).Select(arm => arm.Block!)];
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Z węzła ").AddReference(branch.Id, branch.Name).AddText(arms.Length switch { 2 => " odchodzą dwie gałęzie", 3 => " odchodzą trzy gałęzie", 4 => " odchodzą cztery gałęzie", _ => $" odchodzi {arms.Length} gałęzi" })
            .AddText(", które kończą się w tym samym sumatorze ")
            .AddReference(sum.Id, sum.Name).AddText(". Łączymy je równolegle w jeden blok ").AddReference(createdId, name).AddText(".");
        string substituted = string.Join(' ', terms);
        MathNode substitution = MathNode.EquationOf(Name(name), DisplayBuilder.FromExpr(ExprParser.Parse(substituted).Value!));
        MathNode result = MathNode.EquationOf(Name(name), DisplayBuilder.FromRational(transfer));
        List<MathNode> formulas =
        [
            MathNode.EquationOf(new MathNode.Text("G"), new MathNode.Text("σ₁G₁ + σ₂G₂ + …")),
            substitution,
        ];
        if (TextFormatter.Format(result) != TextFormatter.Format(substitution))
        {
            formulas.Add(result);
        }

        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, [createdId], blocks.Select(block => block.Id), [sum.Id, branch.Id]);
    }

    // Sum of the arms with their signs, nothing simplified.
    private static string Definition(ReductionState state, Arm[] arms, SumElement sum)
    {
        List<string> terms = [];
        foreach (Arm arm in arms)
        {
            string term = arm.Block is null ? "1" : $"({state.TextOf(arm.Block.Id)})";
            bool plus = sum.Inputs[arm.IntoSum.To.Index].Sign == Sign.Plus;
            terms.Add(terms.Count == 0 ? (plus ? term : $"-{term}") : $"{(plus ? "+" : "-")} {term}");
        }

        return string.Join(' ', terms);
    }

    private static Diagram Rewire(Diagram diagram, BranchElement branch, SumElement sum, Arm[] arms, int kept, HashSet<int> gone, string name, out string createdId)
    {
        // The other inputs of the junction, with the port numbers they get once the merged ones are gone.
        List<(PortRef From, int NewIndex)> others = [];
        List<SumInput> inputs = [];
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            bool isArm = arms.Any(arm => arm.IntoSum.To.Index == index);
            if (isArm && gone.Contains(index))
            {
                continue;
            }

            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(sum.Id, index));
            if (!isArm && wire is not null)
            {
                others.Add((wire.From, inputs.Count));
            }

            inputs.Add(index == kept ? sum.Inputs[index] with { Sign = Sign.Plus } : sum.Inputs[index]);
        }

        Diagram work = diagram;
        foreach (BlockElement block in arms.Where(arm => arm.Block is not null).Select(arm => arm.Block!))
        {
            work = work.RemoveElement(block.Id);
        }

        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id && work.Wires.Any(item => item.Id == wire.Id)))
        {
            work = work.Disconnect(wire.Id);
        }

        work = work.ReplaceElement(sum with { Inputs = [.. inputs] });
        foreach ((PortRef from, int newIndex) in others)
        {
            work = work.Connect(from, PortRef.In(sum.Id, newIndex));
        }

        // The new block takes the place of the first block of the arms, or the middle of the stretch when there is none.
        BlockElement? first = arms.Select(arm => arm.Block).FirstOrDefault(block => block is not null);
        GridPoint position = first is not null
            ? ResultPlacement.ReplacementPosition(diagram, [first.Id])
            : ResultPlacement.CompensatorPosition(diagram, branch.Id, sum.Id);
        BlockElement created = new(string.Empty, name, position, null, first?.Orientation ?? Orientation.Right);
        work = ResultPlacement.Place(work, created, position);
        string id = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        createdId = id;
        work = work.Connect(PortRef.Out(branch.Id), PortRef.In(id));
        return work.Connect(PortRef.Out(id), PortRef.In(sum.Id, IndexAfter(kept, gone)));
    }

    // Port number of a surviving input after the merged ones are removed.
    private static int IndexAfter(int index, HashSet<int> gone) =>
        Enumerable.Range(0, index).Count(item => !gone.Contains(item));

    // Every way out of a pickoff node that reaches a summing junction through nothing or a single block.
    private static IEnumerable<Arm> Arms(Diagram diagram, BranchElement branch)
    {
        foreach (Wire fromBranch in diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id)))
        {
            Element next = Find(diagram, fromBranch.To.ElementId);
            if (next is SumElement)
            {
                yield return new Arm(fromBranch, null, fromBranch);
            }
            else if (next is BlockElement block)
            {
                Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(block.Id))];
                if (leaving.Length == 1 && Find(diagram, leaving[0].To.ElementId) is SumElement)
                {
                    yield return new Arm(fromBranch, block, leaving[0]);
                }
            }
        }
    }

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);

    private static MathNode Name(string name) => MathNode.FromSymbol(new Symbol(name));
}
