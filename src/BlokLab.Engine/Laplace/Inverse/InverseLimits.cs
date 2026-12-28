// Biblioteki: algebra i wielomiany jednej zmiennej.
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The limits of the inverse transform (LTR-024): a denominator of degree at most 12, a pole at most 6 times and at most 30
/// terms in F(s); above them a Polish message says why, so that no exponential work starts without a bound.
/// </summary>
// Limity transformaty odwrotnej; klasa statyczna.
public static class InverseLimits
{
    /// <summary>The highest degree of the denominator.</summary>
    // Największy stopień mianownika.
    public const int MaxDegree = 12;

    /// <summary>The highest multiplicity of a pole.</summary>
    // Największa krotność bieguna.
    public const int MaxMultiplicity = 6;

    /// <summary>The highest number of terms of the numerator and the denominator together.</summary>
    // Największa liczba składników.
    public const int MaxTerms = 30;

    /// <summary>Null when <paramref name="function"/> is within the limits, otherwise the Polish reason.</summary>
    // Powód przekroczenia limitu albo null.
    public static string? Check(RationalFunction function)
    {
        // Funkcja nie może być null.
        ArgumentNullException.ThrowIfNull(function);
        // Za dużo składników…
        if (function.Numerator.Terms.Count + function.Denominator.Terms.Count > MaxTerms)
        {
            // …komunikat.
            return $"Funkcja F(s) ma więcej niż {MaxTerms} składników w liczniku i mianowniku razem. Uprość ją albo podziel na części.";
        }

        // Stopień mianownika w s.
        int degree = function.Denominator.Degree(Symbol.S);
        // Za wysoki…
        if (degree > MaxDegree)
        {
            // …komunikat.
            return $"Mianownik F(s) ma stopień {degree}, a program rozkłada mianowniki stopnia najwyżej {MaxDegree}. Podziel F(s) na prostsze części.";
        }

        // Krotność tylko bez parametrów…
        if (function.Denominator.Variables.Any(variable => variable != Symbol.S))
        {
            // …z parametrami nie liczymy.
            return null;
        }

        // Największa krotność bieguna…
        int multiplicity = Multiplicity(UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S));
        // …za duża…
        if (multiplicity > MaxMultiplicity)
        {
            // …komunikat.
            return $"Biegun F(s) jest {multiplicity}-krotny, a program liczy bieguny najwyżej {MaxMultiplicity}-krotne (pochodne residuum rosną bardzo szybko).";
        }

        // W granicach.
        return null;
    }

    // Największa krotność pierwiastka: ile razy NWD z pochodną ma jeszcze stopień dodatni.
    private static int Multiplicity(UnivariatePolynomial polynomial)
    {
        // Stała: bez biegunów.
        if (polynomial.Degree < 1)
        {
            // Zero.
            return 0;
        }

        // Krotność co najmniej 1.
        int multiplicity = 1;
        // Bieżący wielomian.
        UnivariatePolynomial current = polynomial;
        // Dopóki ma pierwiastek wielokrotny…
        while (current.Degree > 0)
        {
            // …NWD z pochodną…
            current = UnivariatePolynomial.Gcd(current, current.Derivative());
            // …ma stopień dodatni…
            if (current.Degree > 0)
            {
                // …krotność o jeden większa.
                multiplicity++;
            }
        }

        // Wynik.
        return multiplicity;
    }
}
