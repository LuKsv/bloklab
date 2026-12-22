using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>F(s) prepared for the inverse transform as on paper (LTR-010).</summary>
public sealed class InversePreparationTests
{
    private static readonly Polynomial S = Polynomial.Of(Symbol.S);

    private static Polynomial C(long value) => Polynomial.Constant(new BigRational(value));

    private static UnivariatePolynomial U(params long[] coefficients) => UnivariatePolynomial.FromCoefficients(coefficients.Select(c => new BigRational(c)));

    private static PreparedInverse Prepare(Polynomial top, Polynomial bottom)
    {
        Assert.True(InversePreparation.TryPrepare(top, bottom, out PreparedInverse? prepared, out string? message), message);
        AssertRebuilds(prepared);
        return prepared;
    }

    // W + K·N/D equals F exactly (the preparation does not change the function).
    private static void AssertRebuilds(PreparedInverse prepared)
    {
        RationalFunction whole = RationalFunction.FromPolynomial(prepared.WholePart.ToPolynomial(Symbol.S));
        RationalFunction fraction = prepared.Numerator.IsZero ? RationalFunction.Zero
            : RationalFunction.Constant(prepared.Constant) * RationalFunction.FromPolynomial(prepared.Numerator.ToPolynomial(Symbol.S))
                / RationalFunction.FromPolynomial(prepared.Denominator.Expand().ToPolynomial(Symbol.S));
        Assert.Equal(prepared.Original, whole + fraction);
    }

    private static string[] Titles(PreparedInverse prepared) => [.. prepared.Steps.Select(step => step.Title)];

    [Fact]
    public void Task1_TakesOutTheConstant_AndFactorsTheDenominator()
    {
        // 2/(s²(3s + 1)) = (2/3)·1/(s²(s + 1/3)).
        PreparedInverse prepared = Prepare(C(2), S.Pow(2) * ((C(3) * S) + C(1)));

        Assert.Equal(new BigRational(2, 3), prepared.Constant);
        Assert.Equal(U(1), prepared.Numerator);
        Assert.True(prepared.WholePart.IsZero);
        Assert.Equal([(U(1, 0), 2), (UnivariatePolynomial.FromCoefficients([BigRational.One, new BigRational(1, 3)]), 1)],
            prepared.Denominator.Factors.Select(f => (f.Polynomial, f.Power)).OrderBy(f => f.Power == 2 ? 0 : 1));
        Assert.Equal(["Funkcja do odwrócenia", "Stała przed ułamkiem", "Rozkład mianownika"], Titles(prepared));
        Assert.Contains("2/3", TextFormatter.Format(prepared.Steps[1].Formulas[0]), StringComparison.Ordinal);
    }

    [Fact]
    public void Task2_HasADoublePole()
    {
        // 1/((s + 2)(s − 3)²).
        PreparedInverse prepared = Prepare(C(1), (S + C(2)) * (S - C(3)).Pow(2));

        Assert.Equal(BigRational.One, prepared.Constant);
        Assert.Contains(prepared.Denominator.Factors, f => f.Polynomial == U(1, -3) && f.Power == 2);
        Assert.Contains(prepared.Denominator.Factors, f => f.Polynomial == U(1, 2) && f.Power == 1);
        Assert.Equal(["Funkcja do odwrócenia", "Rozkład mianownika"], Titles(prepared));
    }

    [Fact]
    public void AnImproperFraction_IsDivided_AndTheWholePartGivesImpulses()
    {
        // (s³ + 2s² + 3)/(s² + s) = s + 1 + (−s + 3)/(s² + s): δ′(t) + δ(t).
        PreparedInverse prepared = Prepare(S.Pow(3) + (C(2) * S.Pow(2)) + C(3), S.Pow(2) + S);

        Assert.Equal(U(1, 1), prepared.WholePart);
        Assert.Equal(TimeExpr.Of(new TimeImpulse(RationalFunction.One, 1), new TimeImpulse(RationalFunction.One)), prepared.Impulses);
        Assert.Equal(new BigRational(-1), prepared.Constant);
        Assert.Equal(U(1, -3), prepared.Numerator);
        Assert.Contains("Część całkowita", Titles(prepared));
        Assert.Contains("δ", prepared.Steps.Single(s => s.Title == "Część całkowita").Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void ACommonFactor_IsCancelled()
    {
        // (s + 1)/((s + 1)(s + 2)) = 1/(s + 2).
        PreparedInverse prepared = Prepare(S + C(1), (S + C(1)) * (S + C(2)));

        Assert.Equal(U(1, 1), prepared.CommonFactor);
        Assert.Equal(U(1), prepared.Numerator);
        Assert.Equal(U(1, 2), Assert.Single(prepared.Denominator.Factors).Polynomial);
        Assert.Equal("Skrócenie wspólnego czynnika", prepared.Steps[1].Title);
    }

    [Theory]
    [InlineData(4, 13, "Δ = b² − 4ac = 4² − 4·1·13 = -36", "zespolone")]
    [InlineData(2, -1, "= 8", "niewymierne")]
    public void ATrinomial_ShowsItsDiscriminant(long b, long c, string discriminant, string kind)
    {
        PreparedInverse prepared = Prepare(S + C(4), S.Pow(2) + (C(b) * S) + C(c));

        string text = prepared.Steps.Single(s => s.Title == "Rozkład mianownika").Body.ToPlainText();
        Assert.Contains(discriminant, text, StringComparison.Ordinal);
        Assert.Contains(kind, text, StringComparison.Ordinal);
        Assert.Equal(2, Assert.Single(prepared.Denominator.Factors).Polynomial.Degree);
    }

    [Fact]
    public void AFunctionThatIsAPolynomial_IsOnlyImpulses()
    {
        PreparedInverse prepared = Prepare(C(3) * S, C(1));

        Assert.Equal(TimeExpr.Of(new TimeImpulse(RationalFunction.Constant(new BigRational(3)), 1)), prepared.Impulses);
        Assert.True(prepared.Numerator.IsZero);
    }

    [Fact]
    public void Parameters_AreRefusedInPolish()
    {
        Assert.False(InversePreparation.TryPrepare(Polynomial.Of(new Symbol("a")), S, out _, out string? message));
        Assert.Contains("parametry", message, StringComparison.Ordinal);
    }
}
