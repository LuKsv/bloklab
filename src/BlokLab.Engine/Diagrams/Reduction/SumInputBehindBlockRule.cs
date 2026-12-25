// Kolekcje niezmienne; potem przestrzenie nazw algebry, układu i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.3 (docs/MATH.md §3): a summing junction right before a block <c>G</c>; one of its inputs <c>z</c> is moved
/// behind the block, where it enters through a compensating block <c>G</c>: <c>G·(x ± z) = G·x ± G·z</c>. The input joins
/// the junction behind the block when there is one, otherwise a new junction is inserted there.
/// </summary>
// Reguła: przeniesienie wejścia sumatora za blok (z blokiem G na wejściu); realizuje IReductionRule.
public sealed class SumInputBehindBlockRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "sum-input-behind-block";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Przeniesienie wejścia sumatora za blok";

    /// <inheritdoc />
    // Szuka sumatora zaraz przed blokiem.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego sumatora z co najmniej dwoma wejściami…
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            // …przewód z wyjścia…
            Wire? leaving = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(sum.Id));
            // …nie do bloku, blok bez wyjścia albo wraca do sumatora…
            if (leaving is null || diagram.Elements.First(element => element.Id == leaving.To.ElementId) is not BlockElement block
                || diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(block.Id)) is not Wire behind
                || behind.To.ElementId == sum.Id)
            {
                // …dalej.
                continue;
            }

            // …źródła wejść…
            IEnumerable<string> sources = diagram.Wires.Where(wire => wire.To.ElementId == sum.Id).Select(wire => wire.From.ElementId).Distinct(StringComparer.Ordinal);
            // …dla każdego…
            foreach (string source in sources)
            {
                // …dopasowanie.
                yield return new RuleMatch(Id, [sum.Id, block.Id, source]);
            }
        }
    }

    /// <inheritdoc />
    // Przenosi jedno wejście za blok.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Sumator.
        SumElement sum = (SumElement)Find(diagram, match.ElementIds[0]);
        // Blok.
        BlockElement block = (BlockElement)Find(diagram, match.ElementIds[1]);
        // Źródło przenoszonego wejścia.
        Element source = Find(diagram, match.ElementIds[2]);
        // Przewód tego wejścia.
        Wire moved = diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == source.Id);
        // Jego numer.
        int movedIndex = moved.To.Index;
        // Wejście.
        SumInput movedInput = sum.Inputs[movedIndex];

        // The junction without the moved input; its other inputs keep their signals.
        List<SumInput> inputs = [];
        // Pozostałe źródła z nowymi numerami.
        List<(PortRef From, int NewIndex)> others = [];
        // Dla każdego wejścia…
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            // …przenoszone…
            if (index == movedIndex)
            {
                // …pomijamy.
                continue;
            }

            // …przewód…
            Wire? wire = diagram.Wires.FirstOrDefault(item => item.To == PortRef.In(sum.Id, index));
            // …jest…
            if (wire is not null)
            {
                // …zapamiętujemy.
                others.Add((wire.From, inputs.Count));
            }

            // …wejście zostaje.
            inputs.Add(sum.Inputs[index]);
        }

        // Kopia robocza.
        Diagram work = diagram;
        // Dla każdego przewodu do sumatora…
        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
        {
            // …odłączamy.
            work = work.Disconnect(wire.Id);
        }

        // Sumator bez wejścia.
        work = work.ReplaceElement(sum with { Inputs = [.. inputs] });
        // Dla każdego pozostałego…
        foreach ((PortRef from, int newIndex) in others)
        {
            // …podłączamy.
            work = work.Connect(from, PortRef.In(sum.Id, newIndex));
        }

        // Behind the block: join the junction there, or insert a new one on the wire.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Przewód za blokiem.
        Wire behind = diagram.Wires.First(wire => wire.From == PortRef.Out(block.Id));
        // Dodane.
        List<string> added = [];
        // Id sumatora za blokiem.
        string behindId;
        // Numer jego wejścia.
        int behindIndex;
        // Za blokiem jest sumator…
        if (Find(diagram, behind.To.ElementId) is SumElement existing)
        {
            // G enters the junction behind with its own sign s: s·G·(x ± z) = s·G·x + (s·(±1))·G·z, so a minus there flips the moved sign.
            Sign sign = existing.Inputs[behind.To.Index].Sign == Sign.Minus
                ? (movedInput.Sign == Sign.Minus ? Sign.Plus : Sign.Minus)
                : movedInput.Sign;
            // …nowe wejścia…
            List<SumInput> grown = [.. existing.Inputs];
            // …numer…
            behindIndex = grown.Count;
            // …dodajemy wejście…
            grown.Add(new SumInput(sign, SumMergeRule.FreeSide(grown, Side.Top)));
            // …podmieniamy…
            work = work.ReplaceElement(existing with { Inputs = [.. grown] });
            // …id.
            behindId = existing.Id;
        }
        // Inaczej…
        else
        {
            // …miejsce nowego sumatora…
            GridPoint at = new(checked(block.Position.X + new ElementGeometry(block).Bounds.Width + 2), block.Position.Y + 1);
            // …odłączamy…
            work = work.Disconnect(behind.Id);
            // …dodajemy sumator…
            work = work.AddElement(new SumElement(string.Empty, Naming.NextNodeName(diagram), at, [new SumInput(Sign.Plus, Side.Left), new SumInput(movedInput.Sign, Side.Top)], Orientation.Right));
            // …id…
            behindId = work.Elements[^1].Id;
            // …numer…
            behindIndex = 1;
            // …łączymy…
            work = work.Connect(PortRef.Out(block.Id), PortRef.In(behindId, 0)).Connect(PortRef.Out(behindId), behind.To);
            // …dodany.
            added.Add(behindId);
        }

        // Miejsce bloku kompensującego.
        GridPoint position = ResultPlacement.CompensatorPosition(work, source.Id, behindId);
        // Stawiamy blok.
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        // Jego id.
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        // Łączymy źródło przez blok do sumatora.
        work = work.Connect(moved.From, PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), PortRef.In(behindId, behindIndex));
        // Dodany.
        added.Add(compensatorId);
        // Stan: blok ma transmitancję G.
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, state.TransferOf(block.Id), state.TextOf(block.Id));

        // Sumator za blokiem.
        Element behindElement = Find(work, behindId);
        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Wejście ").AddReference(source.Id, source.Name).AddText(" z ").AddReference(sum.Id, NodeLabel.Genitive(sum))
            .AddText(" przenosimy za blok ").AddReference(block.Id, block.Name).AddText(" do ").AddReference(behindId, NodeLabel.Genitive(behindElement))
            .AddText(" i dodajemy blok ").AddReference(compensatorId, name).AddText(" = ").AddText(block.Name).AddText(".");
        // Wzór ogólny.
        MathNode general = MathNode.EquationOf(new MathNode.Text("G·(x ± z)"), new MathNode.Text("G·x ± G·z"));
        // Wzór bloku.
        MathNode compensator = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), MathNode.FromSymbol(new Symbol(block.Name)));
        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, [general, compensator], added, [], [sum.Id, behindId]);
    }

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
