// Przestrzenie nazw algebry.
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>One simple fraction Numerator/Factorᴾᵒʷᵉʳ of a partial-fraction expansion found by comparing coefficients (LTR-013).</summary>
/// <param name="Factor">The monic factor of the denominator (linear or an irreducible quadratic).</param>
/// <param name="Power">The power of the factor in this fraction.</param>
/// <param name="Letters">The unknowns of the numerator: one for a linear factor (A), two for a quadratic one (B·s + C).</param>
/// <param name="Numerator">The numerator found: a constant, or B·s + C.</param>
// Ułamek prosty: czynnik, potęga, litery stałych, licznik.
public sealed record FractionPart(UnivariatePolynomial Factor, int Power, IReadOnlyList<string> Letters, UnivariatePolynomial Numerator)
{
    /// <summary>The fraction as a rational function of s.</summary>
    // Ułamek jako funkcja wymierna.
    public RationalFunction ToRationalFunction() =>
        RationalFunction.FromPolynomial(Numerator.ToPolynomial(Symbol.S)) / RationalFunction.FromPolynomial(Factor.Pow(Power).ToPolynomial(Symbol.S));
}
