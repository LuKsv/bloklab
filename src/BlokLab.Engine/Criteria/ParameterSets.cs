using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Criteria;

/// <summary>
/// Finds the values of one parameter for which a list of rational functions of that parameter has a wanted pattern of signs.
/// The signs can only change at roots of the numerators and denominators (rational ones exact, the others approximate), so the line
/// is cut there and every piece is checked exactly at a sample point.
/// </summary>
internal static class ParameterSets
{
    /// <summary>The open intervals between the critical points on which <paramref name="isWanted"/> holds for the signs of <paramref name="functions"/>.</summary>
    public static ImmutableArray<ParameterInterval> Intervals(Symbol parameter, RationalFunction[] functions, Func<int[], bool> isWanted)
    {
        List<ParameterBound> points = [];
        foreach (RationalFunction function in functions)
        {
            AddRoots(points, function.Numerator, parameter);
            AddRoots(points, function.Denominator, parameter);
        }

        ParameterBound[] cuts = Distinct(points);
        List<ParameterInterval> result = [];
        for (int i = 0; i <= cuts.Length; i++)
        {
            ParameterBound? lower = i == 0 ? null : cuts[i - 1];
            ParameterBound? upper = i == cuts.Length ? null : cuts[i];
            Dictionary<Symbol, BigRational> values = new() { [parameter] = Sample(lower, upper) };
            if (isWanted([.. functions.Select(function => function.Evaluate(values).Sign)]))
            {
                result.Add(new ParameterInterval(lower, upper));
            }
        }

        return [.. result];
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
