// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// F(s) prepared for the inverse transform (LTR-010): F = W(s) + K·N(s)/D(s) with the common factor cancelled, W the whole part
/// (it gives impulses), K the constant taken out and N, D monic, D factored exactly; with the steps that show it.
/// </summary>
/// <param name="Original">F(s) as given.</param>
/// <param name="CommonFactor">The monic common factor of the numerator and the denominator (1 when there is none).</param>
/// <param name="WholePart">W(s), zero for a proper fraction.</param>
/// <param name="Impulses">ℒ⁻¹[W]: c·δ(t) for a constant, c·δ′(t) for c·s, and so on.</param>
/// <param name="Constant">K, the constant in front of the proper fraction.</param>
/// <param name="Numerator">N(s), monic (zero when the fraction part is zero).</param>
/// <param name="Denominator">D(s), monic, factored.</param>
/// <param name="Steps">The steps of the preparation, numbered from 1.</param>
// Funkcja przygotowana do odwrócenia: części, stała, rozkład mianownika, kroki.
public sealed record PreparedInverse(
    RationalFunction Original,
    UnivariatePolynomial CommonFactor,
    UnivariatePolynomial WholePart,
    TimeExpr Impulses,
    BigRational Constant,
    UnivariatePolynomial Numerator,
    ExactFactorization Denominator,
    ImmutableArray<SolutionStep> Steps);
