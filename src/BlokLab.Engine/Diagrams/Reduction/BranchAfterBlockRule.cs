// Przestrzenie nazw algebry, układu i rozwiązań.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.2 (docs/MATH.md §3): a pickoff node right before a block <c>G</c>; one of its other branches (which takes
/// <c>x</c>) is moved behind the block, where it takes <c>G·x</c>, and gets a compensating block <c>1/G</c>. It joins an
/// existing node behind the block or a new one is inserted there.
/// </summary>
// Reguła: przeniesienie odgałęzienia za blok (z blokiem 1/G w gałęzi); realizuje IReductionRule.
public sealed class BranchAfterBlockRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "branch-after-block";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Przeniesienie odgałęzienia za blok";

    /// <inheritdoc />
    // Szuka rozgałęzień zaraz przed blokiem.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego rozgałęzienia…
        foreach (BranchElement branch in diagram.Elements.OfType<BranchElement>())
        {
            // …wyjścia…
            Wire[] exits = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id))];
            // …mniej niż dwa…
            if (exits.Length < 2)
            {
                // …dalej.
                continue;
            }

            // …dla każdej gałęzi…
            foreach (Wire toBlock in exits)
            {
                // …nie do bloku, blok zerowy albo bez wyjścia…
                if (diagram.Elements.First(element => element.Id == toBlock.To.ElementId) is not BlockElement block
                    || state.TransferOf(block.Id).IsZero
                    || !diagram.Wires.Any(wire => wire.From == PortRef.Out(block.Id)))
                {
                    // …dalej.
                    continue;
                }

                // …dla każdego innego celu…
                foreach (string target in exits.Where(wire => wire != toBlock).Select(wire => wire.To.ElementId).Distinct(StringComparer.Ordinal))
                {
                    // …nie ten blok…
                    if (target != block.Id)
                    {
                        // …dopasowanie.
                        yield return new RuleMatch(Id, [branch.Id, block.Id, target]);
                    }
                }
            }
        }
    }

    /// <inheritdoc />
    // Przenosi jedną gałąź za blok.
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
        // Blok.
        BlockElement block = (BlockElement)Find(diagram, match.ElementIds[1]);
        // Cel gałęzi.
        Element target = Find(diagram, match.ElementIds[2]);
        // Przewód do celu.
        Wire exit = diagram.Wires.First(wire => wire.From == PortRef.Out(branch.Id) && wire.To.ElementId == target.Id);

        // Nazwa zastępcza.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Odłączamy gałąź.
        Diagram work = diagram.Disconnect(exit.Id);
        // Rozgałęzienie za blokiem.
        (work, BranchElement behind, bool isNew) = BranchPoints.EnsureOn(work, block);
        // Miejsce bloku kompensującego.
        GridPoint position = ResultPlacement.CompensatorPosition(work, behind.Id, target.Id);
        // Stawiamy blok.
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        // Jego id.
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        // Łączymy przez niego.
        work = work.Connect(PortRef.Out(behind.Id), PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), exit.To);
        // Odwrotność transmitancji.
        RationalFunction inverse = RationalFunction.One / state.TransferOf(block.Id);
        // Stan: blok 1/G.
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, inverse, $"1/({state.TextOf(block.Id)})");

        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Odgałęzienie do ").AddReference(target.Id, NodeLabel.Genitive(target)).AddText(" przenosimy za blok ").AddReference(block.Id, block.Name)
            .AddText(" i dodajemy blok ").AddReference(compensatorId, name).AddText(" = 1/").AddText(block.Name).AddText(".");
        // Wzór.
        MathNode formula = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), DisplayBuilder.FromRational(inverse));
        // Dodane.
        List<string> added = [compensatorId];
        // Nowe rozgałęzienie…
        if (isNew)
        {
            // …też.
            added.Add(behind.Id);
        }

        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, [formula], added, [], [branch.Id]);
    }

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
