using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Tasks;

/// <summary>Eight worked "time response" tasks: y(t) was expanded into partial fractions by hand and is compared with the program at several times.</summary>
public class ResponseWorkedTasksTests
{
    private static readonly double[] Times = [0, 0.25, 0.5, 1, 2, 3.5];

    public static TheoryData<string, ResponseInput, Func<double, double>> Tasks => new()
    {
        // 2/(s+4), step: Y = 2/(s(s+4)) = 1/2 (1/s - 1/(s+4)).
        { "2/(s+4)", ResponseInput.Step, t => 0.5 - (0.5 * Math.Exp(-4 * t)) },
        // 1/((s+1)(s+3)), step: 1/3 - 1/2 e^-t + 1/6 e^-3t (residues 1/3, -1/2, 1/6).
        { "1/((s+1)*(s+3))", ResponseInput.Step, t => (1.0 / 3) - (0.5 * Math.Exp(-t)) + (Math.Exp(-3 * t) / 6) },
        // 6/(s(s+2)), step: Y = 6/(s^2 (s+2)) = 3/s^2 - (3/2)/s + (3/2)/(s+2).
        { "6/(s*(s+2))", ResponseInput.Step, t => (3 * t) - 1.5 + (1.5 * Math.Exp(-2 * t)) },
        // 4/(s^2+4), step: Y = 1/s - s/(s^2+4).
        { "4/(s^2+4)", ResponseInput.Step, t => 1 - Math.Cos(2 * t) },
        // 10/(s^2+2s+10), step: Y = 1/s - (s+2)/((s+1)^2+9), so 1 - e^-t (cos 3t + 1/3 sin 3t).
        { "10/(s^2+2*s+10)", ResponseInput.Step, t => 1 - (Math.Exp(-t) * (Math.Cos(3 * t) + (Math.Sin(3 * t) / 3))) },
        // 2/(s+1)^2, impulse: the transform of t e^-t is 1/(s+1)^2.
        { "2/(s+1)^2", ResponseInput.Impulse, t => 2 * t * Math.Exp(-t) },
        // 1/(s+2), ramp: Y = 1/(s^2 (s+2)) = (1/2)/s^2 - (1/4)/s + (1/4)/(s+2).
        { "1/(s+2)", ResponseInput.Ramp, t => (t / 2) - 0.25 + (0.25 * Math.Exp(-2 * t)) },
        // (s+3)/((s+1)(s+2)), step: 3/2 - 2 e^-t + 1/2 e^-2t (residues 3/2, -2, 1/2).
        { "(s+3)/((s+1)*(s+2))", ResponseInput.Step, t => 1.5 - (2 * Math.Exp(-t)) + (0.5 * Math.Exp(-2 * t)) },
    };

    [Theory]
    [MemberData(nameof(Tasks))]
    public void WorkedTask_MatchesTheHandComputedResponse(string transfer, ResponseInput input, Func<double, double> expected)
    {
        TimeFunction response = AnalyticResponse.Of(BlockValues.Parse(transfer), input).Time;

        foreach (double t in Times)
        {
            Assert.Equal(expected(t), ResponseComparison.At(response, t), 9);
        }
    }

    [Theory]
    [InlineData("2/(s+4)")]
    [InlineData("1/((s+1)*(s+3))")]
    [InlineData("6/(s*(s+2))")]
    [InlineData("4/(s^2+4)")]
    [InlineData("10/(s^2+2*s+10)")]
    [InlineData("2/(s+1)^2")]
    [InlineData("1/(s+2)")]
    [InlineData("(s+3)/((s+1)*(s+2))")]
    public void WorkedTask_IsSolvedByTheTaskType_WithTheCheckOfTheTransform(string transfer)
    {
        TaskResult result = new ResponseTaskType().Solve(transfer);

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        Assert.All(result.Solutions, solution => Assert.Contains("transformata wyniku", solution.VerifiedBy));
    }
}
