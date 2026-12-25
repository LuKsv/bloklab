// Biblioteki: niezmienne tablice, BigInteger, funkcje wymierne i pierwiastki.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>
/// Finds the values of one parameter for which a list of rational functions of that parameter has a wanted pattern of signs.
/// The signs can only change at roots of the numerators and denominators (rational ones exact, the others approximate), so the line
/// is cut there and every piece is checked exactly at a sample point.
/// </summary>
// Przedziały parametru, w których znaki funkcji spełniają warunek.
internal static class ParameterSets
{
    /// <summary>The open intervals between the critical points on which <paramref name="isWanted"/> holds for the signs of <paramref name="functions"/>.</summary>
    // Dzieli oś parametru pierwiastkami funkcji i sprawdza każdy przedział.
    public static ImmutableArray<ParameterInterval> Intervals(Symbol parameter, RationalFunction[] functions, Func<int[], bool> isWanted)
    {
        // Punkty podziału.
        List<ParameterBound> points = [];
        // Każda funkcja.
        foreach (RationalFunction function in functions)
        {
            // Pierwiastki licznika.
            AddRoots(points, function.Numerator, parameter);
            // Pierwiastki mianownika.
            AddRoots(points, function.Denominator, parameter);
        }

        // Punkty bez powtórzeń.
        ParameterBound[] cuts = Distinct(points);
        // Przedziały wynikowe.
        List<ParameterInterval> result = [];
        // Każdy przedział między punktami.
        for (int i = 0; i <= cuts.Length; i++)
        {
            // Dolna granica.
            ParameterBound? lower = i == 0 ? null : cuts[i - 1];
            // Górna granica.
            ParameterBound? upper = i == cuts.Length ? null : cuts[i];
            // Punkt próbny.
            Dictionary<Symbol, BigRational> values = new() { [parameter] = Sample(lower, upper) };
            // Znaki funkcji w punkcie spełniają warunek.
            if (isWanted([.. functions.Select(function => function.Evaluate(values).Sign)]))
            {
                // Dodajemy przedział.
                result.Add(new ParameterInterval(lower, upper));
            }
        }

        // Przedziały.
        return [.. result];
    }

    // Dodaje rzeczywiste pierwiastki wielomianu względem parametru.
    private static void AddRoots(List<ParameterBound> points, Polynomial polynomial, Symbol parameter)
    {
        // Wielomian jednej zmiennej.
        UnivariatePolynomial univariate = UnivariatePolynomial.FromPolynomial(polynomial, parameter);
        // Stała nie ma pierwiastków.
        if (univariate.Degree < 1)
        {
            // Koniec.
            return;
        }

        // Każdy pierwiastek.
        foreach (PolynomialRoot root in RootFinder.Roots(univariate))
        {
            // Dokładny.
            if (root.Exact is { } exact)
            {
                // Granica dokładna.
                points.Add(new ParameterBound((double)exact.Numerator / (double)exact.Denominator, exact));
            }
            // Przybliżony rzeczywisty.
            else if (Math.Abs(root.Value.Imaginary) < 1e-9)
            {
                // Granica przybliżona.
                points.Add(new ParameterBound(root.Value.Real, null));
            }
        }
    }

    // Sorted, without repeats (an exact value wins over an approximation of the same number).
    private static ParameterBound[] Distinct(List<ParameterBound> points)
    {
        // Wynik.
        List<ParameterBound> result = [];
        // Punkty posortowane, dokładne przed przybliżonymi.
        foreach (ParameterBound point in points.OrderBy(p => p.Value).ThenBy(p => p.Exact is null))
        {
            // Nowa wartość.
            if (result.Count == 0 || Math.Abs(point.Value - result[^1].Value) > 1e-9)
            {
                // Dodajemy.
                result.Add(point);
            }
        }

        // Punkty.
        return [.. result];
    }

    // A rational number strictly inside the interval, so the signs can be evaluated exactly.
    private static BigRational Sample(ParameterBound? lower, ParameterBound? upper)
    {
        // Wartość w środku przedziału.
        double value = (lower, upper) switch
        {
            // Cała oś: 0.
            (null, null) => 0,
            // Bez dolnej: górna − 1.
            (null, not null) => upper.Value - 1,
            // Bez górnej: dolna + 1.
            (not null, null) => lower.Value + 1,
            // Środek.
            _ => (lower!.Value + upper!.Value) / 2,
        };
        // Skala do ułamka.
        const long Scale = 1_000_000_000;
        // Ułamek dokładny.
        return new BigRational(new BigInteger(Math.Round(value * Scale)), Scale);
    }
}
