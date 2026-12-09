using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class SumMergeRuleTests
{
    private static readonly SumMergeRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep ApplyFirst(ReductionState state) => Rule.Apply(state, Rule.FindMatches(state).First());

    private static void AssertSameTransfers(ReductionStep step)
    {
        foreach (InputElement input in step.Before.Diagram.Elements.OfType<InputElement>())
        {
            Assert.Equal(step.Before.TransferFunction(input.Name, "Y"), step.After.TransferFunction(input.Name, "Y"));
        }
    }

    private static string[] SignsOf(ReductionStep step) => [.. step.After.Diagram.Elements.OfType<SumElement>().Single().Inputs.Select(i => i.Sign == Sign.Plus ? "+" : "-")];

    [Fact]
    public void TwoJunctions_BecomeOne_WithSignsKept()
    {
        ReductionState state = Start("wejścia: U, A, B\nwyjścia: Y\nU -> S1 -> S2 -> Y\nA -> -S1\nB -> S2\n");

        ReductionStep step = ApplyFirst(state);

        Assert.Equal(["+", "-", "+"], SignsOf(step));
        Assert.Equal(["sum-merge"], [step.RuleId]);
        Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Equal(3, step.After.Diagram.Wires.Count(w => w.To.ElementId == step.After.Diagram.Elements.OfType<SumElement>().Single().Id));
        AssertSameTransfers(step);
    }

    [Fact]
    public void MinusLink_FlipsTheMergedSigns()
    {
        ReductionState state = Start("wejścia: U, A, B\nwyjścia: Y\nB -> S2 -> Y\nU -> S1 -> -S2\nA -> -S1\n");

        ReductionStep step = ApplyFirst(state);

        Assert.Equal(["+", "-", "+"], SignsOf(step)); // B, then U flipped, then A flipped
        AssertSameTransfers(step);
    }

    [Fact]
    public void ThroughBlocks_IsNotMerged()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U, A\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> Y\nA -> S2\nA -> S1\n")));
    }

    [Fact]
    public void JunctionWithTwoDestinations_IsNotMerged()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> S2 -> Y\nP1 -> S2\n")));
    }

    [Fact]
    public void SeveralJunctionsInARow_AreMergedOneByOne()
    {
        ReductionState state = Start("wejścia: A, B, C, D\nwyjścia: Y\nA -> S1 -> S2 -> S3 -> Y\nB -> S1\nC -> S2\nD -> -S3\n");

        ReductionStep first = ApplyFirst(state);
        ReductionStep second = ApplyFirst(first.After);

        Assert.Single(second.After.Diagram.Elements.OfType<SumElement>());
        Assert.Empty(Rule.FindMatches(second.After));
        AssertSameTransfers(first);
        AssertSameTransfers(second);
        Assert.Equal(["+", "+", "+", "-"], SignsOf(second).Order());
    }

    [Fact]
    public void Highlights_MarkTheRemovedAndTheChangedJunction()
    {
        ReductionState state = Start("wejścia: U, A\nwyjścia: Y\nU -> S1 -> S2 -> Y\nA -> S2\nA -> S1\n");
        ReductionStep step = ApplyFirst(state);

        Assert.Equal([state.Diagram.FindByName("S1")!.Id], step.Highlights.Removed);
        Assert.Equal([state.Diagram.FindByName("S2")!.Id], step.Highlights.Changed);
    }
}
