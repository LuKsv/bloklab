using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The text of a differential equation read into the model (LWE-005, D31): tasks 3–6 of the set (docs/STYL.md §2) and other
/// notations of the same equations (primes and Leibniz, a factor before parentheses, forcing on both sides, z(t) as z).
/// </summary>
public sealed class OdeModelFromTextTests
{
    private static OdeTask Parse(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), $"{text}: {error?.Message}");
        return task;
    }

    private static RationalFunction[] Numbers(params int[] values) => [.. values.Select(value => RationalFunction.Constant(value))];

    [Fact]
    public void Task3_TheFactorBeforeTheParentheses_IsMultipliedIn()
    {
        OdeTask task = Parse("1/2(dz/dt + z) = e^(-t), z(0+) = 2");

        Assert.Equal("z", task.Equation.Unknown);
        Assert.Equal(1, task.Equation.Order);
        Assert.Equal([RationalFunction.Constant(new BigRational(1, 2)), RationalFunction.Constant(new BigRational(1, 2))], task.Equation.Coefficients);
        Assert.Equal(Parse("z' + z = 2e^(-t)").Equation.Forcing.Length, task.Equation.Forcing.Length);
        Assert.Equal(RationalFunction.Constant(2), task.Conditions[0]);
        Assert.NotNull(task.Typed);
    }

    [Fact]
    public void Task4_TheForcingOfTheLeftSide_GoesToTheRight()
    {
        OdeTask task = Parse("3x' + e^(-t) + x = 4, x(0+) = 1");

        Assert.Equal("x", task.Equation.Unknown);
        Assert.Equal(Numbers(1, 3), task.Equation.Coefficients);
        Assert.Equal(Parse("3x' + x = 4 - e^(-t)").Equation.Forcing, task.Equation.Forcing);
    }

    [Fact]
    public void Task5_TheSecondOrder_WithoutForcing()
    {
        OdeTask task = Parse("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4");

        Assert.Equal(("v", 2), (task.Equation.Unknown, task.Equation.Order));
        Assert.Equal(Numbers(4, 4, 1), task.Equation.Coefficients);
        Assert.Empty(task.Equation.Forcing);
        Assert.Equal(Numbers(2, 4), task.ConditionsOrZero());
    }

    [Fact]
    public void Task6_TheSecondOrder_WithComplexRoots()
    {
        OdeTask task = Parse("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");

        Assert.Equal(("y", 2), (task.Equation.Unknown, task.Equation.Order));
        Assert.Equal(Numbers(13, 4, 1), task.Equation.Coefficients);
        Assert.Empty(task.Equation.Forcing);
    }

    // A notation and the plain notation of the same equation.
    public static TheoryData<string, string> Notations => new()
    {
        { "1/2(dz/dt + z) = e^(-t)", "1/2z' + 1/2z = e^(-t)" },
        { "3x' + e^(-t) + x = 4", "3x' + x = 4 - e^(-t)" },
        { "z'(t) + z(t) = 1", "z' + z = 1" },
        { "dx/dt + 2x = 0", "x' + 2x = 0" },
        { "d2x/dt2 + x = 0", "x'' + x = 0" },
        { "d^2x/dt^2 + x = 0", "x'' + x = 0" },
        { "x'' + 4x' + 4x = exp(-t)", "x'' + 4x' + 4x = e^(-t)" },
        { "2x' = 4 - x", "2x' + x = 4" },
        { "x' = -x", "x' + x = 0" },
        { "0 = x' + x - 1", "x' + x = 1" },
        { "y''+4y'+13y=0", "y'' + 4y' + 13y = 0" },
        { "x'' + 2*x' + x = t", "x'' + 2x' + x = t" },
        { "3(x' + x) = 6", "3x' + 3x = 6" },
        { "x' + x = 2sin(3t)", "x' + x = 2*sin(3*t)" },
        { "x' + x = e^-2t", "x' + x = e^(-2t)" },
        { "x′ + x = 1", "x' + x = 1" },
        { "d2v/dt2 + 4dv/dt + 4v = 0", "v'' + 4v' + 4v = 0" },
        { "x' + x + 1 = 0", "x' + x = -1" },
        { "x' + x = 1(t)", "x' + x = 1" },
        { "x' + x = 3t e^(-t)", "x' + x = 3te^(-t)" },
    };

    [Theory]
    [MemberData(nameof(Notations))]
    public void EveryNotation_GivesTheSameModel(string text, string plain)
    {
        LinearOde equation = Parse(text).Equation;
        LinearOde expected = Parse(plain).Equation;

        // The same equation may come with both sides multiplied by a number (0 = x' + x − 1 is −x' − x = −1).
        RationalFunction scale = expected.Coefficients[^1] / equation.Coefficients[^1];
        Assert.Equal(expected.Unknown, equation.Unknown);
        Assert.Equal(expected.Coefficients, equation.Coefficients.Select(c => c * scale));
        Assert.Equal(expected.Forcing, equation.Forcing.Select(term => term.WithCoefficient(term.Coefficient * scale)));
    }

    [Fact]
    public void TheTypedForm_IsKept()
    {
        OdeTask task = Parse("3x' + e^(-t) + x = 4");

        string typed = Algebra.Display.TextFormatter.Format(task.Typed!);
        Assert.Contains("e^(-t)", typed.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("−", "-", StringComparison.Ordinal), StringComparison.Ordinal);
    }
}
