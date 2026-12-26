using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The model of a differential equation (LRR-001, mapped onto the existing <see cref="LinearOde"/> and <see cref="OdeTask"/>): the unknown,
/// the order, the exact coefficients, the forcing, the initial conditions with their instant and the typed form.
/// </summary>
public sealed class LinearOdeModelTests
{
    private static OdeTask Parse(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        return task;
    }

    private static OdeTerm Unknown(int order, int coefficient) => new(RationalFunction.Constant(coefficient), order, null);

    [Theory]
    [InlineData("z' + z = 2e^(-t), z(0) = 1", "z", 1)]
    [InlineData("v'' + 4v' + 4v = 0, v(0) = 2, v'(0) = 4", "v", 2)]
    [InlineData("x''' + x = 1", "x", 3)]
    [InlineData("y'' + y = sin(t)", "y", 2)]
    public void TheUnknownAndTheOrder_AreRead(string text, string unknown, int order)
    {
        OdeTask task = Parse(text);

        Assert.Equal(unknown, task.Equation.Unknown);
        Assert.Equal(order, task.Equation.Order);
        Assert.False(task.Equation.Coefficients[^1].IsZero);
        Assert.NotNull(task.Typed);
    }

    [Fact]
    public void TheCoefficients_AreExact_AndBothSidesAreCombined()
    {
        LinearOde equation = Parse("1/2*z' + z = e^(-t)").Equation;

        Assert.Equal([RationalFunction.One, RationalFunction.Constant(new BigRational(1, 2))], equation.Coefficients);
        Assert.Single(equation.Forcing);
    }

    [Fact]
    public void TheForcing_IsCombinedFromBothSides()
    {
        LinearOde equation = Parse("y' + y - 2 = 3e^(-t) + sin(t)").Equation;

        Assert.Equal(1, equation.Order);
        Assert.Equal(3, equation.Forcing.Length);
    }

    [Theory]
    [InlineData("x(0) = 1", ConditionInstant.AfterStart)]
    [InlineData("x(0+) = 1", ConditionInstant.AfterStart)]
    [InlineData("x(0⁺) = 1", ConditionInstant.AfterStart)]
    [InlineData("x(0-) = 1", ConditionInstant.BeforeStart)]
    [InlineData("x(0⁻) = 1", ConditionInstant.BeforeStart)]
    public void TheConditions_KeepTheirInstant(string condition, ConditionInstant instant)
    {
        OdeTask task = Parse("x' + x = 0, " + condition);

        Assert.Equal(instant, task.Instant);
        Assert.Equal(RationalFunction.One, task.Conditions[0]);
    }

    [Fact]
    public void ConditionsAtBothInstants_AreAPolishError()
    {
        Assert.False(OdeParser.TryParse("x'' + x = 0, x(0+) = 1, x'(0-) = 0", out _, out var error));
        Assert.Contains("tej samej chwili", error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEquationWithoutADerivative_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new LinearOde("x", [Unknown(0, 2)], []));
        Assert.Throws<ArgumentException>(() => new LinearOde("x", [Unknown(1, 1), Unknown(0, 1)], [Unknown(1, 1)]));
    }

    [Fact]
    public void TheHighestDerivative_HasANonzeroCoefficient_AfterTheSidesAreCombined()
    {
        LinearOde equation = new("x", [Unknown(2, 1), Unknown(1, 3), Unknown(0, 1)], [Unknown(2, 1)]);

        Assert.Equal(1, equation.Order);
        Assert.Equal(RationalFunction.Constant(3), equation.Coefficients[^1]);
    }
}
