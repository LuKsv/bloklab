using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Tidying after every rule (docs/MATH.md §8, point 2), part of the same step: removes a summing junction with one
/// <c>+</c> input, a block whose transfer function is 1 and a pickoff node with one way out, merges neighbouring
/// pickoff nodes, and gets rid of a junction with one <c>−</c> input (moving its sign to another junction when only
/// blocks lie between, otherwise by a block −1). The transfer function from every input to every output is unchanged.
/// </summary>
public static class ReductionCleanup
{
    /// <summary>Tidies the state until nothing is left to tidy.</summary>
    public static CleanupResult Run(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ReductionState current = state;
        List<CleanupAction> actions = [];
        List<string> added = [];
        List<string> removed = [];
        List<string> changed = [];
        int limit = 8 + (4 * state.Diagram.Elements.Length);
        for (int round = 0; round < limit; round++)
        {
            Change? change = FirstChange(current);
            if (change is null)
            {
                break;
            }

            current = change.State;
            actions.Add(change.Action);
            added.AddRange(change.Added);
            removed.AddRange(change.Removed);
            changed.AddRange(change.Changed);
        }

        // An element added and removed again within the same tidying is not shown at all.
        string[] transient = [.. added.Intersect(removed, StringComparer.Ordinal)];
        return new CleanupResult(
            current,
            [.. actions],
            [.. added.Except(transient, StringComparer.Ordinal)],
            [.. removed.Except(transient, StringComparer.Ordinal)],
            [.. changed.Distinct(StringComparer.Ordinal).Except(removed, StringComparer.Ordinal)]);
    }

    private sealed record Change(ReductionState State, CleanupAction Action, string[] Added, string[] Removed, string[] Changed);

    private static Change? FirstChange(ReductionState state)
    {
        Diagram diagram = state.Diagram;
        foreach (Element element in diagram.Elements)
        {
            Change? change = element switch
            {
                SumElement { Inputs.Length: 1 } sum => sum.Inputs[0].Sign == Sign.Plus ? RemoveSingle(state, sum, "single-plus-sum", $"Sumator {NodeLabel.Number(sum)} ma jedno wejście ze znakiem +, więc go usuwamy.") : MinusSum(state, sum),
                BlockElement block when state.Transfers.TryGetValue(block.Id, out RationalFunction? transfer) && transfer == RationalFunction.One =>
                    RemoveSingle(state, block, "unit-block", $"Blok {block.Name} ma transmitancję 1, więc go usuwamy."),
                BranchElement branch => TidyBranch(state, branch),
                _ => null,
            };
            if (change is not null)
            {
                return change;
            }
        }

        return null;
    }

    private static Change? TidyBranch(ReductionState state, BranchElement branch)
    {
        Diagram diagram = state.Diagram;
        int exits = diagram.Wires.Count(wire => wire.From.ElementId == branch.Id);
        Wire? entering = diagram.Wires.FirstOrDefault(wire => wire.To.ElementId == branch.Id);
        if (exits == 1)
        {
            return RemoveSingle(state, branch, "single-output-branch", $"Węzeł {NodeLabel.Number(branch)} ma jedno wyjście, więc go usuwamy.");
        }

        if (exits > 1 && entering is not null && diagram.Elements.Single(element => element.Id == entering.From.ElementId) is BranchElement previous)
        {
            return RemoveSingle(state, branch, "merged-branches", $"Węzły {NodeLabel.Number(previous)} i {NodeLabel.Number(branch)} stoją jeden za drugim, więc je łączymy.");
        }

        return null;
    }

    // Takes the element out and joins its source straight to everything it fed.
    private static Change? RemoveSingle(ReductionState state, Element element, string kind, string description)
    {
        Diagram? bypassed = Bypass(state.Diagram, element.Id);
        return bypassed is null
            ? null
            : new Change(state.WithDiagram(bypassed), new CleanupAction(kind, description), [], [element.Id], []);
    }

    private static Diagram? Bypass(Diagram diagram, string id)
    {
        Wire? incoming = diagram.Wires.FirstOrDefault(wire => wire.To.ElementId == id);
        Wire[] outgoing = [.. diagram.Wires.Where(wire => wire.From.ElementId == id)];
        if (incoming is null || outgoing.Length == 0)
        {
            return null;
        }

        Diagram result = diagram.RemoveElement(id);
        foreach (Wire wire in outgoing)
        {
            result = result.Connect(incoming.From, wire.To);
        }

        return result;
    }

    private static Change? MinusSum(ReductionState state, SumElement sum)
    {
        Diagram diagram = state.Diagram;
        if (!diagram.Wires.Any(wire => wire.To == PortRef.In(sum.Id, 0)) || !diagram.Wires.Any(wire => wire.From == PortRef.Out(sum.Id)))
        {
            return null;
        }

        if (TargetSum(diagram, sum) is (SumElement target, int index))
        {
            Diagram? bypassed = Bypass(diagram, sum.Id);
            if (bypassed is null)
            {
                return null;
            }

            SumInput input = target.Inputs[index];
            SumElement flipped = target with { Inputs = target.Inputs.SetItem(index, input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus }) };
            ReductionState moved = state.WithDiagram(bypassed.ReplaceElement(flipped));
            return new Change(
                moved,
                new CleanupAction("sign-moved", $"Sumator {NodeLabel.Number(sum)} ma jedno wejście ze znakiem −. Usuwamy go i odwracamy znak wejścia sumatora {NodeLabel.Number(target)}."),
                [],
                [sum.Id],
                [target.Id]);
        }

        // Otherwise the junction becomes a block −1 in the same place.
        (string name, ReductionState named) = state.NextSubstituteName();
        Diagram without = diagram.RemoveElement(sum.Id);
        Wire incoming = diagram.Wires.First(wire => wire.To == PortRef.In(sum.Id, 0));
        Wire[] outgoing = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(sum.Id))];
        BlockElement block = new(string.Empty, name, sum.Position, "-1", Orientation.Right);
        Diagram withBlock = ResultPlacement.Place(without, block, sum.Position);
        Element created = withBlock.Elements.OfType<BlockElement>().Single(item => item.Name == name);
        Diagram rewired = withBlock.Connect(incoming.From, PortRef.In(created.Id));
        foreach (Wire wire in outgoing)
        {
            rewired = rewired.Connect(PortRef.Out(created.Id), wire.To);
        }

        return new Change(
            named.WithDiagram(rewired).WithTransfer(created.Id, RationalFunction.Constant(-1), "-1"),
            new CleanupAction("minus-one-block", $"Sumator {NodeLabel.Number(sum)} ma jedno wejście ze znakiem −. Zastępujemy go blokiem {name} o transmitancji −1."),
            [created.Id],
            [sum.Id],
            []);
    }

    // The summing junction input reached from the junction through blocks only.
    private static (SumElement Target, int Index)? TargetSum(Diagram diagram, SumElement start)
    {
        PortRef from = PortRef.Out(start.Id);
        for (int step = 0; step <= diagram.Elements.Length; step++)
        {
            Wire? wire = diagram.Wires.FirstOrDefault(item => item.From == from);
            if (wire is null)
            {
                return null;
            }

            Element next = diagram.Elements.Single(element => element.Id == wire.To.ElementId);
            switch (next)
            {
                case BlockElement block:
                    from = PortRef.Out(block.Id);
                    break;
                case SumElement target when target.Id != start.Id:
                    return (target, wire.To.Index);
                default:
                    return null;
            }
        }

        return null;
    }
}
