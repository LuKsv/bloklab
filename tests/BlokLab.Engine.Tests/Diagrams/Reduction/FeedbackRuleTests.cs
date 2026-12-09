using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class FeedbackRuleTests
{
    private static readonly FeedbackRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep ApplyFirst(ReductionState state) => Rule.Apply(state, Rule.FindMatches(state).First());

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    private static void AssertSameTransfers(ReductionStep step)
    {
        foreach (InputElement input in step.Before.Diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in step.Before.Diagram.Elements.OfType<OutputElement>())
            {
                Assert.Equal(step.Before.TransferFunction(input.Name, output.Name), step.After.TransferFunction(input.Name, output.Name));
            }
        }
    }

    private const string Negative = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    [Fact]
    public void NegativeFeedback_BecomesGOverOnePlusGH()
    {
        ReductionStep step = ApplyFirst(Start(Negative));

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(Atom("G1") / (RationalFunction.One + (Atom("G1") * Atom("H1"))), step.After.TransferOf(merged.Id));
        Assert.Equal("feedback", step.RuleId);
        Assert.Equal(["G_z = G/(1 + G*H)", "G_z1 = G1/(1 + G1*H1)"], step.Formulas.Select(TextFormatter.Format));
        Assert.Empty(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Empty(step.After.Diagram.Elements.OfType<BranchElement>());
        AssertSameTransfers(step);
    }

    [Fact]
    public void PositiveFeedback_UsesOneMinusGH()
    {
        ReductionStep step = ApplyFirst(Start(Negative.Replace("-S1", "S1", StringComparison.Ordinal)));

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(Atom("G1") / (RationalFunction.One - (Atom("G1") * Atom("H1"))), step.After.TransferOf(merged.Id));
        Assert.Equal("G_z1 = G1/(1 - G1*H1)", TextFormatter.Format(step.Formulas[1]));
        AssertSameTransfers(step);
    }

    [Fact]
    public void UnityFeedback_HasHEqualOne()
    {
        ReductionStep step = ApplyFirst(Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n"));

        Assert.Equal("G_z1 = G1/(1 + G1)", TextFormatter.Format(step.Formulas[1]));
        Assert.Equal(Atom("G1") / (RationalFunction.One + Atom("G1")), step.After.TransferFunction("U", "Y"));
        AssertSameTransfers(step);
    }

    [Fact]
    public void EmptyMainPath_HasGEqualOne()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> H1 -> -S1\n");

        ReductionStep step = ApplyFirst(state);

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(RationalFunction.One / (RationalFunction.One + Atom("H1")), step.After.TransferOf(merged.Id));
        Assert.Equal("G_z1 = 1/(1 + H1)", TextFormatter.Format(step.Formulas[1]));
        AssertSameTransfers(step);
    }

    [Fact]
    public void JunctionWithOtherInputs_KeepsThem()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nZ -> -S1\n");

        ReductionStep step = ApplyFirst(state);

        SumElement sum = Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Equal([Sign.Plus, Sign.Minus], sum.Inputs.Select(i => i.Sign));
        Assert.Contains(sum.Id, step.Highlights.Changed);
        AssertSameTransfers(step);
    }

    [Fact]
    public void NodeWithOtherOutputs_StaysAndKeepsTheirSignal()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y, W\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> W\n");

        ReductionStep step = ApplyFirst(state);

        Assert.Single(step.After.Diagram.Elements.OfType<BranchElement>());
        AssertSameTransfers(step);
        Assert.Equal(step.After.TransferFunction("U", "Y"), step.After.TransferFunction("U", "W"));
    }

    [Fact]
    public void TwoFeedbackPaths_EachCanBeReducedAndTheResultIsRight()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> H2 -> -S1\n");

        Assert.Equal(2, Rule.FindMatches(state).Count());
        ReductionStep step = ApplyFirst(state);

        AssertSameTransfers(step);
        Assert.Single(Rule.FindMatches(step.After)); // the other feedback is still a loop
    }

    [Fact]
    public void UnitPositiveLoop_WithZeroDenominator_IsNotMatched()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> S1\n");

        Assert.Empty(Rule.FindMatches(state));
    }

    [Fact]
    public void NoLoop_NoMatch_AndJunctionWithOneInputIsSkipped()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n")));
    }

    [Fact]
    public void ResultHasNoOverlappingElements()
    {
        ReductionStep step = ApplyFirst(Start(Negative));

        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
    }
}
