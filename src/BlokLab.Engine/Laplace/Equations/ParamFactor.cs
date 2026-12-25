// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// An irreducible factor of the denominator of X(s), monic: <c>s − p</c> (a real pole p) or <c>(s − σ)² + ω²</c>
/// (the poles σ ± jω); p, σ and ω may hold parameters.
/// </summary>
/// <param name="Base">The factor as a polynomial in s.</param>
/// <param name="Pole">The pole p of a linear factor, σ of a quadratic one.</param>
/// <param name="Omega">ω of a quadratic factor; zero for a linear one.</param>
// Czynnik mianownika: (s − p) albo (s − σ)² + ω².
public sealed record ParamFactor(ParamPolynomial Base, RationalFunction Pole, RationalFunction Omega)
{
    /// <summary>True for <c>(s − σ)² + ω²</c>.</summary>
    // Czy kwadratowy.
    public bool IsQuadratic => Base.Degree == 2;

    /// <summary><c>s − p</c>.</summary>
    // Czynnik liniowy s − p.
    public static ParamFactor LinearOf(RationalFunction pole) => new(ParamPolynomial.Linear(pole), pole, RationalFunction.Zero);

    /// <summary><c>(s − σ)² + ω²</c>.</summary>
    // Czynnik kwadratowy (s − σ)² + ω².
    public static ParamFactor QuadraticOf(RationalFunction sigma, RationalFunction omega) =>
        new(Surds.Reduce(ParamPolynomial.Linear(sigma).Pow(2) + ParamPolynomial.Constant(omega * omega)), sigma, omega);
}
