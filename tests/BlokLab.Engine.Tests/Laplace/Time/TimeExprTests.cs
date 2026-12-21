using BlokLab.Algebra;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>The canonical form of a function of time and how it is written (LTR-003, D28).</summary>
public sealed class TimeExprTests
{
    private static readonly RationalFunction Omega = RationalFunction.Of(new Symbol("ω"));
    private static readonly RationalFunction RootTwo = RationalFunction.Of(Surds.Of(2));

    private static RationalFunction N(long numerator, long denominator = 1) => ParamValue.Of(new BigRational(numerator, denominator));

    private static TimeWave Wave(RationalFunction c, int power = 0, long rate = 0, WaveShape shape = WaveShape.Plain, long frequency = 0, long delay = 0) =>
        new(c, power, N(rate), shape, N(frequency), new BigRational(delay));

    [Fact]
    public void LikeTerms_AreCombined()
    {
        TimeExpr f = TimeExpr.Of(Wave(N(2), rate: -1), Wave(N(3), rate: -1), Wave(N(1)));

        Assert.Equal(2, f.Terms.Length);
        Assert.Equal(N(5), f.Terms[1].Coefficient);
        Assert.Equal("1 + 5*e^(-t)", f.ToString());
    }

    [Fact]
    public void TermsThatCancel_LeaveZero()
    {
        TimeExpr f = TimeExpr.Of(Wave(N(2), rate: -1), Wave(N(-2), rate: -1));

        Assert.True(f.IsZero);
        Assert.Equal(TimeExpr.Zero, f);
        Assert.Equal("0", f.ToString());
        Assert.True((TimeExpr.Of(Wave(N(1), shape: WaveShape.Sine, frequency: 3)) - TimeExpr.Of(Wave(N(1), shape: WaveShape.Sine, frequency: 3))).IsZero);
    }

    [Fact]
    public void ZeroCoefficients_AreDropped() =>
        Assert.True(TimeExpr.Of(Wave(N(0), rate: 2), new TimeImpulse(N(0))).IsZero);

    [Fact]
    public void TheOrder_IsStable_WhateverTheInputOrder()
    {
        TimeExprTerm[] terms =
        [
            Wave(N(1), rate: -2), Wave(N(1)), Wave(N(1), power: 1, rate: 3), Wave(N(1), rate: 3), new TimeImpulse(N(1)),
            Wave(N(1), rate: -1, shape: WaveShape.Sine, frequency: 2), Wave(N(1), rate: -1, shape: WaveShape.Cosine, frequency: 2),
            Wave(N(1), delay: 2), new TimeImpulse(N(1), order: 1), new TimeWave(N(1), 0, -Omega),
        ];
        TimeExpr first = TimeExpr.Of(terms);
        var random = new Random(20261221);
        for (int round = 0; round < 50; round++)
        {
            TimeExprTerm[] shuffled = [.. terms.OrderBy(_ => random.Next())];
            Assert.Equal(first.Terms, TimeExpr.Of(shuffled).Terms);
        }

        Assert.Equal(
            "delta(t)' + delta(t) + t*e^(3*t) + e^(3*t) + 1 + e^(-t)*(cos(2*t) + sin(2*t)) + e^(-2*t) + e^(-ω*t) + 1(t - 2)",
            first.ToString());
    }

    [Fact]
    public void EqualFunctions_HaveEqualFormsAndHashes()
    {
        TimeExpr a = TimeExpr.Of(Wave(N(1), rate: -1), Wave(N(2)));
        TimeExpr b = TimeExpr.Of(Wave(N(2)), Wave(N(1, 2), rate: -1), Wave(N(1, 2), rate: -1));

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, a.Times(N(2)));
    }

    [Fact]
    public void ANegativeFrequency_IsMadePositive()
    {
        Assert.Equal(TimeExpr.Of(Wave(N(-1), shape: WaveShape.Sine, frequency: 2)), TimeExpr.Of(Wave(N(1), shape: WaveShape.Sine, frequency: -2)));
        Assert.Equal(TimeExpr.Of(Wave(N(1), shape: WaveShape.Cosine, frequency: 2)), TimeExpr.Of(Wave(N(1), shape: WaveShape.Cosine, frequency: -2)));
        Assert.Equal(TimeExpr.Of(Wave(N(-1), shape: WaveShape.HyperbolicSine, frequency: 2)), TimeExpr.Of(Wave(N(1), shape: WaveShape.HyperbolicSine, frequency: -2)));
    }

    [Fact]
    public void ComplexPoles_AreWrittenAsInTheDecision()
    {
        // Task 6: y(t) = e^(−2t)(cos 3t + ⅔ sin 3t) (D28).
        TimeExpr y = TimeExpr.Of(Wave(N(2, 3), rate: -2, shape: WaveShape.Sine, frequency: 3), Wave(N(1), rate: -2, shape: WaveShape.Cosine, frequency: 3));

        Assert.Equal("e^(-2*t)*(cos(3*t) + 2/3*sin(3*t))", y.ToString());
        Assert.Equal("-2*e^(-2*t)*(cos(3*t) + 2/3*sin(3*t))", y.Times(N(-2)).ToString());
    }

    [Fact]
    public void IrrationalRealPoles_AreASumOfExponentials()
    {
        // Poles −1 ± √2 (D28): two exponentials with the root in the exponent.
        TimeExpr x = TimeExpr.Of(new TimeWave(N(1, 2), 0, N(-1) + RootTwo), new TimeWave(N(1, 2), 0, N(-1) - RootTwo));

        Assert.Equal(2, x.Terms.Length);
        Assert.Equal("1/2*e^((-1 + sqrt(2))*t) + 1/2*e^(-(1 + sqrt(2))*t)", x.ToString());
    }

    [Fact]
    public void DelaysAndImpulses_AreWrittenWithTheirArgument()
    {
        Assert.Equal("2*(t - 1)*1(t - 1)", TimeExpr.Of(Wave(N(2), power: 1, delay: 1)).ToString());
        Assert.Equal("e^(-2*(t - 3))*1(t - 3)", TimeExpr.Of(Wave(N(1), rate: -2, delay: 3)).ToString());
        Assert.Equal("-delta(t)' + 3*delta(t - 2)", TimeExpr.Of(new TimeImpulse(N(3), delay: new BigRational(2)), new TimeImpulse(N(-1), order: 1)).ToString());
    }

    [Fact]
    public void HyperbolicFunctions_AndRootsInTheFrequency_AreKept()
    {
        TimeExpr f = TimeExpr.Of(new TimeWave(RootTwo, 0, N(0), WaveShape.HyperbolicSine, RootTwo), Wave(N(1), shape: WaveShape.HyperbolicCosine, frequency: 2));

        Assert.Equal(WaveShape.HyperbolicCosine, ((TimeWave)f.Terms[0]).Shape);
        Assert.Equal(WaveShape.HyperbolicSine, ((TimeWave)f.Terms[1]).Shape);
        Assert.Equal(RootTwo, f.Terms[1].Coefficient);
        Assert.Equal("cosh(2*t) + sqrt(2)*sinh(sqrt(2)*t)", f.ToString());
    }

    [Fact]
    public void ASolutionOfTheProgram_IsTakenOver()
    {
        ParamTimeTerm[] solution = [new(N(1), 0, N(-2), TimeShape.Cosine, N(3)), new(N(2, 3), 0, N(-2), TimeShape.Sine, N(3))];

        Assert.Equal("e^(-2*t)*(cos(3*t) + 2/3*sin(3*t))", TimeExpr.From(solution).ToString());
    }

    [Fact]
    public void WrongTerms_AreRefused()
    {
        Assert.Throws<ArgumentException>(() => new TimeWave(N(1), 0, N(0), WaveShape.Sine));
        Assert.Throws<ArgumentException>(() => new TimeWave(N(1), 0, N(0), WaveShape.Plain, N(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimeImpulse(N(1), order: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimeImpulse(N(1), delay: new BigRational(-1)));
    }
}
