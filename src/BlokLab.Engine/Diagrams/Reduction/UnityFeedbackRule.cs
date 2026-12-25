// Przestrzenie nazw algebry, układu i rozwiązań.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Optional rule (docs/MATH.md §2.3, used in error tasks): a feedback loop with a block <c>H</c> in the feedback path becomes
/// a unity-feedback loop. <c>H</c> moves into the main path (<c>G·H</c>) and every other input of the junction enters through
/// a block <c>1/H</c>, because <c>G·(x ± H·y) = G·H·(x/H ± y)</c>; the loop equation, hence the transfer function, stays the same.
/// It is not one of the simple rules: <see cref="ReductionOptions.UnityFeedback"/> or an explicit rule list switches it on.
/// </summary>
// Reguła: sprzężenie zwrotne zamienione na jednostkowe; realizuje IReductionRule.
public sealed class UnityFeedbackRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "unity-feedback";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Sprzężenie jednostkowe";

    /// <inheritdoc />
    // Pętle z blokiem H w sprzężeniu.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Pętle, gdzie reguła pasuje.
        return FeedbackRule.Loops(state)
            .Where(loop => loop.Feedback is not null && Applies(state, loop))
            .Select(loop => new RuleMatch(Id, loop.Ids));
    }

    /// <inheritdoc />
    // Zamienia sprzężenie H na jednostkowe.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Pętla albo błąd.
        FeedbackRule.Loop loop = FeedbackRule.Loops(state)
            .FirstOrDefault(item => item.Feedback is not null && Applies(state, item) && item.Ids.SequenceEqual(match.ElementIds))
            ?? throw new ArgumentException("The match does not fit the diagram.", nameof(match));
        // Blok sprzężenia.
        BlockElement feedback = loop.Feedback!;
        // Schemat.
        Diagram diagram = state.Diagram;
        // Nazwa H.
        string h = feedback.Name;
        // Transmitancja H.
        RationalFunction transferH = state.TransferOf(feedback.Id);
        // Inne wejścia sumatora.
        List<Wire> others = [.. diagram.Wires.Where(wire => wire.To.ElementId == loop.Sum.Id && wire.Id != loop.IntoSum.Id)];

        // The feedback block leaves; the branch feeds the junction directly (the same input, the same sign).
        Diagram work = diagram.RemoveElement(feedback.Id);
        // Rozgałęzienie prosto do sumatora.
        work = work.Connect(PortRef.Out(loop.Branch.Id), loop.IntoSum.To);

        // The main path becomes G·H (a missing G is 1, so the block is H itself).
        (string productName, ReductionState named) = state.NextSubstituteName();
        // Nazwa G.
        string g = loop.Main?.Name ?? "1";
        // Transmitancja G.
        RationalFunction transferG = loop.Main is null ? RationalFunction.One : state.TransferOf(loop.Main.Id);
        // Miejsce bloku G·H.
        GridPoint productAt;
        // Jest G…
        if (loop.Main is not null)
        {
            // …w jego miejscu…
            productAt = loop.Main.Position;
            // …usuwamy G.
            work = work.RemoveElement(loop.Main.Id);
        }
        // Brak G…
        else
        {
            // …między węzłami…
            productAt = ResultPlacement.CompensatorPosition(work, loop.Sum.Id, loop.Branch.Id);
            // …odłączamy wyjście sumatora.
            work = work.Disconnect(diagram.Wires.First(wire => wire.From == PortRef.Out(loop.Sum.Id)).Id);
        }

        // Stawiamy G·H.
        work = ResultPlacement.Place(work, new BlockElement(string.Empty, productName, productAt, null, loop.Main?.Orientation ?? Orientation.Right), productAt);
        // Jego id.
        string productId = work.Elements.OfType<BlockElement>().Single(item => item.Name == productName).Id;
        // Łączymy.
        work = work.Connect(PortRef.Out(loop.Sum.Id), PortRef.In(productId)).Connect(PortRef.Out(productId), PortRef.In(loop.Branch.Id));
        // Tekst H.
        string hText = state.TextOf(feedback.Id);
        // Tekst G.
        string gText = loop.Main is null ? "1" : state.TextOf(loop.Main.Id);
        // Stan z transmitancją G·H.
        ReductionState after = named.WithDiagram(work).WithTransfer(productId, transferG * transferH, loop.Main is null ? hText : $"({gText})*({hText})");

        // Every other input of the junction enters through 1/H.
        List<string> added = [productId];
        // Bloki 1/H.
        List<(string Id, string Name, string SourceId)> compensators = [];
        // Dla każdego innego wejścia…
        foreach (Wire wire in others)
        {
            // …nazwa…
            (string name, ReductionState next) = after.NextSubstituteName();
            // …odłączamy…
            Diagram current = next.Diagram.Disconnect(wire.Id);
            // …miejsce…
            GridPoint at = ResultPlacement.CompensatorPosition(current, wire.From.ElementId, loop.Sum.Id);
            // …stawiamy blok…
            current = ResultPlacement.Place(current, new BlockElement(string.Empty, name, at, null, Orientation.Right), at);
            // …id…
            string id = current.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
            // …łączymy przez niego…
            current = current.Connect(wire.From, PortRef.In(id)).Connect(PortRef.Out(id), wire.To);
            // …transmitancja 1/H…
            after = next.WithDiagram(current).WithTransfer(id, RationalFunction.One / transferH, $"1/({hText})");
            // …dodany…
            added.Add(id);
            // …zapamiętujemy.
            compensators.Add((id, name, wire.From.ElementId));
        }

        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Sprzężenie przez ").AddReference(feedback.Id, h).AddText(" zamieniamy na jednostkowe: ")
            .AddReference(productId, productName).AddText(" = ").AddText(loop.Main is null ? h : $"{g}·{h}").AddText(" idzie do toru głównego");
        // Dla każdego bloku 1/H…
        for (int index = 0; index < compensators.Count; index++)
        {
            // …źródło…
            Element source = after.Diagram.Elements.First(element => element.Id == compensators[index].SourceId);
            // …opis.
            description.AddText(index == 0 ? ", a " : ", ").AddText("wejście ").AddReference(source.Id, source.Name)
                .AddText(" przechodzi przez ").AddReference(compensators[index].Id, compensators[index].Name).AddText(" = 1/").AddText(h);
        }

        // Kropka.
        description.AddText(".");
        // Znak w mianowniku.
        string op = loop.Sign == Sign.Minus ? "+" : "-";
        // Tekst G·H.
        string gh = loop.Main is null ? h : $"{g}*{h}";
        // Wzór ogólny.
        MathNode general = MathNode.EquationOf(Parse($"G/(1 {op} G*H)"), Parse($"1/H*(G*H)/(1 {op} G*H)"));
        // Wzory.
        List<MathNode> formulas = [general, MathNode.EquationOf(MathNode.FromSymbol(new Symbol(productName)), Parse(gh))];
        // Dla każdego bloku 1/H…
        foreach ((string _, string name, string _) in compensators)
        {
            // …wzór.
            formulas.Add(MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), Parse($"1/{h}")));
        }

        // Usunięte.
        List<string> removed = [feedback.Id];
        // Było G…
        if (loop.Main is not null)
        {
            // …też.
            removed.Add(loop.Main.Id);
        }

        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, added, removed, [loop.Sum.Id, loop.Branch.Id]);
    }

    // The rule needs a non-zero H that is not already 1, and other inputs to carry 1/H.
    private static bool Applies(ReductionState state, FeedbackRule.Loop loop)
    {
        // H.
        RationalFunction h = state.TransferOf(loop.Feedback!.Id);
        // Niezerowe, różne od 1, sumator z innymi wejściami.
        return !h.IsZero && h != RationalFunction.One && loop.Sum.Inputs.Length >= 2;
    }

    // Wzór z tekstu.
    private static MathNode Parse(string expression) => DisplayBuilder.FromExpr(ExprParser.Parse(expression).Value!);
}
