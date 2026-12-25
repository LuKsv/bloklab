// Przestrzenie nazw algebry, układu i rozwiązań.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.4 (docs/MATH.md §3): a summing junction right behind a block <c>G</c>; one of its other inputs <c>z</c>
/// is moved before the block, where it enters through a compensating block <c>1/G</c>: <c>G·x ± z = G·(x ± z/G)</c>.
/// The input joins the junction before the block when there is one (and the block's signal enters with <c>+</c>),
/// otherwise a new junction is inserted there.
/// </summary>
// Reguła: przeniesienie wejścia sumatora przed blok (z blokiem 1/G); realizuje IReductionRule.
public sealed class SumInputBeforeBlockRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "sum-input-before-block";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Przeniesienie wejścia sumatora przed blok";

    /// <inheritdoc />
    // Szuka sumatora zaraz za blokiem.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego sumatora z co najmniej dwoma wejściami…
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            // …dla każdego przewodu do niego…
            foreach (Wire fromBlock in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
            {
                // …nie z bloku, blok zerowy albo bez wejścia…
                if (diagram.Elements.First(element => element.Id == fromBlock.From.ElementId) is not BlockElement block
                    || state.TransferOf(block.Id).IsZero
                    || !diagram.Wires.Any(wire => wire.To == PortRef.In(block.Id)))
                {
                    // …dalej.
                    continue;
                }

                // …inne źródła…
                IEnumerable<string> sources = diagram.Wires
                    .Where(wire => wire.To.ElementId == sum.Id && wire != fromBlock)
                    .Select(wire => wire.From.ElementId)
                    .Where(id => id != block.Id)
                    .Distinct(StringComparer.Ordinal);
                // …dla każdego…
                foreach (string source in sources)
                {
                    // …dopasowanie.
                    yield return new RuleMatch(Id, [sum.Id, block.Id, source]);
                }
            }
        }
    }

    /// <inheritdoc />
    // Przenosi jedno wejście przed blok.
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
        // Przewód z bloku.
        Wire fromBlock = diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == block.Id);
        // Przewód przenoszony.
        Wire moved = diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == source.Id && wire != fromBlock);
        // Wejście przenoszone.
        SumInput movedInput = sum.Inputs[moved.To.Index];
        // Wejście z bloku.
        SumInput blockInput = sum.Inputs[fromBlock.To.Index];
        // Przewód do bloku.
        Wire intoBlock = diagram.Wires.First(wire => wire.To == PortRef.In(block.Id));
        // Element przed blokiem.
        Element before = Find(diagram, intoBlock.From.ElementId);
        // Czy dołączyć do sumatora przed blokiem.
        bool join = before is SumElement && blockInput.Sign == Sign.Plus && diagram.Wires.Count(wire => wire.From == PortRef.Out(before.Id)) == 1;

        // The junction behind the block without the moved input; the block's input enters with + now.
        List<SumInput> inputs = [];
        // Pozostałe źródła.
        List<(PortRef From, int NewIndex)> others = [];
        // Dla każdego wejścia…
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            // …przenoszone…
            if (index == moved.To.Index)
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

            // …wejście (z bloku z plusem).
            inputs.Add(index == fromBlock.To.Index ? sum.Inputs[index] with { Sign = Sign.Plus } : sum.Inputs[index]);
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

        // Nazwa zastępcza.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Dodane.
        List<string> added = [];
        // Id sumatora przed blokiem.
        string beforeId;
        // Numer wejścia.
        int beforeIndex;
        // Dołączamy…
        if (join)
        {
            // …sumator…
            SumElement existing = (SumElement)before;
            // …wejścia…
            List<SumInput> grown = [.. existing.Inputs];
            // …numer…
            beforeIndex = grown.Count;
            // …nowe wejście…
            grown.Add(new SumInput(movedInput.Sign, SumMergeRule.FreeSide(grown, Side.Top)));
            // …podmieniamy…
            work = work.ReplaceElement(existing with { Inputs = [.. grown] });
            // …id.
            beforeId = existing.Id;
        }
        // Inaczej…
        else
        {
            // …miejsce…
            GridPoint at = new(block.Position.X - 3, block.Position.Y + 1);
            // …odłączamy…
            work = work.Disconnect(intoBlock.Id);
            // …nazwa…
            string sumName = Naming.NextNodeName(work);
            // …stawiamy…
            work = ResultPlacement.Place(work, new SumElement(string.Empty, sumName, at, [new SumInput(blockInput.Sign, Side.Left), new SumInput(movedInput.Sign, Side.Top)], Orientation.Right), at);
            // …id…
            beforeId = work.Elements.OfType<SumElement>().Single(item => item.Name == sumName).Id;
            // …numer…
            beforeIndex = 1;
            // …łączymy…
            work = work.Connect(intoBlock.From, PortRef.In(beforeId, 0)).Connect(PortRef.Out(beforeId), PortRef.In(block.Id));
            // …dodany.
            added.Add(beforeId);
        }

        // Miejsce bloku 1/G.
        GridPoint position = ResultPlacement.CompensatorPosition(work, source.Id, beforeId);
        // Stawiamy.
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, name, position, null, block.Orientation), position);
        // Jego id.
        string compensatorId = work.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
        // Łączymy.
        work = work.Connect(moved.From, PortRef.In(compensatorId)).Connect(PortRef.Out(compensatorId), PortRef.In(beforeId, beforeIndex));
        // Dodany.
        added.Add(compensatorId);
        // Odwrotność.
        RationalFunction inverse = RationalFunction.One / state.TransferOf(block.Id);
        // Stan z 1/G.
        ReductionState after = named.WithDiagram(work).WithTransfer(compensatorId, inverse, $"1/({state.TextOf(block.Id)})");

        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Wejście ").AddReference(source.Id, source.Name).AddText(" z ").AddReference(sum.Id, NodeLabel.Genitive(sum))
            .AddText(" przenosimy przed blok ").AddReference(block.Id, block.Name).AddText(" do ").AddReference(beforeId, NodeLabel.Genitive(Find(work, beforeId)))
            .AddText(" i dodajemy blok ").AddReference(compensatorId, name).AddText(" = 1/").AddText(block.Name).AddText(".");
        // Wzór ogólny.
        MathNode general = MathNode.EquationOf(new MathNode.Text("G·x ± z"), new MathNode.Text("G·(x ± z/G)"));
        // Wzór bloku.
        MathNode compensator = MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), DisplayBuilder.FromRational(inverse));
        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, [general, compensator], added, [], [sum.Id, beforeId]);
    }

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
