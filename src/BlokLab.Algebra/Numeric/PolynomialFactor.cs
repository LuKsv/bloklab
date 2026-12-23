// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>A factor of a factored polynomial with its power.</summary>
/// <param name="Polynomial">The factor: a linear one for a rational root, otherwise a polynomial without rational roots.</param>
/// <param name="Power">How many times the factor occurs.</param>
// Rekord: czynnik wielomianu i ile razy występuje.
public sealed record PolynomialFactor(UnivariatePolynomial Polynomial, int Power);
