using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class StepResponseTests
{
    private static StepResponse Of(string transfer) => StepResponse.Of(BlockValues.Parse(transfer));

    private static double MaxError(StepResponse response, Func<double, double> exact) =>
        response.Times.Zip(response.Values, (t, y) => Math.Abs(y - exact(t))).Max();

    [Fact]
    public void FirstOrder_MatchesOneMinusExp_Within1e6()
    {
        StepResponse response = Of("1/(s+1)");

        Assert.Null(response.Message);
        Assert.Equal(0, response.Times[0]);
        Assert.True(MaxError(response, t => 1 - Math.Exp(-t)) < 1e-6);
        Assert.True(response.Times[^1] >= 8);
        Assert.Equal(1, response.Values[^1], 3);
    }

    [Fact]
    public void ScaledFirstOrder_MatchesItsFormula()
    {
        StepResponse response = Of("3/(2*s+4)");

        Assert.True(MaxError(response, t => 0.75 * (1 - Math.Exp(-2 * t))) < 1e-6);
    }

    [Fact]
    public void SecondOrderUnderdamped_MatchesTheClosedForm()
    {
        // 4/(s² + 2s + 4): ωn = 2, ζ = 1/2, y = 1 − e^(−t)(cos(√3 t) + sin(√3 t)/√3).
        StepResponse response = Of("4/(s^2 + 2*s + 4)");

        double root = Math.Sqrt(3);
        Assert.True(MaxError(response, t => 1 - (Math.Exp(-t) * (Math.Cos(root * t) + (Math.Sin(root * t) / root)))) < 1e-6);
        Assert.Equal(1, response.Values[^1], 2);
    }

    [Fact]
    public void EqualDegrees_JumpAtZero()
    {
        // (s+2)/(s+1) = 1 + 1/(s+1): y(0) = 1, y(∞) = 2, y = 2 − e^(−t).
        StepResponse response = Of("(s+2)/(s+1)");

        Assert.Equal(1, response.Values[0], 12);
        Assert.True(MaxError(response, t => t == 0 ? 1 : 2 - Math.Exp(-t)) < 1e-6);
    }

    [Fact]
    public void Constant_IsAFlatLine()
    {
        StepResponse response = Of("5");

        Assert.All(response.Values, value => Assert.Equal(5, value, 12));
        Assert.True(response.Times.Length > 10);
    }

    [Fact]
    public void ImproperTransfer_GivesAMessageAndNoSamples()
    {
        StepResponse response = Of("s^2/(s+1)");

        Assert.Contains("niewłaściwa", response.Message, StringComparison.Ordinal);
        Assert.Empty(response.Times);
    }

    [Fact]
    public void Integrator_IsARamp_AndStaysFinite()
    {
        StepResponse response = Of("1/s");

        Assert.True(MaxError(response, t => t) < 1e-6);
    }

    [Fact]
    public void Oscillator_IsOneMinusCos_OverSeveralPeriods()
    {
        StepResponse response = Of("1/(s^2 + 1)");

        Assert.True(response.Times[^1] >= 10 * 1);
        Assert.True(MaxError(response, t => 1 - Math.Cos(t)) < 1e-5);
    }

    [Fact]
    public void Unstable_StopsWhenTheOutputPassesTheThreshold()
    {
        StepResponse response = Of("1/(s-1)");

        Assert.True(response.Diverged);
        Assert.True(Math.Abs(response.Values[^1]) > StepResponse.DivergenceThreshold);
        Assert.True(MaxError(response, t => Math.Exp(t) - 1) < 1e-6 * Math.Exp(response.Times[^1]));
    }

    [Fact]
    public void FastAndSlowPoles_StepFollowsTheFastest_HorizonTheSlowest()
    {
        StepResponse response = Of("1/((s+1)*(s+100))");

        Assert.True(response.Step <= 1e-4 + 1e-12);
        Assert.True(response.Times[^1] >= 8 - 1e-9);
        Assert.Equal(0.01, response.Values[^1], 4);
    }

    [Fact]
    public void ParametersLeft_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => Of("K/(s+1)"));
    }
}

public class ImpulseResponseTests
{
    private static StepResponse Impulse(string transfer) => StepResponse.Impulse(BlockValues.Parse(transfer));

    private static double MaxError(StepResponse response, Func<double, double> exact) =>
        response.Times.Zip(response.Values, (t, y) => Math.Abs(y - exact(t))).Max();

    [Fact]
    public void FirstOrder_IsExpMinusT_Within1e6()
    {
        StepResponse response = Impulse("1/(s+1)");

        Assert.True(response.IsImpulse);
        Assert.Equal(0, response.DiracWeight);
        Assert.Equal(1, response.Values[0], 12);
        Assert.True(MaxError(response, t => Math.Exp(-t)) < 1e-6);
    }

    [Fact]
    public void SecondOrder_MatchesTheClosedForm()
    {
        // 4/(s² + 2s + 4): y = (4/√3) e^(−t) sin(√3 t).
        StepResponse response = Impulse("4/(s^2 + 2*s + 4)");

        double root = Math.Sqrt(3);
        Assert.True(MaxError(response, t => 4 / root * Math.Exp(-t) * Math.Sin(root * t)) < 1e-6);
        Assert.Equal(0, response.Values[0], 12);
    }

    [Fact]
    public void Integrator_IsAConstantOne()
    {
        Assert.True(MaxError(Impulse("1/s"), _ => 1) < 1e-9);
    }

    [Fact]
    public void EqualDegrees_ReportsTheDiracWeight_AndDrawsTheRest()
    {
        // (s+2)/(s+1) = 1 + 1/(s+1): δ(t) + e^(−t).
        StepResponse response = Impulse("(s+2)/(s+1)");

        Assert.Equal(1, response.DiracWeight, 12);
        Assert.True(MaxError(response, t => Math.Exp(-t)) < 1e-6);
    }

    [Fact]
    public void Constant_AndImproper_GiveMessages()
    {
        Assert.Contains("Diraca", Impulse("5").Message, StringComparison.Ordinal);
        Assert.Equal(5, Impulse("5").DiracWeight);
        Assert.Contains("niewłaściwa", Impulse("s^2/(s+1)").Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unstable_StopsAtTheThreshold()
    {
        StepResponse response = Impulse("1/(s-1)");

        Assert.True(response.Diverged);
        Assert.True(MaxError(response, t => Math.Exp(t)) < 1e-6 * Math.Exp(response.Times[^1]));
    }
}
