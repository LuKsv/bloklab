using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace;

/// <summary>The inverse Laplace transform by the table: constant, <c>t^n e^(pt)</c>, <c>e^(pt) sin ωt</c> and <c>e^(pt) cos ωt</c>.</summary>
public static class InverseLaplace
{
    /// <summary>Inverts every partial fraction.</summary>
    /// <exception cref="ArgumentException">The function is improper (a Dirac impulse would appear), or a factor has irrational poles.</exception>
    public static TimeFunction Of(PartialFractions expansion)
    {
        ArgumentNullException.ThrowIfNull(expansion);
        if (!expansion.WholePart.IsZero)
        {
            throw new ArgumentException("Funkcja nie jest właściwa: jej odwrotna transformata zawiera impuls Diraca, którego nie ma w tabeli.");
        }

        List<TimeTerm> terms = [];
        foreach (PartialFractionTerm term in expansion.Terms)
        {
            terms.AddRange(Invert(term));
        }

        return new TimeFunction(terms);
    }

    /// <summary>Decomposes the function and inverts it.</summary>
    public static TimeFunction Of(RationalFunction function) => Of(PartialFractions.Of(function, Symbol.S));

    /// <summary>The table entries of one partial fraction.</summary>
    public static IReadOnlyList<TimeTerm> Invert(PartialFractionTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        if (term.Base.Degree == 1)
        {
            // A/(qs − r)^k = A/q^k · 1/(s − p)^k with p = r/q, and 1/(s − p)^k ↔ t^(k−1) e^(pt)/(k−1)!.
            BigRational q = term.Base.Coefficients[0];
            BigRational pole = -term.Base.Coefficients[1] / q;
            BigRational coefficient = term.Numerator.LeadingCoefficient / q.Pow(term.Power) / Factorial(term.Power - 1);
            return [new TimeTerm(coefficient, term.Power - 1, pole)];
        }

        if (term.Base.Degree == 2 && term.Power == 1)
        {
            BigRational lead = term.Base.Coefficients[0];
            BigRational sigma = term.Base.Coefficients[1] / lead / 2;
            BigRational squared = (term.Base.Coefficients[2] / lead) - (sigma * sigma);
            BigRational? frequency = squared.Sign > 0 ? Root(squared) : null;
            if (frequency is { } omega)
            {
                // (n1 s + n0)/(s² + 2σs + σ² + ω²) = n1 (s + σ)/(…) + (n0 − n1σ)/(…).
                BigRational n1 = term.Numerator.Degree >= 1 ? term.Numerator.Coefficients[^2] / lead : BigRational.Zero;
                BigRational n0 = term.Numerator.Coefficients[^1] / lead;
                BigRational sine = (n0 - (n1 * sigma)) / omega;
                List<TimeTerm> result = [];
                if (!n1.IsZero)
                {
                    result.Add(new TimeTerm(n1, 0, -sigma, TimeShape.Cosine, omega));
                }

                if (!sine.IsZero)
                {
                    result.Add(new TimeTerm(sine, 0, -sigma, TimeShape.Sine, omega));
                }

                return result;
            }
        }

        throw new ArgumentException("Ten ułamek ma pierwiastki niewymierne lub wielokrotne zespolone, a w tabeli są tylko bieguny wymierne i pary zespolone z wymierną częstością.");
    }

    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));

    // The exact square root of a positive rational, or null when it is irrational.
    private static BigRational? Root(BigRational value)
    {
        BigInteger? top = IntegerRoot(value.Numerator);
        BigInteger? bottom = IntegerRoot(value.Denominator);
        return top is { } t && bottom is { } b ? new BigRational(t, b) : null;
    }

    private static BigInteger? IntegerRoot(BigInteger value)
    {
        BigInteger low = BigInteger.Zero;
        BigInteger high = value + 1;
        while (low < high)
        {
            BigInteger middle = (low + high) / 2;
            if (middle * middle < value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low * low == value ? low : null;
    }
}
