// Kolekcje niezmienne; potem przestrzenie nazw algebry i układu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Tidying after every rule (docs/MATH.md §8, point 2), part of the same step: removes a summing junction with one
/// <c>+</c> input, a block whose transfer function is 1 and a pickoff node with one way out, merges neighbouring
/// pickoff nodes, and gets rid of a junction with one <c>−</c> input (moving its sign to another junction when only
/// blocks lie between, otherwise by a block −1). The transfer function from every input to every output is unchanged.
/// </summary>
// Porządkowanie po kroku: sumatory z jednym wejściem, bloki 1, zbędne rozgałęzienia; klasa statyczna.
public static class ReductionCleanup
{
    /// <summary>Tidies the state until nothing is left to tidy.</summary>
    // Porządkuje schemat aż do braku zmian.
    public static CleanupResult Run(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Bieżący stan.
        ReductionState current = state;
        // Czynności.
        List<CleanupAction> actions = [];
        // Dodane.
        List<string> added = [];
        // Usunięte.
        List<string> removed = [];
        // Zmienione.
        List<string> changed = [];
        // Limit rund.
        int limit = 8 + (4 * state.Diagram.Elements.Length);
        // Rundy…
        for (int round = 0; round < limit; round++)
        {
            // …pierwsza zmiana…
            Change? change = FirstChange(current);
            // …brak…
            if (change is null)
            {
                // …koniec.
                break;
            }

            // …nowy stan…
            current = change.State;
            // …czynność…
            actions.Add(change.Action);
            // …dodane…
            added.AddRange(change.Added);
            // …usunięte…
            removed.AddRange(change.Removed);
            // …zmienione.
            changed.AddRange(change.Changed);
        }

        // An element added and removed again within the same tidying is not shown at all.
        string[] transient = [.. added.Intersect(removed, StringComparer.Ordinal)];
        // Wynik.
        return new CleanupResult(
            current,
            [.. actions],
            [.. added.Except(transient, StringComparer.Ordinal)],
            [.. removed.Except(transient, StringComparer.Ordinal)],
            [.. changed.Distinct(StringComparer.Ordinal).Except(removed, StringComparer.Ordinal)]);
    }

    // Zmiana: stan, czynność, dodane, usunięte, zmienione.
    private sealed record Change(ReductionState State, CleanupAction Action, string[] Added, string[] Removed, string[] Changed);

    // Pierwsza możliwa zmiana.
    private static Change? FirstChange(ReductionState state)
    {
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …zmiana zależna od rodzaju…
            Change? change = element switch
            {
                // …sumator z jednym wejściem: usuwamy (plus) albo przenosimy minus…
                SumElement { Inputs.Length: 1 } sum => sum.Inputs[0].Sign == Sign.Plus ? RemoveSingle(state, sum, "single-plus-sum", $"Sumator {NodeLabel.Number(sum)} ma jedno wejście ze znakiem +, więc go usuwamy.") : MinusSum(state, sum),
                // …blok o transmitancji 1: usuwamy…
                BlockElement block when state.Transfers.TryGetValue(block.Id, out RationalFunction? transfer) && transfer == RationalFunction.One =>
                    RemoveSingle(state, block, "unit-block", $"Blok {block.Name} ma transmitancję 1, więc go usuwamy."),
                // …rozgałęzienie…
                BranchElement branch => TidyBranch(state, branch),
                // …inne: nic.
                _ => null,
            };
            // …jest zmiana…
            if (change is not null)
            {
                // …zwracamy.
                return change;
            }
        }

        // Brak zmian.
        return null;
    }

    // Porządkuje rozgałęzienie.
    private static Change? TidyBranch(ReductionState state, BranchElement branch)
    {
        // Schemat.
        Diagram diagram = state.Diagram;
        // Liczba wyjść.
        int exits = diagram.Wires.Count(wire => wire.From.ElementId == branch.Id);
        // Przewód do niego.
        Wire? entering = diagram.Wires.FirstOrDefault(wire => wire.To.ElementId == branch.Id);
        // Jedno wyjście…
        if (exits == 1)
        {
            // …usuwamy.
            return RemoveSingle(state, branch, "single-output-branch", $"Węzeł {NodeLabel.Number(branch)} ma jedno wyjście, więc go usuwamy.");
        }

        // Za innym rozgałęzieniem…
        if (exits > 1 && entering is not null && diagram.Elements.Single(element => element.Id == entering.From.ElementId) is BranchElement previous)
        {
            // …łączymy w jedno.
            return RemoveSingle(state, branch, "merged-branches", $"Węzły {NodeLabel.Number(previous)} i {NodeLabel.Number(branch)} stoją jeden za drugim, więc je łączymy.");
        }

        // Nic.
        return null;
    }

    // Takes the element out and joins its source straight to everything it fed.
    private static Change? RemoveSingle(ReductionState state, Element element, string kind, string description)
    {
        // Omijamy element.
        Diagram? bypassed = Bypass(state.Diagram, element.Id);
        // Nie da się…
        return bypassed is null
            ? null
            : new Change(state.WithDiagram(bypassed), new CleanupAction(kind, description), [], [element.Id], []);
    }

    // Omija element: łączy źródło z celami.
    private static Diagram? Bypass(Diagram diagram, string id)
    {
        // Przewód do elementu.
        Wire? incoming = diagram.Wires.FirstOrDefault(wire => wire.To.ElementId == id);
        // Przewody z elementu.
        Wire[] outgoing = [.. diagram.Wires.Where(wire => wire.From.ElementId == id)];
        // Brak któregoś…
        if (incoming is null || outgoing.Length == 0)
        {
            // …null.
            return null;
        }

        // Bez elementu.
        Diagram result = diagram.RemoveElement(id);
        // Dla każdego celu…
        foreach (Wire wire in outgoing)
        {
            // …ze źródła.
            result = result.Connect(incoming.From, wire.To);
        }

        // Wynik.
        return result;
    }

    // Sumator z jednym wejściem „−”.
    private static Change? MinusSum(ReductionState state, SumElement sum)
    {
        // Schemat.
        Diagram diagram = state.Diagram;
        // Brak wejścia albo wyjścia…
        if (!diagram.Wires.Any(wire => wire.To == PortRef.In(sum.Id, 0)) || !diagram.Wires.Any(wire => wire.From == PortRef.Out(sum.Id)))
        {
            // …nic.
            return null;
        }

        // Za nim (przez bloki) jest sumator…
        if (TargetSum(diagram, sum) is (SumElement target, int index))
        {
            // …omijamy…
            Diagram? bypassed = Bypass(diagram, sum.Id);
            // …nie da się…
            if (bypassed is null)
            {
                // …nic.
                return null;
            }

            // …wejście celu…
            SumInput input = target.Inputs[index];
            // …odwrócony znak…
            SumElement flipped = target with { Inputs = target.Inputs.SetItem(index, input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus }) };
            // …nowy stan…
            ReductionState moved = state.WithDiagram(bypassed.ReplaceElement(flipped));
            // …zmiana.
            return new Change(
                moved,
                new CleanupAction("sign-moved", $"Sumator {NodeLabel.Number(sum)} ma jedno wejście ze znakiem −. Usuwamy go i odwracamy znak wejścia sumatora {NodeLabel.Number(target)}."),
                [],
                [sum.Id],
                [target.Id]);
        }

        // Otherwise the junction becomes a block −1 in the same place.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Bez sumatora.
        Diagram without = diagram.RemoveElement(sum.Id);
        // Przewód do niego.
        Wire incoming = diagram.Wires.First(wire => wire.To == PortRef.In(sum.Id, 0));
        // Przewody z niego.
        Wire[] outgoing = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(sum.Id))];
        // Blok −1.
        BlockElement block = new(string.Empty, name, sum.Position, "-1", Orientation.Right);
        // Stawiamy.
        Diagram withBlock = ResultPlacement.Place(without, block, sum.Position);
        // Postawiony.
        Element created = withBlock.Elements.OfType<BlockElement>().Single(item => item.Name == name);
        // Wejście.
        Diagram rewired = withBlock.Connect(incoming.From, PortRef.In(created.Id));
        // Dla każdego wyjścia…
        foreach (Wire wire in outgoing)
        {
            // …łączymy.
            rewired = rewired.Connect(PortRef.Out(created.Id), wire.To);
        }

        // Zmiana.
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
        // Od wyjścia sumatora.
        PortRef from = PortRef.Out(start.Id);
        // Najwyżej tyle kroków, ile elementów…
        for (int step = 0; step <= diagram.Elements.Length; step++)
        {
            // …przewód…
            Wire? wire = diagram.Wires.FirstOrDefault(item => item.From == from);
            // …brak…
            if (wire is null)
            {
                // …null.
                return null;
            }

            // …następny element…
            Element next = diagram.Elements.Single(element => element.Id == wire.To.ElementId);
            // …zależnie od rodzaju…
            switch (next)
            {
                // …blok…
                case BlockElement block:
                    // …dalej za nim…
                    from = PortRef.Out(block.Id);
                    // …koniec przypadku.
                    break;
                // …inny sumator…
                case SumElement target when target.Id != start.Id:
                    // …znaleziony.
                    return (target, wire.To.Index);
                // …inny element…
                default:
                    // …null.
                    return null;
            }
        }

        // Za długo: null.
        return null;
    }
}
