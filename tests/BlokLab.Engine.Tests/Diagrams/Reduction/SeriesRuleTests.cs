using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class SeriesRuleTests
{
    private static readonly SeriesRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep ApplyFirst(ReductionState state) => Rule.Apply(state, Rule.FindMatches(state).First());

    private static void AssertSameTransfer(ReductionStep step, string input = "U", string output = "Y")
    {
        RationalFunction? before = step.Before.TransferFunction(input, output);
        Assert.NotNull(before);
        Assert.Equal(before, step.After.TransferFunction(input, output));
    }

    private static string[] BlockNames(ReductionState state) => [.. state.Diagram.Elements.OfType<BlockElement>().Select(b => b.Name)];

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    [Fact]
    public void TwoBlocks_BecomeOne_WithTheProductOfTheAtoms()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");

        ReductionStep step = ApplyFirst(state);

        Assert.Equal(["G_z1"], BlockNames(step.After));
        BlockElement created = step.After.Diagram.Elements.OfType<BlockElement>().Single();
        Assert.Equal(Atom("G1") * Atom("G2"), step.After.TransferOf(created.Id));
        Assert.Equal("series", step.RuleId);
        Assert.Equal(2, step.ElementIds.Length);
        Assert.Equal([created.Id], step.Highlights.Added);
        Assert.Equal(2, step.Highlights.Removed.Length);
        Assert.Equal(2, step.After.Diagram.Wires.Length); // U -> G_z1 -> Y
        AssertSameTransfer(step);
        Assert.Equal(Atom("G1") * Atom("G2"), step.After.TransferFunction("U", "Y"));
    }

    [Fact]
    public void Formulas_AreGeneralThenSubstitution_AndResultOnlyWhenItDiffers()
    {
        ReductionStep step = ApplyFirst(Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n"));

        Assert.Equal(["G = G1*G2", "G_z1 = G1*G2"], step.Formulas.Select(TextFormatter.Format));
        Assert.Contains("szeregowo", step.Description.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void ThreeBlocksInSeries_TwoSteps_NamesCountInOrder()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> G3 -> Y\n");

        ReductionStep first = ApplyFirst(state);
        ReductionStep second = ApplyFirst(first.After);

        Assert.Equal(["G3", "G_z1"], BlockNames(first.After).Order());
        Assert.Equal(["G_z2"], BlockNames(second.After));
        Assert.Equal(Atom("G1") * Atom("G2") * Atom("G3"), second.After.TransferOf(second.After.Diagram.Elements.OfType<BlockElement>().Single().Id));
        Assert.Equal("G_z2 = G_z1*G3", TextFormatter.Format(second.Formulas[1]));
        Assert.Equal("G_z2 = G1*G2*G3", TextFormatter.Format(second.Formulas[2]));
        AssertSameTransfer(first);
        AssertSameTransfer(second);
    }

    [Fact]
    public void InsideALoop_TheForwardPathBlocksAreMerged()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> G2 -> P1 -> Y\nP1 -> H1 -> -S1\n");

        ReductionStep step = ApplyFirst(state);

        Assert.Equal(["G_z1", "H1"], BlockNames(step.After).Order());
        Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        AssertSameTransfer(step);
    }

    [Fact]
    public void Match_IsOnlyWhereTheOutputGoesToExactlyOneBlock()
    {
        // G1 leads to a pickoff node, so it is not in series with anything; G2 -> G3 is.
        ReductionState state = Start("wejścia: U\nwyjścia: Y1, Y2\nU -> G1 -> P1 -> G2 -> G3 -> Y1\nP1 -> Y2\n");

        RuleMatch match = Assert.Single(Rule.FindMatches(state));

        Assert.Equal(["G2", "G3"], match.ElementIds.Select(id => state.Diagram.Elements.First(e => e.Id == id).Name));
    }

    [Fact]
    public void NoBlocksInSeries_NoMatch()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n")));
    }

    [Fact]
    public void ReversedFeedbackBlocks_AreMerged_KeepingTheOrientation()
    {
        Diagram parsed = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> H2 -> -S1\n");
        foreach (BlockElement h in parsed.Elements.OfType<BlockElement>().Where(b => b.Name.StartsWith('H')).ToArray())
        {
            parsed = parsed.ReplaceElement(h with { Orientation = Orientation.Left });
        }

        ReductionState state = ReductionState.Start(parsed);
        ReductionStep step = Rule.Apply(state, Rule.FindMatches(state).Single());

        BlockElement merged = step.After.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal(Orientation.Left, merged.Orientation);
        Assert.Equal(Atom("H1") * Atom("H2"), step.After.TransferOf(merged.Id));
        AssertSameTransfer(step);
    }

    [Fact]
    public void ResultHasNoOverlappingElements()
    {
        ReductionStep step = ApplyFirst(Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> G3 -> Y\n"));

        Diagram d = step.After.Diagram;
        Assert.Same(d, Tidy.Resolve(d));
    }

    [Fact]
    public void NameInUse_IsSkipped()
    {
        ReductionStep step = ApplyFirst(Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> G_z1 -> Y\n"));

        Assert.Contains("G_z2", BlockNames(step.After));
    }

    [Fact]
    public void BeforeStateIsNotChanged()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");
        Diagram before = state.Diagram;

        ApplyFirst(state);

        Assert.Same(before, state.Diagram);
        Assert.Equal(0, state.SubstituteCount);
    }
}
