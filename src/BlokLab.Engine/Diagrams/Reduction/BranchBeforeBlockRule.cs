// Przestrzenie nazw algebry, układu i rozwiązań.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.1 (docs/MATH.md §3): a pickoff node right after a block <c>G</c>; one of its branches (which takes <c>G·x</c>)
/// is moved before the block, where it takes <c>x</c>, and gets a compensating block <c>G</c>. It joins an existing node
/// before the block or a new one is inserted there.
/// </summary>
// Reguła: przeniesienie odgałęzienia przed blok (z blokiem G w gałęzi); realizuje IReductionRule.
public sealed class BranchBeforeBlockRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "branch-before-block";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Przeniesienie odgałęzienia przed blok";

    /// <inheritdoc />
    // Szuka rozgałęzień zaraz za blokiem.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego rozgałęzienia…
        foreach (BranchElement branch in diagram.Elements.OfType<BranchElement>())
        {
            // …przewód do niego…
            Wire? entering = diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(branch.Id));
            // …nie z bloku albo blok bez wejścia…
            if (entering is null || diagram.Elements.First(element => element.Id == entering.From.ElementId) is not BlockElement block
                || !diagram.Wires.Any(wire => wire.To == PortRef.In(block.Id)))
            {
                // …dalej.
                continue;
            }

            // …wyjścia…
            Wire[] exits = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(branch.Id))];
            // …mniej niż dwa…
            if (exits.Length < 2)
            {
                // …dalej.
                continue;
            }

            // …dla każdego celu: najpierw gałęzie pętli (bez drogi do wyjścia z pominięciem węzła, D33), żeby kopia trafiła do pętli…
            foreach (string target in exits.Select(wire => wire.To.ElementId).Distinct(StringComparer.Ordinal).OrderBy(target => ReachesOutput(diagram, target, branch.Id) ? 1 : 0))
            {
                // …dopasowanie.
                yield return new RuleMatch(Id, [branch.Id, block.Id, target]);
            }
        }
    }

    /// <inheritdoc />
    // Przenosi jedną gałąź przed blok.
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
        // Przewód do bloku.
        Wire intoBlock = diagram.Wires.First(wire => wire.To == PortRef.In(block.Id));
        // Źródło bloku.
        Element source = Find(diagram, intoBlock.From.ElementId);

        // Nazwa zastępcza.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Odłączamy gałąź.
        Diagram work = diagram.Disconnect(exit.Id);
        // Rozgałęzienie przed blokiem.
        (work, BranchElement before, bool isNew) = BranchPoints.EnsureOn(work, source);
        // Miejsce bloku kompensującego.
        GridPoint position = ResultPlacement.CompensatorPosition(work, before.Id, target.Id);
        // Stawiamy blok.
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        // Jego id.
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        // Łączymy przez niego.
        work = work.Connect(PortRef.Out(before.Id), PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), exit.To);
        // Stan: blok ma transmitancję G.
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, state.TransferOf(block.Id), state.TextOf(block.Id));

        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Odgałęzienie do ").AddReference(target.Id, NodeLabel.Genitive(target)).AddText(" przenosimy przed blok ").AddReference(block.Id, block.Name)
            .AddText(" i dodajemy blok ").AddReference(compensatorId, name).AddText(" = ").AddText(block.Name).AddText(".");
        // Wzór.
        List<MathNode> formulas =
        [
            MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), MathNode.FromSymbol(new Symbol(block.Name))),
        ];
        // Dodane.
        List<string> added = [compensatorId];
        // Nowe rozgałęzienie…
        if (isNew)
        {
            // …też.
            added.Add(before.Id);
        }

        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, added, [], [branch.Id]);
    }

    // Czy z elementu da się dojść do wyjścia, omijając rozgałęzienie.
    private static bool ReachesOutput(Diagram diagram, string start, string avoided)
    {
        // Odwiedzone.
        HashSet<string> seen = new(StringComparer.Ordinal) { avoided, start };
        // Kolejka.
        Queue<string> queue = new([start]);
        // Przeszukiwanie wszerz.
        while (queue.TryDequeue(out string? current))
        {
            // Wyjście osiągnięte.
            if (Find(diagram, current) is OutputElement)
            {
                // Tak.
                return true;
            }

            // Następniki.
            foreach (Wire wire in diagram.Wires.Where(wire => wire.From.ElementId == current))
            {
                // Nowy element.
                if (seen.Add(wire.To.ElementId))
                {
                    // Do kolejki.
                    queue.Enqueue(wire.To.ElementId);
                }
            }
        }

        // Nie.
        return false;
    }

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
