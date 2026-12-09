using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.4 (docs/MATH.md §3): a summing junction right behind a block <c>G</c>; one of its other inputs <c>z</c>
/// is moved before the block, where it enters through a compensating block <c>1/G</c>: <c>G·x ± z = G·(x ± z/G)</c>.
/// The input joins the junction before the block when there is one (and the block's signal enters with <c>+</c>),
/// otherwise a new junction is inserted there.
/// </summary>
public sealed class SumInputBeforeBlockRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "sum-input-before-block";

    /// <inheritdoc />
    public string Title => "Przeniesienie wejścia sumatora przed blok";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            foreach (Wire fromBlock in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
            {
                if (diagram.Elements.First(element => element.Id == fromBlock.From.ElementId) is not BlockElement block
                    || state.TransferOf(block.Id).IsZero
                    || !diagram.Wires.Any(wire => wire.To == PortRef.In(block.Id)))
                {
                    continue;
                }

                IEnumerable<string> sources = diagram.Wires
                    .Where(wire => wire.To.ElementId == sum.Id && wire != fromBlock)
                    .Select(wire => wire.From.ElementId)
                    .Where(id => id != block.Id)
                    .Distinct(StringComparer.Ordinal);
                foreach (string source in sources)
                {
                    yield return new RuleMatch(Id, [sum.Id, block.Id, source]);
                }
            }
        }
    }

    /// <inheritdoc />
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(match);
        Diagram diagram = state.Diagram;
        SumElement sum = (SumElement)Find(diagram, match.ElementIds[0]);
        BlockElement block = (BlockElement)Find(diagram, match.ElementIds[1]);
        Element source = Find(diagram, match.ElementIds[2]);
        Wire fromBlock = diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == block.Id);
        Wire moved = diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == source.Id && wire != fromBlock);
        SumInput movedInput = sum.Inputs[moved.To.Index];
        SumInput blockInput = sum.Inputs[fromBlock.To.Index];
        Wire intoBlock = diagram.Wires.First(wire => wire.To == PortRef.In(block.Id));
        Element before = Find(diagram, intoBlock.From.ElementId);
        bool join = before is SumElement && blockInput.Sign == Sign.Plus && diagram.Wires.Count(wire => wire.From == PortRef.Out(before.Id)) == 1;

        // The junction behind the block without the moved input; the block's input enters with + now.
        List<SumInput> inputs = [];
        List<(PortRef From, int NewIndex)> others = [];
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            if (index == moved.To.Index)
            {
                continue;
            }

            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(sum.Id, index));
            if (wire is not null)
            {
                others.Add((wire.From, inputs.Count));
            }

            inputs.Add(index == fromBlock.To.Index ? sum.Inputs[index] with { Sign = Sign.Plus } : sum.Inputs[index]);
        }

        Diagram work = diagram;
        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
        {
            work = work.Disconnect(wire.Id);
        }

        work = work.ReplaceElement(sum with { Inputs = [.. inputs] });
        foreach ((PortRef from, int newIndex) in others)
        {
            work = work.Connect(from, PortRef.In(sum.Id, newIndex));
        }

        (string name, ReductionState named) = state.NextSubstituteName();
        List<string> added = [];
        string beforeId;
        int beforeIndex;
        if (join)
        {
            SumElement existing = (SumElement)before;
            List<SumInput> grown = [.. existing.Inputs];
            beforeIndex = grown.Count;
            grown.Add(new SumInput(movedInput.Sign, SumMergeRule.FreeSide(grown, Side.Top)));
            work = work.ReplaceElement(existing with { Inputs = [.. grown] });
            beforeId = existing.Id;
        }
        else
        {
            GridPoint at = new(block.Position.X - 3, block.Position.Y + 1);
            work = work.Disconnect(intoBlock.Id);
            string sumName = Naming.NextSumName(work);
            work = ResultPlacement.Place(work, new SumElement(string.Empty, sumName, at, [new SumInput(blockInput.Sign, Side.Left), new SumInput(movedInput.Sign, Side.Top)], Orientation.Right), at);
            beforeId = work.Elements.OfType<SumElement>().Single(item => item.Name == sumName).Id;
            beforeIndex = 1;
            work = work.Connect(intoBlock.From, PortRef.In(beforeId, 0)).Connect(PortRef.Out(beforeId), PortRef.In(block.Id));
            added.Add(beforeId);
        }

        GridPoint position = ResultPlacement.CompensatorPosition(work, source.Id, beforeId);
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        work = work.Connect(moved.From, PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), PortRef.In(beforeId, beforeIndex));
        added.Add(compensatorId);
        RationalFunction inverse = RationalFunction.One / state.TransferOf(block.Id);
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, inverse, $"1/({state.TextOf(block.Id)})");

        RichTextBuilder description = new RichTextBuilder()
            .AddText("Wejście ").AddReference(source.Id, source.Name).AddText(" sumatora ").AddReference(sum.Id, sum.Name)
            .AddText(" przenosimy przed blok ").AddReference(block.Id, block.Name).AddText(" do sumatora ").AddReference(beforeId, Find(work, beforeId).Name)
            .AddText(" i wstawiamy w nie blok ").AddReference(compensatorId, name).AddText(" o transmitancji odwrotnej: 1/").AddText(block.Name).AddText(".");
        MathNode general = MathNode.EquationOf(new MathNode.Text("G·x ± z"), new MathNode.Text("G·(x ± z/G)"));
        MathNode compensator = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), DisplayBuilder.FromRational(inverse));
        return ReductionStepBuilder.Finish(this, state, match, after, description, [general, compensator], added, [], [sum.Id, beforeId]);
    }

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
