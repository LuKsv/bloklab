using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>Functions given by intervals or with delayed steps, brought to a sum of delayed terms (LTR-008).</summary>
public sealed class DelayedFunctionTests
{
    private static TimeExpr F(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    private static readonly Dictionary<string, Func<double, double>> Expected = new(StringComparer.Ordinal)
    {
        ["2 dla 0 ≤ t < 3, 0 dla t ≥ 3"] = t => t < 3 ? 2 : 0,
        ["2·1(t) - 2·1(t-3)"] = t => t < 3 ? 2 : 0,
        ["t dla 0 ≤ t < 1, 1 dla 1 ≤ t < 2, 3 - t dla 2 ≤ t < 3, 0 dla t ≥ 3"] = t => t < 1 ? t : t < 2 ? 1 : t < 3 ? 3 - t : 0,
        ["t dla 0 <= t < 2; 0 dla t >= 2"] = t => t < 2 ? t : 0,
        ["t dla 0 ≤ t < 1, 2 - t dla 1 ≤ t < 2, 0 dla t ≥ 2"] = t => t < 1 ? t : t < 2 ? 2 - t : 0,
        ["t·1(t-2)"] = t => t < 2 ? 0 : t,
        ["(t-1)^2·1(t-1)"] = t => t < 1 ? 0 : (t - 1) * (t - 1),
        ["t^2·1(t-1)"] = t => t < 1 ? 0 : t * t,
        ["e^(-2(t-1))·1(t-1)"] = t => t < 1 ? 0 : Math.Exp(-2 * (t - 1)),
        ["sin(3(t-2))·1(t-2)"] = t => t < 2 ? 0 : Math.Sin(3 * (t - 2)),
        ["f(t) = 0 dla t < 3, e^(-(t-3)) dla t ≥ 3"] = t => t < 3 ? 0 : Math.Exp(-(t - 3)),
        ["1(t-1)·1(t-3)"] = t => t < 3 ? 0 : 1,
    };

    public static TheoryData<string> Functions() => [.. Expected.Keys];

    [Theory]
    [MemberData(nameof(Functions))]
    public void TheFunction_IsASumOfDelayedTerms_WithTheSameValues(string text)
    {
        TimeExpr f = F(text);

        for (int i = 0; i <= 40; i++)
        {
            double t = (i * 0.137) + 0.01;
            Assert.Equal(Expected[text](t), TimeSamples.ValueAt(f, t), 9);
        }

        Assert.All(f.Terms, term => Assert.True(PropertyTransform.TryTransform(term, out _), $"{term} has no transform"));
    }

    [Fact]
    public void ARectangularPulse_IsTwoSteps() =>
        Assert.Equal(F("2 - 2·1(t-3)"), F("2 dla 0 ≤ t < 3, 0 dla t ≥ 3"));

    [Fact]
    public void ARamp_IsRewrittenForTheShiftTheorem()
    {
        // t·1(t − 2) = (t − 2)·1(t − 2) + 2·1(t − 2).
        var expected = TimeExpr.Of(
            new TimeWave(RationalFunction.One, 1, RationalFunction.Zero, delay: new BigRational(2)),
            new TimeWave(RationalFunction.Constant(new BigRational(2)), 0, RationalFunction.Zero, delay: new BigRational(2)));

        Assert.Equal(expected, F("t·1(t-2)"));

        SolutionStep step = ShiftRewriting.Step(1, F("t"), new BigRational(2));
        Assert.Equal("Postać do twierdzenia o przesunięciu", step.Title);
        Assert.EndsWith("= (t - 2)*1(t - 2) + 2*1(t - 2)", TextFormatter.Format(Assert.Single(step.Formulas)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("e^(-2(t-1))", "pomnóż przez 1(t − 1)")]
    [InlineData("e^(-t)·1(t-2)", "nie da się zapisać dokładnie")]
    [InlineData("e^(-t) dla 0 ≤ t < 3, 0 dla t ≥ 3", "przesuwa dokładnie tylko wielomiany")]
    [InlineData("1 dla 0 ≤ t < 3, 0 dla t ≥ 2", "muszą iść po kolei")]
    [InlineData("1 dla t jest małe", "Warunek przedziału")]
    [InlineData("sin(3t + 1)", "ω(t − τ)")]
    public void WhatCannotBeWrittenExactly_GetsAPolishMessage(string text, string fragment)
    {
        Assert.False(TimeExprParser.TryParse(text, out _, out ParseError? error));

        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
    }
}
