// Biblioteki: kolekcje niezmienne i liczby zespolone (Complex).
using System.Collections.Immutable;
using System.Numerics;

// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>A monic factor of an <see cref="ExactFactorization"/> with its power and its roots.</summary>
/// <param name="Polynomial">The monic factor, e.g. s + 1/3 or s² + 2s − 1.</param>
/// <param name="Power">How many times the factor occurs.</param>
/// <param name="Kind">How the roots are known.</param>
/// <param name="Roots">The exact roots (empty for <see cref="ExactFactorKind.Approximate"/>).</param>
/// <param name="ApproximateRoots">The numeric roots, only for <see cref="ExactFactorKind.Approximate"/>.</param>
// Rekord: jeden czynnik rozkładu (unormowany wielomian, potęga, rodzaj pierwiastków i same pierwiastki).
public sealed record ExactFactor(
    UnivariatePolynomial Polynomial,
    int Power,
    ExactFactorKind Kind,
    ImmutableArray<ExactComplex> Roots,
    ImmutableArray<Complex> ApproximateRoots)
{
    /// <summary>True when the roots of the factor are exact.</summary>
    // Czy pierwiastki czynnika są znane dokładnie.
    public bool IsExact => Kind != ExactFactorKind.Approximate;
}
