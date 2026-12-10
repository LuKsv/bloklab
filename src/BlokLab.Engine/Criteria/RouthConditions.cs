using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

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

        RationalFunction[] column = [.. table.FirstColumn];
        List<ParameterBound> points = [];
        foreach (RationalFunction function in column)
        {
            AddRoots(points, function.Numerator, parameter);
            AddRoots(points, function.Denominator, parameter);
        }

        ParameterBound[] cuts = Distinct(points);
        List<ParameterInterval> stable = [];
        for (int i = 0; i <= cuts.Length; i++)
        {
            ParameterBound? lower = i == 0 ? null : cuts[i - 1];
            ParameterBound? upper = i == cuts.Length ? null : cuts[i];
            BigRational sample = Sample(lower, upper);
            Dictionary<Symbol, BigRational> values = new() { [parameter] = sample };
            int[] signs = [.. column.Select(function => function.Evaluate(values).Sign)];
            if (signs.All(sign => sign > 0) || signs.All(sign => sign < 0))
            {
                stable.Add(new ParameterInterval(lower, upper));
            }
        }

        return new ParameterConditions(parameter, [.. stable]);
    }

    private static void AddRoots(List<ParameterBound> points, Polynomial polynomial, Symbol parameter)
    {
        UnivariatePolynomial univariate = UnivariatePolynomial.FromPolynomial(polynomial, parameter);
        if (univariate.Degree < 1)
        {
            return;
        }

        foreach (PolynomialRoot root in RootFinder.Roots(univariate))
        {
            if (root.Exact is { } exact)
            {
                points.Add(new ParameterBound((double)exact.Numerator / (double)exact.Denominator, exact));
            }
            else if (Math.Abs(root.Value.Imaginary) < 1e-9)
            {
                points.Add(new ParameterBound(root.Value.Real, null));
            }
        }
    }

    // Sorted, without repeats (an exact value wins over an approximation of the same number).
    private static ParameterBound[] Distinct(List<ParameterBound> points)
    {
        List<ParameterBound> result = [];
        foreach (ParameterBound point in points.OrderBy(p => p.Value).ThenBy(p => p.Exact is null))
        {
            if (result.Count == 0 || Math.Abs(point.Value - result[^1].Value) > 1e-9)
            {
                result.Add(point);
            }
        }

        return [.. result];
    }

    // A rational number strictly inside the interval, so the signs can be evaluated exactly.
    private static BigRational Sample(ParameterBound? lower, ParameterBound? upper)
    {
        double value = (lower, upper) switch
        {
            (null, null) => 0,
            (null, not null) => upper.Value - 1,
            (not null, null) => lower.Value + 1,
            _ => (lower!.Value + upper!.Value) / 2,
        };
        const long Scale = 1_000_000_000;
        return new BigRational(new BigInteger(Math.Round(value * Scale)), Scale);
    }
}
