using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

/// <summary>Numbers with a root and coefficients 1 and −1 in the school form (LAL-009).</summary>
public class ExactDisplayTests
{
    private static BigRational Q(long n, long d = 1) => new(n, d);

    private static QuadraticSurd S(BigRational a, BigRational b, int d) => QuadraticSurd.Create(a, b, d);

    private static QuadraticSurd R(long n, long d = 1) => new(Q(n, d));

    private static string U(MathNode node) => UnicodeFormatter.Format(node);

    private static MathNode T => new MathNode.Symbol("t");

    public static TheoryData<string, QuadraticSurd, string> Surds() => new()
    {
        { "1/√2 rationalised", QuadraticSurd.One / S(Q(0), Q(1), 2), "√2/2" },
        { "(1 + √2)/(2 − √2)", S(Q(1), Q(1), 2) / S(Q(2), Q(-1), 2), "(4 + 3√2)/2" },
        { "minus before the bar", -(QuadraticSurd.One / S(Q(0), Q(1), 2)), "−√2/2" },
        { "integer", R(3), "3" },
        { "negative integer", R(-3), "−3" },
        { "zero", QuadraticSurd.Zero, "0" },
        { "fraction", R(3, 4), "3/4" },
        { "1 + √2", S(Q(1), Q(1), 2), "1 + √2" },
        { "1 − √2", S(Q(1), Q(-1), 2), "1 − √2" },
        { "−1 + √2", S(Q(-1), Q(1), 2), "−1 + √2" },
        { "2√3", S(Q(0), Q(2), 3), "2√3" },
        { "√2", S(Q(0), Q(1), 2), "√2" },
        { "−√2", S(Q(0), Q(-1), 2), "−√2" },
        { "(1 + √3)/2", S(Q(1, 2), Q(1, 2), 3), "(1 + √3)/2" },
        { "(1 − √3)/2", S(Q(1, 2), Q(-1, 2), 3), "(1 − √3)/2" },
        { "−(1 + √3)/2", S(Q(-1, 2), Q(-1, 2), 3), "−(1 + √3)/2" },
        { "3√2/4", S(Q(0), Q(3, 4), 2), "3√2/4" },
        { "−3√2/4", S(Q(0), Q(-3, 4), 2), "−3√2/4" },
        { "mixed denominators", S(Q(1, 2), Q(1, 3), 5), "(3 + 2√5)/6" },
    };

    [Theory]
    [MemberData(nameof(Surds))]
    public void Surd_IsShownInTheSchoolForm(string name, QuadraticSurd value, string expected)
    {
        Assert.True(U(ExactDisplay.FromSurd(value)) == expected, $"{name}: {U(ExactDisplay.FromSurd(value))}");
    }

    [Theory]
    [InlineData(-1, 1, "e^(−t)")]
    [InlineData(1, 1, "e^(t)")]
    [InlineData(-1, 3, "e^(−t/3)")]
    [InlineData(-2, 1, "e^(−2t)")]
    [InlineData(3, 1, "e^(3t)")]
    [InlineData(2, 3, "e^(2t/3)")]
    public void Exponential_LeavesOutTheCoefficientOne(long numerator, long denominator, string expected)
    {
        Assert.Equal(expected, U(ExactDisplay.Exponential(Q(numerator, denominator), T)));
    }

    [Theory]
    [InlineData(1, 1, "t")]
    [InlineData(-1, 1, "−t")]
    [InlineData(2, 1, "2t")]
    [InlineData(-5, 2, "−5t/2")]
    [InlineData(0, 1, "0")]
    public void CoefficientTimes_LeavesOutOnesAndZero(long numerator, long denominator, string expected)
    {
        Assert.Equal(expected, U(ExactDisplay.CoefficientTimes(Q(numerator, denominator), T)));
    }

    [Fact]
    public void FunctionOf_ShowsTheMultipleOfTheVariable()
    {
        Assert.Equal("sin(3t)", U(ExactDisplay.FunctionOf("sin", Q(3), T)));
        Assert.Equal("cos(t)", U(ExactDisplay.FunctionOf("cos", Q(1), T)));
        Assert.Equal("sin(2t/3)", U(ExactDisplay.FunctionOf("sin", Q(2, 3), T)));
    }

    [Theory]
    [InlineData(-2, 3, "−2 + 3j")]
    [InlineData(-2, -3, "−2 − 3j")]
    [InlineData(0, 1, "j")]
    [InlineData(0, -1, "−j")]
    [InlineData(5, 0, "5")]
    [InlineData(1, 1, "1 + j")]
    public void Complex_IsShownLikeOnTheBoard(long re, long im, string expected)
    {
        Assert.Equal(expected, U(ExactDisplay.FromComplex(new ExactComplex(R(re), R(im)))));
    }

    [Fact]
    public void Complex_WithRoots()
    {
        Assert.Equal("−1 + j√2", U(ExactDisplay.FromComplex(new ExactComplex(R(-1), S(Q(0), Q(1), 2)))));
        Assert.Equal("−1 − j√2", U(ExactDisplay.FromComplex(new ExactComplex(R(-1), S(Q(0), Q(-1), 2)))));
        Assert.Equal("1 + √2 + j", U(ExactDisplay.FromComplex(new ExactComplex(S(Q(1), Q(1), 2), R(1)))));
        Assert.Equal("j(1 + √2)", U(ExactDisplay.FromComplex(new ExactComplex(R(0), S(Q(1), Q(1), 2)))));
    }

    [Fact]
    public void Display_ReadsBackInAllFormats()
    {
        MathNode node = ExactDisplay.FromSurd(S(Q(1, 2), Q(-1, 2), 3));

        Assert.Equal(@"\frac{1 - \sqrt{3}}{2}", LatexFormatter.Format(node));
        Assert.Equal("(1 - sqrt(3))/2", TextFormatter.Format(node));
    }
}
