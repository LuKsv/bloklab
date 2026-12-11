using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace;

namespace BlokLab.Engine.Tests.Laplace;

public class InverseLaplaceTests
{
    private static RationalFunction F(string text) => BlockValues.Parse(text);

    // The table, entry by entry (looked up in the standard table of transforms).
    [Theory]
    [InlineData("1/s", "1", 0, 0, TimeShape.Plain, 0)]
    [InlineData("5/s", "5", 0, 0, TimeShape.Plain, 0)]
    [InlineData("1/(s+2)", "1", 0, -2, TimeShape.Plain, 0)]
    [InlineData("3/(s-1)", "3", 0, 1, TimeShape.Plain, 0)]
    [InlineData("1/s^2", "1", 1, 0, TimeShape.Plain, 0)]
    [InlineData("2/s^3", "1", 2, 0, TimeShape.Plain, 0)]
    [InlineData("1/(s+1)^2", "1", 1, -1, TimeShape.Plain, 0)]
    [InlineData("1/(s+1)^3", "1/2", 2, -1, TimeShape.Plain, 0)]
    public void PlainEntries_MatchTheTable(string function, string coefficient, int power, int rate, TimeShape shape, int frequency)
    {
        TimeTerm term = Assert.Single(InverseLaplace.Of(F(function)).Terms);

        Assert.Equal(BigRational.Parse(coefficient), term.Coefficient);
        Assert.Equal(power, term.Power);
        Assert.Equal(new BigRational(rate), term.Rate);
        Assert.Equal(shape, term.Shape);
        Assert.Equal(new BigRational(frequency), term.Frequency);
    }

    [Fact]
    public void Sine_IsOmegaOverSquare()
    {
        // 2/(s²+4) ↔ sin 2t
        TimeTerm term = Assert.Single(InverseLaplace.Of(F("2/(s^2+4)")).Terms);

        Assert.Equal(new TimeTerm(1, 0, 0, TimeShape.Sine, 2), term);
    }

    [Fact]
    public void Cosine_IsSOverSquare()
    {
        TimeTerm term = Assert.Single(InverseLaplace.Of(F("s/(s^2+9)")).Terms);

        Assert.Equal(new TimeTerm(1, 0, 0, TimeShape.Cosine, 3), term);
    }

    [Fact]
    public void DampedSine_HasADecayingExponential()
    {
        // 3/((s+1)²+9) ↔ e^(−t) sin 3t
        TimeTerm term = Assert.Single(InverseLaplace.Of(F("3/(s^2+2*s+10)")).Terms);

        Assert.Equal(new TimeTerm(1, 0, -1, TimeShape.Sine, 3), term);
    }

    [Fact]
    public void DampedCosine_AndSine_ShareOneBase()
    {
        // (s+3)/((s+1)²+4) = (s+1)/(…) + 2/(…) ↔ e^(−t) (cos 2t + sin 2t)
        TimeFunction function = InverseLaplace.Of(F("(s+3)/(s^2+2*s+5)"));

        Assert.Equal([new TimeTerm(1, 0, -1, TimeShape.Cosine, 2), new TimeTerm(1, 0, -1, TimeShape.Sine, 2)], function.Terms);
    }

    // Transforming the result back must give the starting function.
    [Theory]
    [InlineData("1/(s*(s+1))")]
    [InlineData("1/(s^2*(s+1))")]
    [InlineData("2/(s*(s+1)*(s+2))")]
    [InlineData("1/(s*(s^2+2*s+5))")]
    [InlineData("1/((s+1)*(s^2+2*s+5))")]
    [InlineData("1/(s^2*(s+1)^2)")]
    [InlineData("5/(s*(2*s+1))")]
    [InlineData("(s+3)/(s*(s^2+4))")]
    public void ForwardTransform_OfTheResult_IsTheOriginal(string function) =>
        Assert.Equal(F(function), InverseLaplace.Of(F(function)).ToLaplace());

    [Fact]
    public void StepResponseOfFirstOrder_IsOneMinusExponential()
    {
        TimeFunction function = InverseLaplace.Of(F("1/(s*(s+1))"));

        Assert.Equal(new BigRational(1), function.Terms[0].Coefficient);
        Assert.Equal(new BigRational(-1), function.Terms[1].Coefficient);
        Assert.False(function.Decays);
        Assert.Equal("1 − e^(−t)", UnicodeFormatter.Format(function.ToMathNode()).Replace("ℯ", "e"));
    }

    [Fact]
    public void ImproperFunction_IsRejectedInPolish()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => InverseLaplace.Of(F("(s^2+1)/(s*(s+1))")));

        Assert.Contains("Diraca", exception.Message);
    }

    [Fact]
    public void IrrationalPoles_AreRejectedInPolish()
    {
        // s²+2s+3: ω² = 2 is not a square of a rational number.
        ArgumentException exception = Assert.Throws<ArgumentException>(() => InverseLaplace.Of(F("1/(s^2+2*s+3)")));

        Assert.Contains("niewymierne", exception.Message);
    }

    [Fact]
    public void Constructor_RejectsAPowerOfTWithASine() =>
        Assert.Throws<ArgumentException>(() => new TimeTerm(1, 1, 0, TimeShape.Sine, 2));
}
