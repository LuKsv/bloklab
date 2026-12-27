using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>G(s) = X(s)/U(s) at zero initial values (LRR-018), compared with the hand calculation.</summary>
public sealed class OdeTransferFunctionTests
{
    private static RationalFunction Expr(string text) => ExprParser.Parse(text).Value!.ToRationalFunction();

    [Theory]
    [InlineData("x' + 2x = u", "1/(s+2)")]
    [InlineData("x'' + 3x' + 2x = u", "1/(s^2+3s+2)")]
    [InlineData("2x' + x = 3u", "3/(2s+1)")]
    [InlineData("x'' + 4x = u' + u", "(s+1)/(s^2+4)")]
    [InlineData("y''' + y' = 2u''", "2s/(s^2+1)")]
    [InlineData("T*x' + x = k*u", "k/(T*s+1)")]
    public void TheTransferFunction_IsAsByHand(string equation, string expected)
    {
        Assert.True(OdeTransferFunction.TryParse(equation, out RationalFunction? transfer, out string? error), error);

        Assert.True((transfer - Expr(expected)).IsZero, $"{equation}: {transfer}");
    }

    [Fact]
    public void FromAnEquation_TheRightSideIsTheInput()
    {
        Assert.True(OdeParser.TryParse("x'' + 3x' + 2x = e^(-t), x(0) = 1", out OdeTask? task, out _));

        Assert.True((OdeTransferFunction.Of(task.Equation) - Expr("1/((s+1)(s+2))")).IsZero);
    }

    [Theory]
    [InlineData("x' + x = u + 1", "tylko wejście u")]
    [InlineData("x' + x = u, x(0) = 1", "bez warunków początkowych")]
    [InlineData("u' + u = x", "wyjście")]
    [InlineData("x' + x", "jedno równanie")]
    public void AWrongEquation_GetsAPolishMessage(string equation, string fragment)
    {
        Assert.False(OdeTransferFunction.TryParse(equation, out _, out string? error));

        Assert.Contains(fragment, error, StringComparison.Ordinal);
    }
}
