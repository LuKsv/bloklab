// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>
/// The conditions on a parameter for stability by Routh: the first column must have one strict sign. Every element is a rational
/// function of the parameter; the places where one changes sign are its roots (rational ones exact, the others approximate), and
/// between them the signs are checked exactly at a sample point.
/// </summary>
// Warunki stabilności na parametr z tablicy Routha.
public static class RouthConditions
{
    /// <summary>
    /// The stable set of the parameter, or null when the polynomial does not have exactly one parameter.
    /// A table that cannot be finished for any value of the parameter (an identically zero element or row) gives the empty set.
    /// </summary>
    // Przedziały parametru, dla których pierwsza kolumna ma stały znak.
    public static ParameterConditions? Solve(CharacteristicPolynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Tylko jeden parametr.
        if (polynomial.Parameters.Length != 1)
        {
            // Brak.
            return null;
        }

        // Parametr.
        Symbol parameter = polynomial.Parameters[0];
        // Tablica Routha.
        RouthTable table = RouthTable.Build(polynomial);
        // Niepełna tablica.
        if (!table.IsComplete)
        {
            // Brak przedziałów.
            return new ParameterConditions(parameter, []);
        }

        // The first column must have one strict sign.
        return new ParameterConditions(parameter, ParameterSets.Intervals(parameter, [.. table.FirstColumn], signs => signs.All(sign => sign > 0) || signs.All(sign => sign < 0)));
    }
}
