using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>The convolution by the integral and by the transform (LTR-019).</summary>
public sealed class ConvolutionTests
{
    private static TimeExpr F(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    public static TheoryData<string, string, string> Pairs() => new()
    {
        { "1", "1", "t" },
        { "e^(-t)", "e^(-2t)", "e^(-t) - e^(-2t)" },
        { "sin(t)", "1", "1 - cos(t)" },
        { "t", "e^(-t)", "t - 1 + e^(-t)" },
        { "t", "sin(t)", "t - sin(t)" },
        { "e^(-t)", "sin(2t)", "2/5·e^(-t) - 2/5·cos(2t) + 1/5·sin(2t)" },
        { "t", "t", "1/6·t^3" },
        { "e^(-t)", "e^(-t)", "t·e^(-t)" },
    };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void BothWays_GiveTheSameFunction(string f, string g, string expected)
    {
        TimeExpr? integral = Convolution.TryOf(F(f), F(g));
        Assert.NotNull(integral);
        Assert.True(Convolution.TryByTransform(F(f), F(g), out TimeExpr? transform));
        Assert.Equal(F(expected), integral);
        Assert.Equal(integral, transform);
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void TheIntegral_AgreesWithNumericIntegration(string f, string g, string _)
    {
        TimeExpr first = F(f);
        TimeExpr second = F(g);
        TimeExpr result = Convolution.TryOf(first, second)!;
        foreach (double t in new[] { 0.5, 1.3, 2.7 })
        {
            const int N = 2000;
            double h = t / N;
            double sum = 0;
            for (int i = 0; i <= N; i++)
            {
                double tau = i * h;
                double weight = i == 0 || i == N ? 1 : i % 2 == 1 ? 4 : 2;
                sum += weight * TimeSamples.ValueAt(first, tau) * TimeSamples.ValueAt(second, t - tau);
            }

            Assert.Equal(sum * h / 3, TimeSamples.ValueAt(result, t), 6);
        }
    }

    [Fact]
    public void TwoPairsOfComplexPoles_AreDoneByTheIntegral()
    {
        Assert.Equal(F("1/2·t·sin(t)"), Convolution.TryOf(F("sin(t)"), F("cos(t)")));
        Assert.Equal(F("2/3·sin(t) - 1/3·sin(2t)"), Convolution.TryOf(F("sin(t)"), F("sin(2t)")));
    }

    [Fact]
    public void TheImpulse_ShiftsTheOtherFunction()
    {
        Assert.Equal(F("sin(t)"), Convolution.TryOf(F("δ(t)"), F("sin(t)")));
        Assert.Equal(F("e^(-(t-2))·1(t-2)"), Convolution.TryOf(F("e^(-t)"), F("δ(t-2)")));
    }

    [Fact]
    public void TheInverseOfAProduct_ByConvolution_MatchesTheDirectInverse()
    {
        Polynomial s = Polynomial.Of(Symbol.S);
        RationalFunction first = RationalFunction.One / RationalFunction.FromPolynomial(s + Polynomial.Constant(BigRational.One));
        RationalFunction second = RationalFunction.One / RationalFunction.FromPolynomial((s * s) + Polynomial.Constant(new BigRational(4)));
        Assert.True(Convolution.TryInverseOfProduct(first, second, out TimeExpr? result));
        Assert.Equal(F("1/5·e^(-t) - 1/5·cos(2t) + 1/10·sin(2t)"), result);
    }

    [Fact]
    public void TheSolution_HasTheIntegral_TheTransform_AndTheCheck()
    {
        Assert.True(Convolution.TryExplain(F("e^(-t)"), F("e^(-2t)"), out Solution? solution));
        Assert.Equal(["Dane", "Całka splotowa", "Druga droga: transformata", "Sprawdzenie"], solution.Steps.Select(step => step.Title));
        Assert.Contains("ta sama", solution.Steps[3].Body.ToPlainText().Replace("tę samą", "ta sama", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void DoubleComplexPoles_AreInvertedByResidues_SoBothWaysAgree()
    {
        Assert.True(Convolution.TryByTransform(F("sin(t)"), F("cos(t)"), out TimeExpr? byTransform));
        Assert.Equal(F("1/2·t·sin(t)"), byTransform);
        Assert.True(Convolution.TryExplain(F("sin(t)"), F("cos(t)"), out Solution? solution));
        Assert.Equal(4, solution.Steps.Length);
    }

    [Fact]
    public void ADelayedPolynomial_IsNotConvolvedByTheIntegral() =>
        Assert.Null(Convolution.TryOf(F("1(t-1)"), F("t")));
}
