using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Optional rule (docs/MATH.md §2.3, used in error tasks): a feedback loop with a block <c>H</c> in the feedback path becomes
/// a unity-feedback loop. <c>H</c> moves into the main path (<c>G·H</c>) and every other input of the junction enters through
/// a block <c>1/H</c>, because <c>G·(x ± H·y) = G·H·(x/H ± y)</c>; the loop equation, hence the transfer function, stays the same.
/// It is not one of the simple rules: <see cref="ReductionOptions.UnityFeedback"/> or an explicit rule list switches it on.
/// </summary>
public sealed class UnityFeedbackRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "unity-feedback";

    /// <inheritdoc />
    public string Title => "Sprzężenie jednostkowe";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return FeedbackRule.Loops(state)
            .Where(loop => loop.Feedback is not null && Applies(state, loop))
            .Select(loop => new RuleMatch(Id, loop.Ids));
    }

    /// <inheritdoc />
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(match);
        FeedbackRule.Loop loop = FeedbackRule.Loops(state)
            .FirstOrDefault(item => item.Feedback is not null && Applies(state, item) && item.Ids.SequenceEqual(match.ElementIds))
            ?? throw new ArgumentException("The match does not fit the diagram.", nameof(match));
        BlockElement feedback = loop.Feedback!;
        Diagram diagram = state.Diagram;
        string h = feedback.Name;
        RationalFunction transferH = state.TransferOf(feedback.Id);
        List<Wire> others = [.. diagram.Wires.Where(wire => wire.To.ElementId == loop.Sum.Id && wire.Id != loop.IntoSum.Id)];

        // The feedback block leaves; the branch feeds the junction directly (the same input, the same sign).
        Diagram work = diagram.RemoveElement(feedback.Id);
        work = work.Connect(PortRef.Out(loop.Branch.Id), loop.IntoSum.To);

        // The main path becomes G·H (a missing G is 1, so the block is H itself).
        (string productName, ReductionState named) = state.NextSubstituteName();
        string g = loop.Main?.Name ?? "1";
        RationalFunction transferG = loop.Main is null ? RationalFunction.One : state.TransferOf(loop.Main.Id);
        GridPoint productAt;
        if (loop.Main is not null)
        {
            productAt = loop.Main.Position;
            work = work.RemoveElement(loop.Main.Id);
        }
        else
        {
            productAt = ResultPlacement.CompensatorPosition(work, loop.Sum.Id, loop.Branch.Id);
            work = work.Disconnect(diagram.Wires.First(wire => wire.From == PortRef.Out(loop.Sum.Id)).Id);
        }

        work = ResultPlacement.Place(work, new BlockElement(string.Empty, productName, productAt, null, loop.Main?.Orientation ?? Orientation.Right), productAt);
        string productId = work.Elements.OfType<BlockElement>().Single(item => item.Name == productName).Id;
        work = work.Connect(PortRef.Out(loop.Sum.Id), PortRef.In(productId)).Connect(PortRef.Out(productId), PortRef.In(loop.Branch.Id));
        string hText = state.TextOf(feedback.Id);
        string gText = loop.Main is null ? "1" : state.TextOf(loop.Main.Id);
        ReductionState after = named.WithDiagram(work).WithTransfer(productId, transferG * transferH, loop.Main is null ? hText : $"({gText})*({hText})");

        // Every other input of the junction enters through 1/H.
        List<string> added = [productId];
        List<(string Id, string Name, string SourceId)> compensators = [];
        foreach (Wire wire in others)
        {
            (string name, ReductionState next) = after.NextSubstituteName();
            Diagram current = next.Diagram.Disconnect(wire.Id);
            GridPoint at = ResultPlacement.CompensatorPosition(current, wire.From.ElementId, loop.Sum.Id);
            current = ResultPlacement.Place(current, new BlockElement(string.Empty, name, at, null, Orientation.Right), at);
            string id = current.Elements.OfType<BlockElement>().Single(item => item.Name == name).Id;
            current = current.Connect(wire.From, PortRef.In(id)).Connect(PortRef.Out(id), wire.To);
            after = next.WithDiagram(current).WithTransfer(id, RationalFunction.One / transferH, $"1/({hText})");
            added.Add(id);
            compensators.Add((id, name, wire.From.ElementId));
        }

        RichTextBuilder description = new RichTextBuilder()
            .AddText("Sprzężenie przez ").AddReference(feedback.Id, h).AddText(" zamieniamy na jednostkowe: ")
            .AddReference(productId, productName).AddText(" = ").AddText(loop.Main is null ? h : $"{g}·{h}").AddText(" idzie do toru głównego");
        for (int index = 0; index < compensators.Count; index++)
        {
            Element source = after.Diagram.Elements.First(element => element.Id == compensators[index].SourceId);
            description.AddText(index == 0 ? ", a " : ", ").AddText("wejście ").AddReference(source.Id, source.Name)
                .AddText(" przechodzi przez ").AddReference(compensators[index].Id, compensators[index].Name).AddText(" = 1/").AddText(h);
        }

        description.AddText(".");
        string op = loop.Sign == Sign.Minus ? "+" : "-";
        string gh = loop.Main is null ? h : $"{g}*{h}";
        MathNode general = MathNode.EquationOf(Parse($"G/(1 {op} G*H)"), Parse($"1/H*(G*H)/(1 {op} G*H)"));
        List<MathNode> formulas = [general, MathNode.EquationOf(MathNode.FromSymbol(new Symbol(productName)), Parse(gh))];
        foreach ((string _, string name, string _) in compensators)
        {
            formulas.Add(MathNode.EquationOf(MathNode.FromSymbol(new Symbol(name)), Parse($"1/{h}")));
        }

        List<string> removed = [feedback.Id];
        if (loop.Main is not null)
        {
            removed.Add(loop.Main.Id);
        }

        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, added, removed, [loop.Sum.Id, loop.Branch.Id]);
    }

    // The rule needs a non-zero H that is not already 1, and other inputs to carry 1/H.
    private static bool Applies(ReductionState state, FeedbackRule.Loop loop)
    {
        RationalFunction h = state.TransferOf(loop.Feedback!.Id);
        return !h.IsZero && h != RationalFunction.One && loop.Sum.Inputs.Length >= 2;
    }

    private static MathNode Parse(string expression) => DisplayBuilder.FromExpr(ExprParser.Parse(expression).Value!);
}
