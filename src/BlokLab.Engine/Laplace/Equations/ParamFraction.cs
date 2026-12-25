// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>One partial fraction <c>Numerator / Factorᴾᵒʷᵉʳ</c>; the numerator has a lower degree than the factor.</summary>
/// <param name="Factor">The factor of the denominator.</param>
/// <param name="Power">Its power (1 for a simple pole).</param>
/// <param name="Numerator">A constant for a linear factor, <c>Bs + C</c> for a quadratic one.</param>
// Ułamek prosty: licznik przez potęgę czynnika.
public sealed record ParamFraction(ParamFactor Factor, int Power, ParamPolynomial Numerator);
