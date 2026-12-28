using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

/// <summary>The third method (LRR-010): RK45 with error control agrees with the exact result below 1e−8 at 200 points.</summary>
public sealed class OdeRk45Tests
{
    private static (OdeTask Task, OdeSolution Solution) Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return (task, solution);
    }

    // The equations of the substitution check without parameters.
    public static TheoryData<string> NumericEquations =>
    [
        "½(z' + z) = e^(-t), z(0+) = 2",
        "3x' + e^(-t) + x = 4, x(0+) = 1",
        "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4",
        "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0",
        "x'' + 3x' + 2x = 1(t), x(0) = 0, x'(0) = 0",
        "x''' + 6x'' + 11x' + 6x = 6, x(0) = 0, x'(0) = 0, x''(0) = 0",
        "x'' + 3x' + 2x = e^(-3t)cos(2t), x(0) = 0, x'(0) = 1",
        "x'' + 4x = sin(2t), x(0) = 0, x'(0) = 0",
        "x'' + x = cos(t), x(0) = 1, x'(0) = 0",
        "x'''' - x = 0, x(0) = 1, x'(0) = 0, x''(0) = 0, x'''(0) = 0",
        "x' + 2x = t, x(0) = 1",
        "x'' - x = e^t, x(0) = 0, x'(0) = 0",
        "x'' + 2x' + x = t e^(-t), x(0) = 1, x'(0) = -1",
    ];

    [Theory]
    [MemberData(nameof(NumericEquations))]
    public void TheSimulation_AgreesWithTheExactResult(string text)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);

        double? difference = OdeRk45.MaxRelativeDifference(task.Equation, task.ConditionsOrZero(), solution.Result);

        Assert.NotNull(difference);
        Assert.True(difference < OdeRk45.Threshold, $"{text}: {difference}");
        Assert.True(OdeRk45.Agrees(task.Equation, task.ConditionsOrZero(), solution.Result));
    }

    [Theory]
    [MemberData(nameof(NumericEquations))]
    public void ABrokenResult_ExceedsTheThreshold(string text)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);
        ParamTimeTerm[] broken = [.. solution.Result, new ParamTimeTerm(RationalFunction.Constant(new BigRational(1, 1000)), 0, RationalFunction.Constant(new BigRational(-1)))];

        Assert.False(OdeRk45.Agrees(task.Equation, task.ConditionsOrZero(), broken), text);
    }

    [Fact]
    public void TheCurve_Has201Points_ForThePlot()
    {
        (OdeTask task, _) = Solve("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4");

        IReadOnlyList<(double Time, double Value)>? curve = OdeRk45.Simulate(task.Equation, task.ConditionsOrZero());

        Assert.NotNull(curve);
        Assert.Equal(201, curve.Count);
        Assert.Equal((0.0, 2.0), curve[0]);
        Assert.Equal(10.0, curve[^1].Time, 12);
    }

    [Fact]
    public void Parameters_CannotBeSimulated()
    {
        (OdeTask task, OdeSolution solution) = Solve("L i' + R i = E, i(0) = 0");

        Assert.Null(OdeRk45.Agrees(task.Equation, task.ConditionsOrZero(), solution.Result));
    }
}
