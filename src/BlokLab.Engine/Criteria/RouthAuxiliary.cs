// Biblioteki: niezmienne tablice i funkcje wymierne.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>
/// The auxiliary polynomial taken from the row above a zero row: <c>A(s) = c₀·s^p + c₁·s^(p−2) + …</c>. It has an even number of
/// roots placed symmetrically about the origin (in pairs ±r or ±jω), so it is a factor of the characteristic polynomial.
/// </summary>
/// <param name="Power">The highest power <c>p</c> of the auxiliary polynomial (the power of the row it was taken from).</param>
/// <param name="Coefficients">The elements of that row, for the powers <c>p, p − 2, p − 4, …</c>.</param>
/// <param name="RowIndex">The index in <see cref="RouthTable.Rows"/> of the row that replaced the zero row.</param>
// Wielomian pomocniczy z wiersza nad wierszem zerowym.
public sealed record RouthAuxiliary(int Power, ImmutableArray<RationalFunction> Coefficients, int RowIndex)
{
    /// <summary>The auxiliary polynomial as a function of <c>s</c> (a polynomial when the elements are numbers).</summary>
    // Wielomian pomocniczy A(s).
    public RationalFunction ToFunction() => Coefficients
        .Select((coefficient, j) => (coefficient, exponent: Power - (2 * j)))
        .Where(item => item.exponent >= 0)
        .Select(item => item.coefficient * RationalFunction.FromPolynomial(Polynomial.Of(Symbol.S).Pow(item.exponent)))
        .Aggregate(RationalFunction.Zero, (sum, term) => sum + term);

    /// <summary>Its derivative <c>dA/ds</c>, whose coefficients make the new row.</summary>
    // Pochodna dA/ds.
    public RationalFunction ToDerivative() => Coefficients
        .Select((coefficient, j) => (coefficient, exponent: Power - (2 * j)))
        .Where(item => item.exponent >= 1)
        .Select(item => item.coefficient * (RationalFunction)item.exponent * RationalFunction.FromPolynomial(Polynomial.Of(Symbol.S).Pow(item.exponent - 1)))
        .Aggregate(RationalFunction.Zero, (sum, term) => sum + term);
}
