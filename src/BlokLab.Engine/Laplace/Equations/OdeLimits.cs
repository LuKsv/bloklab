// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The limits of a differential equation solved step by step (LRR-020, like <see cref="Inverse.InverseLimits"/>): the
/// transform X(s) has a denominator of degree at most <see cref="MaxDegree"/> and at most <see cref="MaxTerms"/> terms, so
/// an equation of order up to 8 with its forcing is solved in about a second; above them a Polish message says why.
/// </summary>
// Limity równania różniczkowego (klasa statyczna).
public static class OdeLimits
{
    /// <summary>The highest degree of the denominator of X(s).</summary>
    // Największy stopień mianownika X(s).
    public const int MaxDegree = 30;

    /// <summary>The most terms of the numerator and the denominator of X(s) together.</summary>
    // Najwięcej składników licznika i mianownika razem.
    public const int MaxTerms = 40;

    /// <summary>Null when <paramref name="transform"/> is within the limits, else a Polish message with the reason and a hint.</summary>
    // Sprawdza limity transformaty X(s).
    public static string? Check(RationalFunction transform)
    {
        // Transformata nie może być null.
        ArgumentNullException.ThrowIfNull(transform);
        // Stopień mianownika.
        int degree = transform.Denominator.Degree(Symbol.S);
        // Za wysoki…
        if (degree > MaxDegree)
        {
            // …komunikat.
            return $"Mianownik X(s) ma stopień {degree}, a program rozwiązuje krok po kroku równania, w których jest on najwyżej {MaxDegree}. Obniż potęgę t w wymuszeniu albo rząd równania.";
        }

        // Liczba składników.
        int terms = transform.Numerator.Terms.Count + transform.Denominator.Terms.Count;
        // Za dużo…
        return terms > MaxTerms
            ? $"Transformata X(s) ma {terms} składników w liczniku i mianowniku, a program rozwiązuje krok po kroku najwyżej {MaxTerms}. Uprość wymuszenie albo podziel je na części."
            : null;
    }
}
