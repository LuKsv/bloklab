using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.3 (docs/MATH.md §3): a summing junction right before a block <c>G</c>; one of its inputs <c>z</c> is moved
/// behind the block, where it enters through a compensating block <c>G</c>: <c>G·(x ± z) = G·x ± G·z</c>. The input joins
/// the junction behind the block when there is one, otherwise a new junction is inserted there.
/// </summary>
public sealed class SumInputBehindBlockRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "sum-input-behind-block";

    /// <inheritdoc />
    public string Title => "Przeniesienie wejścia sumatora za blok";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            Wire? leaving = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(sum.Id));
            if (leaving is null || diagram.Elements.First(element => element.Id == leaving.To.ElementId) is not BlockElement block
                || diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(block.Id)) is not Wire behind
                || behind.To.ElementId == sum.Id)
            {
                continue;
            }

            IEnumerable<string> sources = diagram.Wires.Where(wire => wire.To.ElementId == sum.Id).Select(wire => wire.From.ElementId).Distinct(StringComparer.Ordinal);
            foreach (string source in sources)
            {
                yield return new RuleMatch(Id, [sum.Id, block.Id, source]);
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
        Wire moved = diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == source.Id);
        int movedIndex = moved.To.Index;
        SumInput movedInput = sum.Inputs[movedIndex];

        // The junction without the moved input; its other inputs keep their signals.
        List<SumInput> inputs = [];
        List<(PortRef From, int NewIndex)> others = [];
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            if (index == movedIndex)
            {
                continue;
            }

            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(sum.Id, index));
            if (wire is not null)
            {
                others.Add((wire.From, inputs.Count));
            }

            inputs.Add(sum.Inputs[index]);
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

        // Behind the block: join the junction there, or insert a new one on the wire.
        (string name, ReductionState named) = state.NextSubstituteName();
        Wire behind = diagram.Wires.First(wire => wire.From == PortRef.Out(block.Id));
        List<string> added = [];
        string behindId;
        int behindIndex;
        if (Find(diagram, behind.To.ElementId) is SumElement existing)
        {
            // G enters the junction behind with its own sign s: s·G·(x ± z) = s·G·x + (s·(±1))·G·z, so a minus there flips the moved sign.
            Sign sign = existing.Inputs[behind.To.Index].Sign == Sign.Minus
                ? (movedInput.Sign == Sign.Minus ? Sign.Plus : Sign.Minus)
                : movedInput.Sign;
            List<SumInput> grown = [.. existing.Inputs];
            behindIndex = grown.Count;
            grown.Add(new SumInput(sign, SumMergeRule.FreeSide(grown, Side.Top)));
            work = work.ReplaceElement(existing with { Inputs = [.. grown] });
            behindId = existing.Id;
        }
        else
        {
            GridPoint at = new(checked(block.Position.X + new ElementGeometry(block).Bounds.Width + 2), block.Position.Y + 1);
            work = work.Disconnect(behind.Id);
            work = work.AddElement(new SumElement(string.Empty, Naming.NextNodeName(diagram), at, [new SumInput(Sign.Plus, Side.Left), new SumInput(movedInput.Sign, Side.Top)], Orientation.Right));
            behindId = work.Elements[^1].Id;
            behindIndex = 1;
            work = work.Connect(PortRef.Out(block.Id), PortRef.In(behindId, 0)).Connect(PortRef.Out(behindId), behind.To);
            added.Add(behindId);
        }

        GridPoint position = ResultPlacement.CompensatorPosition(work, source.Id, behindId);
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        work = work.Connect(moved.From, PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), PortRef.In(behindId, behindIndex));
        added.Add(compensatorId);
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, state.TransferOf(block.Id), state.TextOf(block.Id));

        Element behindElement = Find(work, behindId);
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Wejście ").AddReference(source.Id, source.Name).AddText(" z ").AddReference(sum.Id, NodeLabel.Genitive(sum))
            .AddText(" przenosimy za blok ").AddReference(block.Id, block.Name).AddText(" do ").AddReference(behindId, NodeLabel.Genitive(behindElement))
            .AddText(" i dodajemy blok ").AddReference(compensatorId, name).AddText(" = ").AddText(block.Name).AddText(".");
        MathNode general = MathNode.EquationOf(new MathNode.Text("G·(x ± z)"), new MathNode.Text("G·x ± G·z"));
        MathNode compensator = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), MathNode.FromSymbol(new Symbol(block.Name)));
        return ReductionStepBuilder.Finish(this, state, match, after, description, [general, compensator], added, [], [sum.Id, behindId]);
    }

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
