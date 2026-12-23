using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Numeric;

/// <summary>The inverse transform with numeric poles when the denominator does not factor exactly (LTR-018).</summary>
public sealed class ApproximateInverseTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    // F(s) and its proper part (F minus the whole part), whose impulse response is simulated.
    public static TheoryData<string, string> Functions() => new()
    {
        { "1/(s^3+s+1)", "1/(s^3+s+1)" },
        { "1/(s^3+2*s^2+3*s+1)", "1/(s^3+2*s^2+3*s+1)" },
        { "(s+2)/(s^3+2*s^2+3*s+1)", "(s+2)/(s^3+2*s^2+3*s+1)" },
        { "5/(2*s^3+2*s+2)", "5/(2*s^3+2*s+2)" },
        { "1/(s*(s^3+s+1))", "1/(s*(s^3+s+1))" },
        { "(s+1)/((s+3)*(s^3+2*s^2+3*s+1))", "(s+1)/((s+3)*(s^3+2*s^2+3*s+1))" },
        { "1/((s^2+2*s+5)*(s^3+s+1))", "1/((s^2+2*s+5)*(s^3+s+1))" },
        { "1/(s^3+s+1)^2", "1/(s^3+s+1)^2" },
        { "1/(s^4+s+1)", "1/(s^4+s+1)" },
        { "(s^4+1)/(s^3+s+1)", "(-s^2-s+1)/(s^3+s+1)" },
    };

    [Theory]
    [MemberData(nameof(Functions))]
    public void TheResult_AgreesWithTheSimulation(string function, string proper)
    {
        Assert.True(ApproximateInverse.TrySolve(R(function), out ApproximateOriginal? original, out string? message), message);
        StepResponse simulation = StepResponse.Impulse(R(proper));
        Assert.Null(simulation.Message);
        double largest = Math.Max(1, simulation.Values.Max(value => Math.Abs(value)));
        double worst = 0;
        for (int i = 0; i < simulation.Times.Length; i++)
        {
            worst = Math.Max(worst, Math.Abs(original.Evaluate(simulation.Times[i]) - simulation.Values[i]) / largest);
        }

        Assert.True(worst < 1e-8, $"{function}: difference {worst} from the simulation");
    }

    [Theory]
    [InlineData("1/(s^3+s+1)", "0,4172e^(−0,6823t) + e^(0,3412t)(−0,4172cos(1,162t) + 0,3676sin(1,162t))")]
    [InlineData("1/(s^3+2*s^2+3*s+1)", "0,5451e^(−0,4302t) + e^(−0,7849t)(−0,5451cos(1,307t) − 0,1479sin(1,307t))")]
    [InlineData("(s+2)/(s^3+2*s^2+3*s+1)", "0,8557e^(−0,4302t) + e^(−0,7849t)(−0,8557cos(1,307t) + 0,5328sin(1,307t))")]
    public void TheResult_HasFourSignificantDigits(string function, string expected)
    {
        // The digits come from an independent calculation (Durand–Kerner roots, residues N(p)/D′(p)).
        Assert.True(ApproximateInverse.TrySolve(R(function), out ApproximateOriginal? original, out string? message), message);
        Assert.Equal(expected, UnicodeFormatter.Format(original.ToMathNode()));
    }

    [Fact]
    public void ThePoles_AreRealFirstThenTheUpperMemberOfThePair()
    {
        Assert.True(ApproximateInverse.TrySolve(R("1/(s^3+s+1)"), out ApproximateOriginal? original, out string? message), message);
        Assert.Collection(original.Poles,
            pole => Assert.Equal(-0.682327803828, pole.Value.Real, 1e-11),
            pole => Assert.Equal(1.1615414, pole.Value.Imaginary, 1e-6),
            pole => Assert.Equal(-1.1615414, pole.Value.Imaginary, 1e-6));
        Assert.All(original.Poles, pole => Assert.Null(pole.Exact));
    }

    [Fact]
    public void AnExactFactor_KeepsItsExactPole()
    {
        Assert.True(ApproximateInverse.TrySolve(R("1/(s*(s^3+s+1))"), out ApproximateOriginal? original, out string? message), message);
        ApproximatePole zero = original.Poles[0];
        Assert.Equal(ExactComplex.Zero, zero.Exact);
        Assert.Equal(1, zero.Coefficients[0].Real, 1e-12);
    }

    [Fact]
    public void EveryStepWithNumbers_IsMarkedAsApproximate()
    {
        Assert.True(ApproximateInverse.TryExplain(R("2/(s^3+2*s^2+3*s+1)"), out Solution? solution, out string? message), message);
        IEnumerable<SolutionStep> numeric = solution.Steps.Where(step => !step.RuleId.StartsWith("laplace.inverse.", StringComparison.Ordinal));
        Assert.All(numeric, step => Assert.Contains("wartości przybliżone (4 cyfry znaczące)", step.Body.ToPlainText(), StringComparison.OrdinalIgnoreCase));
        Assert.Contains(solution.Steps, step => step.Kind == StepKind.Result);
        Assert.Contains("przybliżone", solution.Method, StringComparison.Ordinal);
        Assert.Single(solution.Warnings);
    }

    [Theory]
    [MemberData(nameof(Functions))]
    public void EveryCheck_Agrees(string function, string proper)
    {
        _ = proper;
        Assert.True(ApproximateInverse.TryExplain(R(function), out Solution? solution, out string? message), message);
        List<SolutionStep> checks = [.. solution.Steps.Where(step => step.Kind == StepKind.Check)];
        Assert.Contains(checks, step => step.Title == "transformata wyniku w punktach");
        Assert.All(checks, step => Assert.StartsWith("zgodne", step.Verdict, StringComparison.Ordinal));
        Assert.Contains("transformata wyniku w punktach", solution.VerifiedBy);
    }

    [Fact]
    public void TheSimulationCheck_IsShownForTheTaskOfTheStep()
    {
        Assert.True(ApproximateInverse.TryExplain(R("1/(s^3+s+1)"), out Solution? solution, out string? message), message);
        SolutionStep check = Assert.Single(solution.Steps, step => step.Title == "symulacja numeryczna");
        Assert.Equal("zgodne z symulacją numeryczną", check.Verdict);
        Assert.Contains("RK4", check.Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void APolynomialDenominatorUnchanged_IsNotShownFactoredAgain()
    {
        Assert.True(ApproximateInverse.TryExplain(R("1/(s^3+s+1)"), out Solution? solution, out string? message), message);
        Assert.DoesNotContain(solution.Steps, step => step.RuleId == "laplace.inverse.denominator");
        Assert.True(ApproximateInverse.TryExplain(R("1/(s*(s^3+s+1))"), out Solution? mixed, out message), message);
        Assert.Contains(mixed.Steps, step => step.RuleId == "laplace.inverse.denominator");
    }

    [Fact]
    public void ADoublePole_UsesTheDerivativeFormula()
    {
        Assert.True(ApproximateInverse.TryExplain(R("1/(s^3+s+1)^2"), out Solution? solution, out string? message), message);
        Assert.Equal(3, solution.Steps.Count(step => step.RuleId is "laplace.approximate.multiple" or "laplace.approximate.conjugate"));
        Assert.Contains("t", UnicodeFormatter.Format(solution.Result), StringComparison.Ordinal);
    }

    [Fact]
    public void TheCoefficients_OfAKnownDoublePole_AreTheExactOnes()
    {
        // 1/((s+1)²(s+2)): Res at −1 = (t − 1)e^(−t), Res at −2 = e^(−2t).
        UnivariatePolynomial one = UnivariatePolynomial.FromCoefficients([BigRational.One]);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromCoefficients([1, 4, 5, 2]);
        ImmutableArray<Complex> atMinusOne = ApproximateInverse.Coefficients(one, denominator, new Complex(-1, 0), 2);
        Assert.Equal(-1, atMinusOne[0].Real, 1e-12);
        Assert.Equal(1, atMinusOne[1].Real, 1e-12);
        Assert.Equal(1, ApproximateInverse.Coefficients(one, denominator, new Complex(-2, 0), 1)[0].Real, 1e-12);
    }

    [Fact]
    public void AnExactDenominator_IsLeftToTheExactMethod()
    {
        Assert.False(ApproximateInverse.TrySolve(R("1/((s+1)*(s+2))"), out _, out string? message));
        Assert.Contains("dokładnie", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parameters_GiveAPolishMessage()
    {
        Assert.False(ApproximateInverse.TrySolve(R("1/(s^3+a*s+1)"), out _, out string? message));
        Assert.Contains("parametry", message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResidueMethod_FallsBackToApproximateValues()
    {
        Assert.True(ResidueInverse.TryExplain(R("1/(s^3+s+1)"), out Solution? solution, out string? message), message);
        Assert.Equal("metoda residuów, wartości przybliżone", solution.Method);
    }

    [Theory]
    [InlineData(0.6823278038, "0,6823")]
    [InlineData(-1.1615414, "−1,162")]
    [InlineData(12345.6, "12350")]
    [InlineData(-0.000123456, "−0,0001235")]
    [InlineData(9.99996, "10")]
    [InlineData(0.5, "0,5")]
    public void Numbers_AreRoundedToFourSignificantDigits(double value, string expected) =>
        Assert.Equal(expected, ApproximateDisplay.Text(value));
}
