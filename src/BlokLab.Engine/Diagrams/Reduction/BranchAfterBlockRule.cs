using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.2 (docs/MATH.md §3): a pickoff node right before a block <c>G</c>; one of its other branches (which takes
/// <c>x</c>) is moved behind the block, where it takes <c>G·x</c>, and gets a compensating block <c>1/G</c>. It joins an
/// existing node behind the block or a new one is inserted there.
/// </summary>
public sealed class BranchAfterBlockRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "branch-after-block";

    /// <inheritdoc />
    public string Title => "Przeniesienie odgałęzienia za blok";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (BranchElement branch in diagram.Elements.OfType<BranchElement>())
        {
            Wire[] exits = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id))];
            if (exits.Length < 2)
            {
                continue;
            }

            foreach (Wire toBlock in exits)
            {
                if (diagram.Elements.First(element => element.Id == toBlock.To.ElementId) is not BlockElement block
                    || state.TransferOf(block.Id).IsZero
                    || !diagram.Wires.Any(wire => wire.From == PortRef.Out(block.Id)))
                {
                    continue;
                }

                foreach (string target in exits.Where(wire => wire != toBlock).Select(wire => wire.To.ElementId).Distinct(StringComparer.Ordinal))
                {
                    if (target != block.Id)
                    {
                        yield return new RuleMatch(Id, [branch.Id, block.Id, target]);
                    }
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
        BranchElement branch = (BranchElement)Find(diagram, match.ElementIds[0]);
        BlockElement block = (BlockElement)Find(diagram, match.ElementIds[1]);
        Element target = Find(diagram, match.ElementIds[2]);
        Wire exit = diagram.Wires.First(wire => wire.From == PortRef.Out(branch.Id) && wire.To.ElementId == target.Id);

        (string name, ReductionState named) = state.NextSubstituteName();
        Diagram work = diagram.Disconnect(exit.Id);
        (work, BranchElement behind, bool isNew) = BranchPoints.EnsureOn(work, block);
        GridPoint position = ResultPlacement.CompensatorPosition(work, behind.Id, target.Id);
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        work = work.Connect(PortRef.Out(behind.Id), PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), exit.To);
        RationalFunction inverse = RationalFunction.One / state.TransferOf(block.Id);
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, inverse, $"1/({state.TextOf(block.Id)})");

        RichTextBuilder description = new RichTextBuilder()
            .AddText("Odgałęzienie do ").AddReference(target.Id, target.Name).AddText(" bierze sygnał sprzed bloku ").AddReference(block.Id, block.Name)
            .AddText(". Przenosimy je za ten blok i wstawiamy w nie blok ").AddReference(compensatorId, name).AddText(" o transmitancji odwrotnej: 1/").AddText(block.Name).AddText(".");
        MathNode formula = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), DisplayBuilder.FromRational(inverse));
        List<string> added = [compensatorId];
        if (isNew)
        {
            added.Add(behind.Id);
        }

        return ReductionStepBuilder.Finish(this, state, match, after, description, [formula], added, [], [branch.Id]);
    }

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
