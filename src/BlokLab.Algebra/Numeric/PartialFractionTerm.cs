// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>One partial fraction <c>Numerator / Base^Power</c>; the base is a factor of the denominator, the numerator is lower in degree than the base.</summary>
/// <param name="Numerator">The numerator: a constant for a linear base, <c>As + B</c> for a quadratic one.</param>
/// <param name="Base">The factor of the denominator: <c>qs − p</c> (a rational pole) or a polynomial without rational roots.</param>
/// <param name="Power">The power of the base (1 for a simple pole).</param>
// Rekord: jeden ułamek prosty licznik / podstawa^potęga.
public sealed record PartialFractionTerm(UnivariatePolynomial Numerator, UnivariatePolynomial Base, int Power);
