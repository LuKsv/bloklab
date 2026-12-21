using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>d/ds of a rational function of s whose coefficients may hold parameters and roots: (N′D − ND′)/D².</summary>
internal static class SDerivative
{
    public static RationalFunction Of(RationalFunction value)
    {
        Polynomial numerator = value.Numerator;
        Polynomial denominator = value.Denominator;
        RationalFunction top = RationalFunction.FromPolynomial((Derivative(numerator) * denominator) - (numerator * Derivative(denominator)));
        return Surds.Reduce(top / RationalFunction.FromPolynomial(denominator * denominator));
    }

    // Σ k·cₖ·sᵏ⁻¹ from the coefficients cₖ (highest power first).
    private static Polynomial Derivative(Polynomial polynomial)
    {
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        int degree = coefficients.Count - 1;
        Polynomial result = Polynomial.Zero;
        Polynomial s = Polynomial.Of(Symbol.S);
        for (int i = 0; i < degree; i++)
        {
            int k = degree - i;
            result += coefficients[i] * new BigRational(k) * s.Pow(k - 1);
        }

        return result;
    }
}
