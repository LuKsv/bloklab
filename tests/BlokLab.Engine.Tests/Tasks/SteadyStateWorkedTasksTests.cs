using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.SteadyState;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Tasks;

/// <summary>Eight worked "steady-state error" tasks, each computed by hand from Kp, Kv, Ka and checked through the task type.</summary>
public class SteadyStateWorkedTasksTests
{
    private static string AllText(TaskResult result) =>
        string.Join("\n", result.Solutions.SelectMany(solution => solution.Steps.SelectMany(step => step.Formulas).Append(solution.Result)).Select(TextFormatter.Format));

    // Open loop, system type, Kp, Kv, Ka (null = infinite), by hand.
    [Theory]
    [InlineData("1/(s+1)", 0, "1", "0", "0")]               // e_step = 1/2
    [InlineData("10/(s+2)", 0, "5", "0", "0")]              // e_step = 1/6
    [InlineData("4/(s*(s+2))", 1, null, "2", "0")]          // e_ramp = 1/2
    [InlineData("20/(s*(s+4))", 1, null, "5", "0")]         // e_ramp = 1/5
    [InlineData("2*(s+1)/(s*(s+2)*(s+3))", 1, null, "1/3", "0")] // e_ramp = 3
    [InlineData("9*(s+1)/(s^2*(s+3))", 2, null, null, "3")]   // s^3+3s^2+9s+9 stable, e_parabola = 1/3
    [InlineData("10*(s+1)/(s^2*(s+5))", 2, null, null, "2")]  // s^3+5s^2+10s+10 stable, e_parabola = 1/2
    [InlineData("4*(s+1)/(s^2*(s+4))", 2, null, null, "1")]   // s^3+4s^2+4s+4 stable, e_parabola = 1
    public void WorkedTask_HasTheHandComputedTypeAndConstants(string openLoop, int type, string? kp, string? kv, string? ka)
    {
        TaskResult result = new SteadyStateTaskType().Solve(openLoop);

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        ErrorConstants constants = ErrorConstants.Of(BlockValues.Parse(openLoop));
        Assert.Equal(type, constants.Type);
        AssertConstant(constants.Kp, kp);
        AssertConstant(constants.Kv, kv);
        AssertConstant(constants.Ka, ka);
        Assert.Contains($"typ {type}", AllText(result));
    }

    // Open loop, test signal, steady-state error by hand; the two ways (constants, final value theorem) must agree.
    [Theory]
    [InlineData("1/(s+1)", TestSignal.Step, "1/2")]
    [InlineData("10/(s+2)", TestSignal.Step, "1/6")]
    [InlineData("4/(s*(s+2))", TestSignal.Ramp, "1/2")]
    [InlineData("20/(s*(s+4))", TestSignal.Ramp, "1/5")]
    [InlineData("2*(s+1)/(s*(s+2)*(s+3))", TestSignal.Ramp, "3")]
    [InlineData("9*(s+1)/(s^2*(s+3))", TestSignal.Parabola, "1/3")]
    [InlineData("10*(s+1)/(s^2*(s+5))", TestSignal.Parabola, "1/2")]
    [InlineData("4*(s+1)/(s^2*(s+4))", TestSignal.Parabola, "1")]
    public void WorkedTask_ErrorMatchesByBothWays(string openLoop, TestSignal signal, string expected)
    {
        SteadyStateResult result = SteadyStateError.OfUnityFeedback(BlockValues.Parse(openLoop), signal);

        Assert.Equal(SteadyStateKind.Finite, result.ByConstants.Kind);
        Assert.Equal(BlockValues.Parse(expected), result.ByConstants.Value);
        Assert.Equal(BlockValues.Parse(expected), result.ByLimit.Value);
        Assert.True(result.Agree);
        Assert.True(new SteadyStateTaskType().Solve(openLoop).Succeeded);
    }

    private static void AssertConstant(ErrorConstant constant, string? expected)
    {
        if (expected is null)
        {
            Assert.True(constant.IsInfinite);
        }
        else
        {
            Assert.False(constant.IsInfinite);
            Assert.Equal(BlockValues.Parse(expected), constant.Value);
        }
    }
}
