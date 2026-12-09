using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.1 (docs/MATH.md §3): a pickoff node right after a block <c>G</c>; one of its branches (which takes <c>G·x</c>)
/// is moved before the block, where it takes <c>x</c>, and gets a compensating block <c>G</c>. It joins an existing node
/// before the block or a new one is inserted there.
/// </summary>
public sealed class BranchBeforeBlockRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "branch-before-block";

    /// <inheritdoc />
    public string Title => "Przeniesienie odgałęzienia przed blok";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (BranchElement branch in diagram.Elements.OfType<BranchElement>())
        {
            Wire? entering = diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(branch.Id));
            if (entering is null || diagram.Elements.First(element => element.Id == entering.From.ElementId) is not BlockElement block
                || !diagram.Wires.Any(wire => wire.To == PortRef.In(block.Id)))
            {
                continue;
            }

            Wire[] exits = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id))];
            if (exits.Length < 2)
            {
                continue;
            }

            foreach (string target in exits.Select(wire => wire.To.ElementId).Distinct(StringComparer.Ordinal))
            {
                yield return new RuleMatch(Id, [branch.Id, block.Id, target]);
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
        BlockElement block = (BlockElement)Find(diagram, match.ElementIds[1]);
        Element target = Find(diagram, match.ElementIds[2]);
        Wire exit = diagram.Wires.First(wire => wire.From == PortRef.Out(branch.Id) && wire.To.ElementId == target.Id);
        Wire intoBlock = diagram.Wires.First(wire => wire.To == PortRef.In(block.Id));
        Element source = Find(diagram, intoBlock.From.ElementId);

        (string name, ReductionState named) = state.NextSubstituteName();
        Diagram work = diagram.Disconnect(exit.Id);
        (work, BranchElement before, bool isNew) = BranchPoints.EnsureOn(work, source);
        GridPoint position = ResultPlacement.CompensatorPosition(work, before.Id, target.Id);
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        work = work.Connect(PortRef.Out(before.Id), PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), exit.To);
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, state.TransferOf(block.Id), state.TextOf(block.Id));

        RichTextBuilder description = new RichTextBuilder()
            .AddText("Odgałęzienie do ").AddReference(target.Id, target.Name).AddText(" bierze sygnał zza bloku ").AddReference(block.Id, block.Name)
            .AddText(". Przenosimy je przed ten blok i wstawiamy w nie blok ").AddReference(compensatorId, name).AddText(" o tej samej transmitancji.");
        List<MathNode> formulas =
        [
            MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), MathNode.FromSymbol(new Symbol(block.Name))),
        ];
        List<string> added = [compensatorId];
        if (isNew)
        {
            added.Add(before.Id);
        }

        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, added, [], [branch.Id]);
    }

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
