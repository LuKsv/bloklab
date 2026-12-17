using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The task notation of differential equations (docs/DSL.md §10): what is accepted and what is refused with a Polish message.</summary>
public class OdeParserTests
{
    private const string NotAtZero = "warunki podaj w t = 0";

    [Theory]
    [InlineData("x' + x = 0, x(1) = 2", 14)]
    [InlineData("x' + x = 0, x(2) = 1", 14)]
    [InlineData("x'' + x = 0, x(0) = 1, x'(1/2) = 0", 26)]
    [InlineData("x' + x = 0, x(-1) = 2", 14)]
    [InlineData("x' + x = 0, x(t) = 2", 14)]
    public void AConditionAtAnotherPoint_IsRefused_NotTakenAsZero(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Contains(NotAtZero, error.Message, StringComparison.Ordinal);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("x' + x = 0, x(0) = 2")]
    [InlineData("x' + x = 0, x(0+) = 2")]
    [InlineData("x' + x = 0, x(0⁺) = 2")]
    [InlineData("x' + x = 0, x(0-) = 2")]
    [InlineData("x' + x = 0, x(0⁻) = 2")]
    public void TheInitialPoint_MayBeWrittenAsZeroPlusOrMinus(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out ParseError? error), error?.Message);

        Assert.True(task.Conditions.ContainsKey(0));
    }

    [Fact]
    public void AConditionWithoutThePoint_AsksForIt()
    {
        Assert.False(OdeParser.TryParse("x' + x = 0, x = 2", out _, out ParseError? error));

        Assert.Contains("x(0) = 1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ATowerOfExponents_IsReadFromTheRight()
    {
        Assert.False(OdeParser.TryParse("x' + x = e^t^2", out _, out ParseError? error));
        Assert.Contains("a·t", error.Message, StringComparison.Ordinal);

        Assert.False(OdeParser.TryParse("x' + x = e^(t)^2", out _, out error));
        Assert.Contains("a·t", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x' + x = t^2^1", "x' + x = t^2")]
    [InlineData("x' + x = 2^3^2", "x' + x = 512")]
    [InlineData("x' + x = 2^(3^2)", "x' + x = 512")]
    [InlineData("x' + x = (2^3)^2", "x' + x = 64")]
    [InlineData("x' + x = e^-2t", "x' + x = e^(-2t)")]
    public void Towers_AgreeWithTheParenthesizedForm(string text, string same)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? a, out ParseError? e1), e1?.Message);
        Assert.True(OdeParser.TryParse(same, out OdeTask? b, out ParseError? e2), e2?.Message);

        Assert.Equal(b.Equation.ToMathNode(), a.Equation.ToMathNode());
    }

    [Fact]
    public void ATooHighTower_IsRefused()
    {
        Assert.False(OdeParser.TryParse("x' + x = t^3^3", out _, out ParseError? error));

        Assert.Contains("do 20", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Order8_IsSolved_Quickly()
    {
        // (s + 1)⁸ X(s) = 1/s: eight equal poles and one more, the hardest task of the highest allowed order.
        const string Text = "x'''''''' + 8x''''''' + 28x'''''' + 56x''''' + 70x'''' + 56x''' + 28x'' + 8x' + x = 1";
        var clock = System.Diagnostics.Stopwatch.StartNew();

        Assert.True(OdeParser.TryParse(Text, out OdeTask? task, out ParseError? error), error?.Message);
        Assert.Equal(8, task.Equation.Order);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);

        Assert.Empty(solution.Solution.Warnings);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(1), $"Order 8 took {clock.Elapsed}.");
    }

    [Theory]
    [InlineData("x''''''''' + x = 0", 0)]
    [InlineData("x' + x''''''''''''''''''''''' = 0", 5)]
    [InlineData("d9x/dt9 + x = 0", 0)]
    public void AnOrderAbove8_IsRefused(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.StartsWith("Program rozwiązuje równania do rzędu 8", error.Message, StringComparison.Ordinal);
        Assert.Contains("primów", error.Message, StringComparison.Ordinal);
        Assert.Equal(position, error.Position);
    }
}
