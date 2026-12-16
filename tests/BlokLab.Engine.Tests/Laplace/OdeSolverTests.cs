using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

public sealed class OdeSolverTests
{
    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var parseError), parseError?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? error), error);
        return solution;
    }

    private static string Result(OdeSolution solution) => TextFormatter.Format(solution.Solution.Result);

    private static BigRational Q(int numerator, int denominator = 1) => new(numerator, denominator);

    [Fact]
    public void Task3_HalfOfTheSum_GivesTwoEToMinusTTimesTPlusOne()
    {
        OdeSolution solution = Solve("½(z' + z) = e^(-t), z(0+) = 2");
        Assert.Equal(
            [new TimeTerm(2, 0, -1), new TimeTerm(2, 1, -1)],
            solution.Result.OrderBy(t => t.Power));
        Assert.Equal("z(t) = 2*e^(-t)*(1 + t)", Result(solution));
    }

    [Fact]
    public void Task3_WithASlash_IsTheSame() =>
        Assert.Equal(Result(Solve("½(z' + z) = e^(-t), z(0+) = 2")), Result(Solve("1/2(z'+z)=e^-t, z(0)=2")));

    [Fact]
    public void Task4_TermsOnBothSides()
    {
        OdeSolution solution = Solve("3x' + e^(-t) + x = 4, x(0+) = 1");
        Assert.Equal(
            [new TimeTerm(4, 0, 0), new TimeTerm(Q(-7, 2), 0, Q(-1, 3)), new TimeTerm(Q(1, 2), 0, -1)],
            solution.Result);
    }

    [Fact]
    public void Task5_DoublePole()
    {
        OdeSolution solution = Solve("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4");
        Assert.Equal("v(t) = 2*e^(-2*t)*(1 + 4*t)", Result(solution));
    }

    [Fact]
    public void Task6_ComplexPair()
    {
        OdeSolution solution = Solve("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");
        Assert.Equal(
            [new TimeTerm(1, 0, -2, TimeShape.Cosine, 3), new TimeTerm(Q(2, 3), 0, -2, TimeShape.Sine, 3)],
            solution.Result);
    }

    [Theory]
    [InlineData("½(z' + z) = e^(-t), z(0+) = 2")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0")]
    [InlineData("x''' + 6x'' + 11x' + 6x = 6, x(0)=0, x'(0)=0, x''(0)=0")]
    [InlineData("x'''' - x = 0, x(0)=1, x'(0)=0, x''(0)=0, x'''(0)=0")]
    [InlineData("x'' + 4x = sin(t)")]
    [InlineData("x'' + x = t, x(0) = 1")]
    [InlineData("y' + 2y = t e^(-2t), y(0) = 1")]
    [InlineData("d2x/dt2 + 3 dx/dt + 2x = 1(t)")]
    [InlineData("x'' + 2x' + 5x = e^(-t), x(0) = 0, x'(0) = 1")]
    [InlineData("x'' + 3x' + 2x = e^(-3t)cos(2t), x(0) = 0, x'(0) = 1")]
    [InlineData("x' - x = cosh(t)")]
    [InlineData("2x'' = -8x + 4, x(0) = 1")]
    public void EverySolution_IsCheckedByThreeMethods(string text)
    {
        OdeSolution solution = Solve(text);
        Assert.Empty(solution.Solution.Warnings);
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.Equal(8, solution.Solution.Steps.Length);
    }

    [Fact]
    public void Steps_FollowTheStyleOfTheClasses()
    {
        string text = SolutionTextWriter.Write(Solve("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4").Solution);
        Assert.Contains("Rozpiszemy każdy element po kolei", text, StringComparison.Ordinal);
        Assert.Contains("s²V(s) − 2s − 4", text, StringComparison.Ordinal);
        Assert.Contains("V(s)(s² + 4s + 4) = 2s + 12", text, StringComparison.Ordinal);
        Assert.Contains("(2(s + 2) + 8)/(s + 2)²", text, StringComparison.Ordinal);
        Assert.Contains("zgodne z warunkami początkowymi", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CompletingTheSquare_IsShownForTask6()
    {
        string text = SolutionTextWriter.Write(Solve("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0").Solution);
        Assert.Contains("(s + 2)/((s + 2)² + 3²)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ZeroConditionsWithoutForcing_GiveTheZeroFunction()
    {
        OdeSolution solution = Solve("x'' + x' - x = 0");
        Assert.Empty(solution.Result);
        Assert.Equal("x(t) = 0", Result(solution));
        Assert.Equal(6, solution.Solution.Steps.Length);
    }

    [Fact]
    public void IrrationalPoles_GiveAPolishMessage()
    {
        Assert.True(OdeParser.TryParse("x'' + x' - x = 0, x(0) = 1", out OdeTask? task, out _));
        Assert.False(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out _, out string? error));
        Assert.Contains("niewymierne", error, StringComparison.Ordinal);
    }
}
