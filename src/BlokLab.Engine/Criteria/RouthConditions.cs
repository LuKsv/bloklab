using BlokLab.Algebra;

namespace BlokLab.Engine.Criteria;

/// <summary>
/// The conditions on a parameter for stability by Routh: the first column must have one strict sign. Every element is a rational
/// function of the parameter; the places where one changes sign are its roots (rational ones exact, the others approximate), and
/// between them the signs are checked exactly at a sample point.
/// </summary>
public static class RouthConditions
{
    /// <summary>
    /// The stable set of the parameter, or null when the polynomial does not have exactly one parameter.
    /// A table that cannot be finished for any value of the parameter (an identically zero element or row) gives the empty set.
    /// </summary>
    public static ParameterConditions? Solve(CharacteristicPolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.Parameters.Length != 1)
        {
            return null;
        }

        Symbol parameter = polynomial.Parameters[0];
        RouthTable table = RouthTable.Build(polynomial);
        if (!table.IsComplete)
        {
            return new ParameterConditions(parameter, []);
        }

        // The first column must have one strict sign.
        return new ParameterConditions(parameter, ParameterSets.Intervals(parameter, [.. table.FirstColumn], signs => signs.All(sign => sign > 0) || signs.All(sign => sign < 0)));
    }
}
