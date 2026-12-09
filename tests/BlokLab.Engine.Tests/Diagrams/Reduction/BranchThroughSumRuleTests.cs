using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class BranchThroughSumRuleTests
{
    private static readonly BranchThroughSumRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep Apply(ReductionState state, string first, string target) =>
        Rule.Apply(state, Rule.FindMatches(state).First(m => state.Diagram.Elements.First(e => e.Id == m.ElementIds[0]).Name == first && state.Diagram.Elements.First(e => e.Id == m.ElementIds[2]).Name == target));

    private const string Before = "wejścia: U, Z\nwyjścia: Y, W\nU -> P1\nP1 -> S1 -> Y\nZ -> -S1\nP1 -> G1 -> W\n";
    private const string Behind = "wejścia: U, Z\nwyjścia: Y, W\nU -> S1 -> P1 -> Y\nZ -> -S1\nP1 -> G1 -> W\n";

    [Fact]
    public void BranchBeforeTheJunction_MovesBehindIt_WithAnExtraJunction()
    {
        ReductionState state = Start(Before);

        ReductionStep step = Apply(state, "P1", "G1");

        Assert.Equal("branch-through-sum", step.RuleId);
        Assert.Equal(2, step.After.Diagram.Elements.OfType<SumElement>().Count());
        SumElement extra = step.After.Diagram.Elements.OfType<SumElement>().Single(s => s.Name != "S1");
        Assert.Equal([Sign.Plus, Sign.Plus], extra.Inputs.Select(i => i.Sign)); // S1 + (the flipped −Z)
        Assert.Contains(extra.Id, step.Highlights.Added);
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Equal(RationalFunction.Zero, step.After.TransferFunction("Z", "W"));
    }

    [Fact]
    public void BranchBehindTheJunction_MovesBeforeIt_WithACopyOfTheJunction()
    {
        ReductionState state = Start(Behind);

        ReductionStep step = Apply(state, "S1", "G1");

        SumElement extra = step.After.Diagram.Elements.OfType<SumElement>().Single(s => s.Name != "S1");
        Assert.Equal([Sign.Plus, Sign.Minus], extra.Inputs.Select(i => i.Sign));
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Equal(RationalFunction.Constant(-1) * RationalFunction.Of(new Symbol("G1")), step.After.TransferFunction("Z", "W"));
    }

    [Fact]
    public void InsideALoop_BothDirectionsKeepTheTransferFunctions()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y, W\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> G2 -> W\n");

        foreach (RuleMatch match in Rule.FindMatches(state))
        {
            BranchBeforeBlockRuleTests.AssertSameTransfers(Rule.Apply(state, match));
        }
    }

    [Fact]
    public void ResultHasNoOverlappingElements()
    {
        ReductionStep step = Apply(Start(Before), "P1", "G1");

        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
    }

    [Fact]
    public void EngineStage_IsUsedOnlyAfterTheSearchFails_SoSolvableDiagramsAreUnchanged()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y, W\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> G2 -> W\n");

        ReductionResult on = ReductionEngine.Solve(diagram, "U", "Y", new ReductionOptions { ExactCheck = true });
        ReductionResult off = ReductionEngine.Solve(diagram, "U", "Y", new ReductionOptions { ExactCheck = true, UseBranchThroughSum = false });

        Assert.True(on.IsComplete);
        Assert.Equal(off.Steps.Select(s => s.RuleId), on.Steps.Select(s => s.RuleId));
        Assert.DoesNotContain(on.Steps, s => s.RuleId == "branch-through-sum");
    }

    [Fact]
    public void NoMatch_WhenTheJunctionHasOneInput_OrNoNodeIsAround()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> Y\n")));
        Assert.Empty(Rule.FindMatches(Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> Y\nZ -> S1\n")));
    }
}
