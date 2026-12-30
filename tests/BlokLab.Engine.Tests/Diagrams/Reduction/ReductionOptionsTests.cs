using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionOptionsTests
{
    // Two ways with one move each: a branch before a block (no inverse block, more steps) or after it (inverse block, fewer steps).
    private const string Choice = "wejścia: U, Z\nwyjścia: Y\nU -> S1 -> P1 -> G1 -> P2 -> G2 -> S2 -> S3 -> Y\nP1 -> H1 -> S3\nP2 -> H2 -> -S1\nZ -> S1\nZ -> S2\n";

    private static string[] Rules(ReductionOptions options) =>
        [.. ReductionEngine.Solve(BlokScriptParser.Parse(Choice), "U", "Y", options with { ExactCheck = true }).Steps.Select(s => s.RuleId)];

    [Fact]
    public void Defaults_FollowTheStrategy()
    {
        ReductionOptions options = new();

        Assert.True(options.AvoidInverseBlocks);
        Assert.True(options.UseBranchThroughSum);
        Assert.Equal(3, options.MaxMoves);
        Assert.Equal(15_000, options.TimeLimitMilliseconds);
        Assert.True(options.MasonFallback);
    }

    [Fact]
    public void AvoidingInverseBlocks_PicksTheWayWithoutThem()
    {
        string[] avoid = Rules(new ReductionOptions());
        string[] allow = Rules(new ReductionOptions { AvoidInverseBlocks = false });

        Assert.Contains("branch-before-block", avoid);
        Assert.DoesNotContain("branch-after-block", avoid);
        Assert.Contains("branch-after-block", allow);
        Assert.True(allow.Length < avoid.Length);
    }

    [Fact]
    public void NoMoves_FallsBackToMason()
    {
        ReductionResult result = ReductionEngine.Solve(BlokScriptParser.Parse(Choice), "U", "Y", new ReductionOptions { MaxMoves = 0, ExactCheck = true });

        Assert.True(result.UsedMasonFallback);
    }

    [Fact]
    public void TinyStateLimit_ReportsTheLimit()
    {
        ReductionResult result = ReductionEngine.Solve(BlokScriptParser.Parse(Choice), "U", "Y", new ReductionOptions { MaxStates = 0, ExactCheck = true });

        Assert.True(result.LimitExceeded);
        Assert.True(result.UsedMasonFallback);
    }
}
