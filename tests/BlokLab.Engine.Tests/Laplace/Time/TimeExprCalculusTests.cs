using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>Derivatives and integrals of functions of time, exact and checked in numbers (LTR-004).</summary>
public sealed class TimeExprCalculusTests
{
    private static TimeExpr F(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    public static TheoryData<string> Functions() =>
    [
        "1", "5t", "t^3", "e^(-t)", "3te^(-2t)", "t^2 e^(3t)", "sin(3t)", "cos t", "e^(-2t)cos(3t)", "t e^(-t) sin(2t)",
        "t^2 cos(t/2)", "sinh(2t)", "cosh t", "t cosh(3t)", "e^(-t)sinh(2t)", "e^(2t)cosh(2t)", "t e^(t) sinh(t)",
        "4 - 4e^(-t/2)", "e^(-2t)(cos 3t + 2/3 sin 3t)", "sin(sqrt(2) t)", "e^(-t)cos(sqrt(3)t)", "2·1(t-3)",
        "δ(t-2)", "3δ(t-1) + 1(t)",
    ];

    [Theory]
    [MemberData(nameof(Functions))]
    public void TheDerivativeOfTheIntegral_IsTheFunction(string text)
    {
        TimeExpr f = F(text);

        Assert.Equal(f, f.Integral().Derivative());
    }

    [Theory]
    [InlineData("sin(3t)", "3cos(3t)")]
    [InlineData("cos(3t)", "-3sin(3t)")]
    [InlineData("te^(-t)", "e^(-t) - te^(-t)")]
    [InlineData("t^3", "3t^2")]
    [InlineData("5", "0")]
    [InlineData("cosh(2t)", "2sinh(2t)")]
    [InlineData("sinh(2t)", "2cosh(2t)")]
    [InlineData("e^(-2t)sin(3t)", "-2e^(-2t)sin(3t) + 3e^(-2t)cos(3t)")]
    [InlineData("1(t-2)", "δ(t-2)")]
    [InlineData("δ(t)", "δ(t)'")]
    [InlineData("A cos ωt", "-Aω sin ωt")]
    public void Derivatives_FromTheTable(string text, string derivative)
    {
        if (derivative == "δ(t)'")
        {
            Assert.Equal(TimeExpr.Of(new TimeImpulse(RationalFunction.One, 1)), F(text).Derivative());
            return;
        }

        Assert.Equal(F(derivative), F(text).Derivative());
    }

    [Fact]
    public void ADelayedTerm_IsDifferentiatedInItsOwnTime_AndJumps()
    {
        // d/dt[(t − 1)·1(t − 1)] = 1(t − 1); d/dt[e^(−(t − 2))·1(t − 2)] = −e^(−(t − 2))·1(t − 2) + δ(t − 2).
        var ramp = TimeExpr.Of(new TimeWave(RationalFunction.One, 1, RationalFunction.Zero, delay: new BigRational(1)));
        var decay = TimeExpr.Of(new TimeWave(RationalFunction.One, 0, -RationalFunction.One, delay: new BigRational(2)));

        Assert.Equal(F("1(t-1)"), ramp.Derivative());
        Assert.Equal(
            TimeExpr.Of(new TimeWave(-RationalFunction.One, 0, -RationalFunction.One, delay: new BigRational(2)), new TimeImpulse(RationalFunction.One, 0, new BigRational(2))),
            decay.Derivative());
    }

    [Theory]
    [InlineData("1", "t")]
    [InlineData("sin t", "1 - cos t")]
    [InlineData("e^(-t)", "1 - e^(-t)")]
    [InlineData("te^(-t)", "1 - e^(-t) - te^(-t)")]
    [InlineData("cos(2t)", "1/2 sin(2t)")]
    [InlineData("δ(t-2)", "1(t-2)")]
    [InlineData("cosh t", "sinh t")]
    [InlineData("sinh t", "cosh t - 1")]
    public void Integrals_FromZero(string text, string integral) =>
        Assert.Equal(F(integral), F(text).Integral());

    [Fact]
    public void HigherDerivatives_Repeat()
    {
        Assert.Equal(F("-9sin(3t)"), F("sin(3t)").Derivative(2));
        Assert.Equal(F("sin(3t)"), F("sin(3t)").Derivative(0));
    }

    [Theory]
    [MemberData(nameof(Functions))]
    public void InNumbers_AtTwentyPoints(string text)
    {
        TimeExpr f = F(text);
        TimeExpr derivative = f.Derivative();
        TimeExpr integral = f.Integral();
        BigRational[] delays = [.. f.Terms.Select(term => term.Delay).Distinct()];
        for (int i = 1; i <= 20; i++)
        {
            double t = i * 0.23;
            if (delays.Any(d => Math.Abs(t - d.ToDouble()) < 0.05) || f.Terms.Any(term => term is TimeImpulse))
            {
                continue;
            }

            const double Step = 1e-5;
            double slope = (Value(f, t + Step) - Value(f, t - Step)) / (2 * Step);
            Assert.True(Math.Abs(slope - Value(derivative, t)) < 1e-4 * (1 + Math.Abs(slope)), $"{text}: f′({t}) = {Value(derivative, t)}, numerically {slope}");

            double area = Simpson(s => Value(f, s), t, delays);
            Assert.True(Math.Abs(area - Value(integral, t)) < 1e-7 * (1 + Math.Abs(area)), $"{text}: ∫₀^{t} = {Value(integral, t)}, numerically {area}");
        }
    }

    // Simpson's rule on [0, t], piece by piece between the delays (a step is not smooth across its delay).
    private static double Simpson(Func<double, double> f, double t, BigRational[] delays)
    {
        const double Inside = 1e-12;
        double[] cuts = [0, .. delays.Select(d => d.ToDouble()).Where(d => d > 0 && d < t).Order(), t];
        double total = 0;
        for (int piece = 0; piece + 1 < cuts.Length; piece++)
        {
            double a = cuts[piece] + Inside;
            double b = cuts[piece + 1] - Inside;
            const int Steps = 2000;
            double h = (b - a) / Steps;
            double sum = f(a) + f(b);
            for (int k = 1; k < Steps; k++)
            {
                sum += f(a + (k * h)) * (k % 2 == 1 ? 4 : 2);
            }

            total += sum * h / 3;
        }

        return total;
    }

    private static double Value(TimeExpr f, double t) => f.Terms.Sum(term => term switch
    {
        TimeWave wave when t >= wave.Delay.ToDouble() => Wave(wave, t - wave.Delay.ToDouble()),
        _ => 0,
    });

    private static double Wave(TimeWave wave, double u)
    {
        double value = Number(wave.Coefficient) * Math.Pow(u, wave.Power) * Math.Exp(Number(wave.Rate) * u);
        double angle = Number(wave.Frequency) * u;
        return wave.Shape switch
        {
            WaveShape.Sine => value * Math.Sin(angle),
            WaveShape.Cosine => value * Math.Cos(angle),
            WaveShape.HyperbolicSine => value * Math.Sinh(angle),
            WaveShape.HyperbolicCosine => value * Math.Cosh(angle),
            _ => value,
        };
    }

    // A number with square roots (D26) as a double.
    private static double Number(RationalFunction value)
    {
        double Of(Polynomial p) => p.Terms.Sum(term => term.Coefficient.ToDouble() * term.Monomial.Factors.Aggregate(1.0, (product, f) =>
            product * Math.Pow(Math.Sqrt((double)(Surds.RadicandOf(f.Symbol) ?? throw new ArgumentException($"{f.Symbol} is a parameter"))), f.Exponent)));
        return Of(value.Numerator) / Of(value.Denominator);
    }
}
