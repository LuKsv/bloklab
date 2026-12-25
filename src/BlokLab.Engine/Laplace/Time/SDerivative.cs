// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>d/ds of a rational function of s whose coefficients may hold parameters and roots: (N′D − ND′)/D².</summary>
// Pochodna funkcji wymiernej po s; klasa statyczna.
internal static class SDerivative
{
    // (N/D)′ = (N′D − ND′)/D².
    public static RationalFunction Of(RationalFunction value)
    {
        // N.
        Polynomial numerator = value.Numerator;
        // D.
        Polynomial denominator = value.Denominator;
        // Licznik.
        RationalFunction top = RationalFunction.FromPolynomial((Derivative(numerator) * denominator) - (numerator * Derivative(denominator)));
        // Wynik uproszczony.
        return Surds.Reduce(top / RationalFunction.FromPolynomial(denominator * denominator));
    }

    // Σ k·cₖ·sᵏ⁻¹ from the coefficients cₖ (highest power first).
    private static Polynomial Derivative(Polynomial polynomial)
    {
        // Współczynniki.
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        // Stopień.
        int degree = coefficients.Count - 1;
        // Wynik.
        Polynomial result = Polynomial.Zero;
        // s.
        Polynomial s = Polynomial.Of(Symbol.S);
        // Dla każdego współczynnika…
        for (int i = 0; i < degree; i++)
        {
            // …potęga…
            int k = degree - i;
            // …k·cₖ·sᵏ⁻¹.
            result += coefficients[i] * new BigRational(k) * s.Pow(k - 1);
        }

        // Wynik.
        return result;
    }
}
