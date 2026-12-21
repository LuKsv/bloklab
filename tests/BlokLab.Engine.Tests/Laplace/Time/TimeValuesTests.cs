using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>f(0⁺), the limit for t → ∞ and the numbers for plots (LTR-005).</summary>
public sealed class TimeValuesTests
{
    // Task 1: ℒ⁻¹[2/(s²(3s + 1))] = 2t − 6 + 6e^(−t/3).
    private const string Task1 = "2t - 6 + 6e^(-t/3)";

    private static TimeExpr F(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    private static RationalFunction N(long numerator, long denominator = 1) => ParamValue.Of(new BigRational(numerator, denominator));

    [Theory]
    [InlineData(Task1, 0)]
    [InlineData("cos t + 3", 4)]
    [InlineData("sin t", 0)]
    [InlineData("cosh(2t) + sinh(2t)", 1)]
    [InlineData("e^(-2t)(cos 3t + 2/3 sin 3t)", 1)]
    [InlineData("δ(t) + 1(t-2)", 0)]
    [InlineData("4 - 4e^(-t/2)", 0)]
    public void TheValueAtZeroPlus_IsExact(string text, long value) =>
        Assert.Equal(N(value), TimeValues.AtZero(F(text)));

    [Fact]
    public void TheValueAtZeroPlus_KeepsParameters() =>
        Assert.Equal(RationalFunction.Of(new Symbol("A")), TimeValues.AtZero(F("A cos ωt")));

    [Theory]
    [InlineData("4 - 4e^(-t/2)", 4)]
    [InlineData("e^(-t)sin(3t)", 0)]
    [InlineData("cosh t - sinh t", 0)]
    [InlineData("e^((1 - sqrt(2))t) + 5", 5)]
    [InlineData("2·1(t-3) - 1(t-1)", 1)]
    [InlineData("δ(t)", 0)]
    [InlineData("3te^(-2t)", 0)]
    public void ADecayingFunction_HasAFiniteLimit(string text, long value)
    {
        TimeLimit limit = TimeValues.Limit(F(text));

        Assert.Equal(TimeLimitKind.Finite, limit.Kind);
        Assert.Equal(N(value), limit.Value);
    }

    [Fact]
    public void ADelayedRamp_CancelsTheRamp()
    {
        // t − (t − 1)·1(t − 1) = 1 for t ≥ 1.
        var f = TimeExpr.Of(new TimeWave(N(1), 1, RationalFunction.Zero), new TimeWave(N(-1), 1, RationalFunction.Zero, delay: BigRational.One));

        Assert.Equal(new TimeLimit(TimeLimitKind.Finite, N(1)), TimeValues.Limit(f));
    }

    [Theory]
    [InlineData(Task1, TimeLimitKind.Unbounded)]
    [InlineData("e^t", TimeLimitKind.Unbounded)]
    [InlineData("t sin t", TimeLimitKind.Unbounded)]
    [InlineData("cosh t", TimeLimitKind.Unbounded)]
    [InlineData("e^((sqrt(2) - 1)t)", TimeLimitKind.Unbounded)]
    [InlineData("sin(2t)", TimeLimitKind.Oscillates)]
    [InlineData("1 + cos t", TimeLimitKind.Oscillates)]
    [InlineData("e^(-t) + sin(sqrt(2)t)", TimeLimitKind.Oscillates)]
    [InlineData("e^(-at)", TimeLimitKind.DependsOnParameters)]
    public void WithoutAFiniteLimit_TheKindIsSaid(string text, TimeLimitKind kind)
    {
        TimeLimit limit = TimeValues.Limit(F(text));

        Assert.Equal(kind, limit.Kind);
        Assert.Null(limit.Value);
    }

    [Fact]
    public void TheSignOfARoot_IsExact()
    {
        RationalFunction root2 = RationalFunction.Of(Surds.Of(2));
        RationalFunction root3 = RationalFunction.Of(Surds.Of(3));

        Assert.Equal(1, TimeValues.SignOf(root2 - N(1)));
        Assert.Equal(-1, TimeValues.SignOf(N(1) - root2));
        Assert.Equal(-1, TimeValues.SignOf(root3 - N(2)));
        Assert.Equal(1, TimeValues.SignOf((N(7, 4) - root3) * N(1, 3)));
        Assert.Null(TimeValues.SignOf(RationalFunction.Of(new Symbol("a"))));
    }

    [Fact]
    public void InNumbers_TheValueAndTheSamples()
    {
        TimeExpr task1 = F(Task1);

        Assert.Equal(6 / Math.E, TimeSamples.ValueAt(task1, 3), 12);
        Assert.Equal(0, TimeSamples.ValueAt(task1, 0), 12);
        Assert.Equal(2, TimeSamples.ValueAt(F("2·1(t-3)"), 3));
        Assert.Equal(0, TimeSamples.ValueAt(F("2·1(t-3)"), 2.9));
        Assert.Equal(Math.Sqrt(2) * Math.Sin(Math.Sqrt(2)), TimeSamples.ValueAt(F("sqrt(2) sin(sqrt(2) t)"), 1), 12);

        IReadOnlyList<(double Time, double Value)> samples = TimeSamples.Sample(F("4 - 4e^(-t/2)"), 10, 101);
        Assert.Equal(101, samples.Count);
        Assert.Equal((0.0, 0.0), samples[0]);
        Assert.Equal(10, samples[^1].Time);
        Assert.Equal(4 - (4 * Math.Exp(-5)), samples[^1].Value, 12);
    }

    [Fact]
    public void InNumbers_ParametersTakeTheirValues()
    {
        var values = new Dictionary<string, double>(StringComparer.Ordinal) { ["A"] = 2, ["ω"] = 3 };

        Assert.Equal(2 * Math.Cos(3), TimeSamples.ValueAt(F("A cos ωt"), 1, values), 12);
        Assert.Throws<ArgumentException>(() => TimeSamples.ValueAt(F("A cos ωt"), 1));
    }
}
