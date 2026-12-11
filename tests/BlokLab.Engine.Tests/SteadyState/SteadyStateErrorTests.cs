using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.SteadyState;

namespace BlokLab.Engine.Tests.SteadyState;

public class SteadyStateErrorTests
{
    private static SteadyStateResult Of(string openLoop, TestSignal signal) => SteadyStateError.OfUnityFeedback(BlockValues.Parse(openLoop), signal);

    private static void Finite(SteadyStateValue value, string expected)
    {
        Assert.Equal(SteadyStateKind.Finite, value.Kind);
        Assert.Equal(BlockValues.Parse(expected), value.Value);
    }

    // Worked by hand from Kp, Kv, Ka; both ways must give the same.

    [Theory]
    [InlineData("5/((s+1)(s+2))", TestSignal.Step, "2/7")]
    [InlineData("10/(s(s+2))", TestSignal.Step, "0")]
    [InlineData("10/(s(s+2))", TestSignal.Ramp, "1/5")]
    [InlineData("4(s+1)/(s^2(s+4))", TestSignal.Ramp, "0")]
    [InlineData("4(s+1)/(s^2(s+4))", TestSignal.Parabola, "1")]
    [InlineData("20/(s(s+4)(s+5))", TestSignal.Ramp, "1")]
    [InlineData("K/(s(s+1))", TestSignal.Ramp, "1/K")]
    [InlineData("K/(s+1)", TestSignal.Step, "1/(1+K)")]
    public void FiniteErrors_AgreeByBothWays(string openLoop, TestSignal signal, string expected)
    {
        SteadyStateResult result = Of(openLoop, signal);

        Finite(result.ByConstants, expected);
        Finite(result.ByLimit, expected);
        Assert.True(result.Agree);
    }

    [Theory]
    [InlineData("5/((s+1)(s+2))", TestSignal.Ramp)]
    [InlineData("5/((s+1)(s+2))", TestSignal.Parabola)]
    [InlineData("10/(s(s+2))", TestSignal.Parabola)]
    public void ATooDemandingInput_GivesAnUnlimitedError(string openLoop, TestSignal signal)
    {
        SteadyStateResult result = Of(openLoop, signal);

        Assert.Equal(SteadyStateKind.Infinite, result.ByConstants.Kind);
        Assert.Equal(SteadyStateKind.Infinite, result.ByLimit.Kind);
        Assert.True(result.Agree);
    }

    [Fact]
    public void AnUnstableLoop_HasNoSteadyState()
    {
        // 1/(1 + 10/(s(s+1)(s+2))) has closed-loop poles s^3 + 3s^2 + 2s + 10: two in the right half-plane.
        SteadyStateResult result = Of("10/(s(s+1)(s+2))", TestSignal.Step);

        Assert.False(result.Stable);
        Assert.Equal(SteadyStateKind.None, result.ByConstants.Kind);
        Assert.Equal(SteadyStateKind.None, result.ByLimit.Kind);
    }

    [Fact]
    public void AStableLoop_IsReportedStable_AndAParameterLeavesItOpen()
    {
        Assert.True(Of("10/(s(s+2))", TestSignal.Ramp).Stable);
        Assert.Null(Of("K/(s(s+1))", TestSignal.Ramp).Stable);
    }

    [Fact]
    public void ErrorTransfer_IsOneOverOnePlusTheOpenLoop() =>
        Assert.Equal(BlockValues.Parse("s(s+2)/(s(s+2)+10)"), Of("10/(s(s+2))", TestSignal.Step).ErrorTransfer);
}
