// BigInteger; potem przestrzenie nazw algebry.
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>The inverse Laplace transform by the table: constant, <c>t^n e^(pt)</c>, <c>e^(pt) sin ωt</c> and <c>e^(pt) cos ωt</c>.</summary>
// Odwrotna transformata liczbowa z ułamków prostych; klasa statyczna.
public static class InverseLaplace
{
    /// <summary>Inverts every partial fraction.</summary>
    /// <exception cref="ArgumentException">The function is improper (a Dirac impulse would appear), or a factor has irrational poles.</exception>
    // Odwrotna z rozkładu.
    public static TimeFunction Of(PartialFractions expansion)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(expansion);
        // Część całkowita…
        if (!expansion.WholePart.IsZero)
        {
            // …błąd: impuls.
            throw new ArgumentException("Funkcja nie jest właściwa: jej odwrotna transformata zawiera impuls Diraca, którego nie ma w tabeli.");
        }

        // Wyrazy.
        List<TimeTerm> terms = [];
        // Dla każdego ułamka…
        foreach (PartialFractionTerm term in expansion.Terms)
        {
            // …odwracamy.
            terms.AddRange(Invert(term));
        }

        // Funkcja.
        return new TimeFunction(terms);
    }

    /// <summary>Decomposes the function and inverts it.</summary>
    // Odwrotna funkcji wymiernej.
    public static TimeFunction Of(RationalFunction function) => Of(PartialFractions.Of(function, Symbol.S));

    /// <summary>The table entries of one partial fraction.</summary>
    // Odwrotna jednego ułamka.
    public static IReadOnlyList<TimeTerm> Invert(PartialFractionTerm term)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(term);
        // Liniowy…
        if (term.Base.Degree == 1)
        {
            // A/(qs − r)^k = A/q^k · 1/(s − p)^k with p = r/q, and 1/(s − p)^k ↔ t^(k−1) e^(pt)/(k−1)!.
            BigRational q = term.Base.Coefficients[0];
            // …biegun…
            BigRational pole = -term.Base.Coefficients[1] / q;
            // …współczynnik…
            BigRational coefficient = term.Numerator.LeadingCoefficient / q.Pow(term.Power) / Factorial(term.Power - 1);
            // …wyraz.
            return [new TimeTerm(coefficient, term.Power - 1, pole)];
        }

        // Kwadratowy w pierwszej potędze…
        if (term.Base.Degree == 2 && term.Power == 1)
        {
            // …współczynnik wiodący…
            BigRational lead = term.Base.Coefficients[0];
            // …σ…
            BigRational sigma = term.Base.Coefficients[1] / lead / 2;
            // …ω²…
            BigRational squared = (term.Base.Coefficients[2] / lead) - (sigma * sigma);
            // …ω wymierne…
            BigRational? frequency = squared.Sign > 0 ? Root(squared) : null;
            // …jest…
            if (frequency is { } omega)
            {
                // (n1 s + n0)/(s² + 2σs + σ² + ω²) = n1 (s + σ)/(…) + (n0 − n1σ)/(…).
                BigRational n1 = term.Numerator.Degree >= 1 ? term.Numerator.Coefficients[^2] / lead : BigRational.Zero;
                // …n0…
                BigRational n0 = term.Numerator.Coefficients[^1] / lead;
                // …część sin…
                BigRational sine = (n0 - (n1 * sigma)) / omega;
                // …wynik…
                List<TimeTerm> result = [];
                // …cos…
                if (!n1.IsZero)
                {
                    // …dodajemy.
                    result.Add(new TimeTerm(n1, 0, -sigma, TimeShape.Cosine, omega));
                }

                // …sin…
                if (!sine.IsZero)
                {
                    // …dodajemy.
                    result.Add(new TimeTerm(sine, 0, -sigma, TimeShape.Sine, omega));
                }

                // …wynik.
                return result;
            }
        }

        // Inne: błąd.
        throw new ArgumentException("Ten ułamek ma pierwiastki niewymierne lub wielokrotne zespolone, a w tabeli są tylko bieguny wymierne i pary zespolone z wymierną częstością.");
    }

    // n!.
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));

    // The exact square root of a positive rational, or null when it is irrational.
    private static BigRational? Root(BigRational value)
    {
        // Pierwiastek licznika.
        BigInteger? top = IntegerRoot(value.Numerator);
        // Pierwiastek mianownika.
        BigInteger? bottom = IntegerRoot(value.Denominator);
        // Wynik albo null.
        return top is { } t && bottom is { } b ? new BigRational(t, b) : null;
    }

    // Całkowity pierwiastek (bisekcja) albo null.
    private static BigInteger? IntegerRoot(BigInteger value)
    {
        // Dół.
        BigInteger low = BigInteger.Zero;
        // Góra.
        BigInteger high = value + 1;
        // Dopóki przedział niepusty…
        while (low < high)
        {
            // …środek…
            BigInteger middle = (low + high) / 2;
            // …za mały…
            if (middle * middle < value)
            {
                // …w górę…
                low = middle + 1;
            }
            // …inaczej…
            else
            {
                // …w dół.
                high = middle;
            }
        }

        // Dokładny albo null.
        return low * low == value ? low : null;
    }
}
