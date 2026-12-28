using BlokLab.Algebra;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

/// <summary>The data of the plot of a solution (LDZ-011): the time range from the slowest pole, x(0⁺), x(∞).</summary>
public sealed class OdePlotTests
{
    private static RationalFunction Number(long numerator, long denominator = 1) => RationalFunction.Constant(new BigRational(numerator, denominator));

    [Fact]
    public void APoleAtMinusOneThird_GivesAbout15Seconds()
    {
        // x = 4 − (7/2)e^(−t/3) + ½e^(−t): the slowest pole −1/3, 5 time constants = 15 s.
        ParamTimeTerm[] result = [new(Number(4), 0, Number(0)), new(Number(-7, 2), 0, Number(-1, 3)), new(Number(1, 2), 0, Number(-1))];

        Assert.Equal(15, OdePlot.EndTime(result)!.Value, 6);
    }

    [Fact]
    public void AnOscillationWithOmega3_GivesAtLeastThreePeriods()
    {
        // y = e^(−2t)(cos 3t + ⅔ sin 3t): 5/2 = 2.5 s from the decay, but three periods are 2π ≈ 6.28 s.
        ParamTimeTerm[] result = [new(Number(1), 0, Number(-2), TimeShape.Cosine, Number(3)), new(Number(2, 3), 0, Number(-2), TimeShape.Sine, Number(3))];

        Assert.True(OdePlot.EndTime(result) >= 6.28, $"{OdePlot.EndTime(result)}");
    }

    [Fact]
    public void NothingDecays_GivesTenSeconds() => Assert.Equal(10, OdePlot.EndTime([new ParamTimeTerm(Number(1), 1, Number(0))]));

    [Fact]
    public void TheInitialAndFinalValues_AreRead()
    {
        ParamTimeTerm[] result = [new(Number(4), 0, Number(0)), new(Number(-7, 2), 0, Number(-1, 3)), new(Number(1, 2), 0, Number(-1))];

        Assert.Equal(1, OdePlot.Initial(result)!.Value, 12);
        Assert.Equal(4, OdePlot.Final(result));
        Assert.Null(OdePlot.Final([new ParamTimeTerm(Number(1), 0, Number(0), TimeShape.Sine, Number(2))]));
    }

    [Fact]
    public void TheSimulationPoints_LieOnTheExactCurve()
    {
        Assert.True(OdeParser.TryParse("3x' + e^(-t) + x = 4, x(0+) = 1", out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out _));
        double end = OdePlot.EndTime(solution.Result)!.Value;

        IReadOnlyList<(double Time, double Value)> exact = OdePlot.Curve(solution.Result, end)!;
        IReadOnlyList<(double Time, double Value)> simulated = OdeRk45.Simulate(task.Equation, task.ConditionsOrZero(), end, OdePlot.SimulationPoints)!;

        Assert.Equal(OdePlot.CurvePoints + 1, exact.Count);
        Assert.All(simulated, point => Assert.Equal(exact[(int)Math.Round(point.Time / end * OdePlot.CurvePoints)].Value, point.Value, 8));
    }
}
