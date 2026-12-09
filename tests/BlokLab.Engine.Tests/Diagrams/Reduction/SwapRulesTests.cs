using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class SwapRulesTests
{
    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static string Name(ReductionState s, string id) => s.Diagram.Elements.First(e => e.Id == id).Name;

    [Fact]
    public void SumSwap_KeepsEverySignal()
    {
        ReductionState state = Start("wejścia: X, A, B\nwyjścia: Y\nX -> S1 -> S2 -> Y\nA -> -S1\nB -> S2\n");
        SumSwapRule rule = new();

        ReductionStep step = rule.Apply(state, rule.FindMatches(state).First(m => Name(state, m.ElementIds[2]) == "A" && Name(state, m.ElementIds[3]) == "B"));

        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Equal("sum-swap", step.RuleId);
        Assert.Equal(RationalFunction.Constant(-1), step.After.TransferFunction("A", "Y"));
        Assert.Equal(2, step.After.Diagram.Elements.OfType<SumElement>().Count());
    }

    [Fact]
    public void SumSwap_WithAMinusLink_FlipsTheSwappedSigns()
    {
        ReductionState state = Start("wejścia: X, A, B\nwyjścia: Y\nB -> S2 -> Y\nX -> S1\nS1 -> -S2\nA -> -S1\n");
        SumSwapRule rule = new();

        ReductionStep step = rule.Apply(state, rule.FindMatches(state).First(m => Name(state, m.ElementIds[2]) == "A" && Name(state, m.ElementIds[3]) == "B"));

        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Equal(RationalFunction.Constant(1), step.After.TransferFunction("A", "Y"));
    }

    [Fact]
    public void SumSwap_NoMatch_WhenNotNeighbours()
    {
        Assert.Empty(new SumSwapRule().FindMatches(Start("wejścia: X, A\nwyjścia: Y\nX -> S1 -> G1 -> S2 -> Y\nA -> S1\nA -> S2\n")));
    }

    [Fact]
    public void NeighbouringBranches_NeverSurviveAStep_BecauseTheTidyingMergesThem()
    {
        // Rule 3.7 (swapping and merging neighbouring pickoff nodes) is done by the tidying after every step.
        ReductionState state = Start("wejścia: U\nwyjścia: Y1, Y2, Y3\nU -> P1\nP1 -> P2\nP1 -> Y1\nP2 -> Y2\nP2 -> Y3\n");

        CleanupResult result = ReductionCleanup.Run(state);

        Assert.Single(result.State.Diagram.Elements.OfType<BranchElement>());
    }
}
