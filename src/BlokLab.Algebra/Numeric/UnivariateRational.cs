// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A rational function f(s)/g(s) of one variable with exact rational coefficients (LAL-005), made for residues:
/// the value at a point of Q(√d) or a complex point, and the derivative (also higher ones) for multiple poles.
/// </summary>
// Funkcja wymierna f(s)/g(s) jednej zmiennej o współczynnikach wymiernych (do residuów).
public sealed class UnivariateRational
{
    /// <summary>Creates f/g.</summary>
    /// <exception cref="ArgumentException">The denominator is zero.</exception>
    // Konstruktor f/g.
    public UnivariateRational(UnivariatePolynomial numerator, UnivariatePolynomial denominator)
    {
        // Licznik nie może być null.
        ArgumentNullException.ThrowIfNull(numerator);
        // Mianownik nie może być null.
        ArgumentNullException.ThrowIfNull(denominator);
        // Mianownik zerowy…
        if (denominator.IsZero)
        {
            // …to błąd.
            throw new ArgumentException("The denominator must not be zero.", nameof(denominator));
        }

        // Zapamiętujemy licznik.
        Numerator = numerator;
        // Zapamiętujemy mianownik.
        Denominator = denominator;
    }

    /// <summary>The numerator f.</summary>
    // Licznik f.
    public UnivariatePolynomial Numerator { get; }

    /// <summary>The denominator g.</summary>
    // Mianownik g.
    public UnivariatePolynomial Denominator { get; }

    /// <summary>The value at <paramref name="x"/>.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="x"/> is a pole (the denominator is zero there).</exception>
    // Wartość w punkcie z pierwiastkiem kwadratowym.
    public QuadraticSurd Evaluate(QuadraticSurd x)
    {
        // Mianownik w punkcie.
        QuadraticSurd denominator = Denominator.Evaluate(x);
        // Zero w mianowniku to biegun (błąd), inaczej licznik / mianownik.
        return denominator.IsZero ? throw new DivideByZeroException("The function has a pole at this point.") : Numerator.Evaluate(x) / denominator;
    }

    /// <summary>The value at the complex number <paramref name="x"/>.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="x"/> is a pole.</exception>
    // Wartość w punkcie zespolonym.
    public ExactComplex Evaluate(ExactComplex x)
    {
        // Mianownik w punkcie.
        ExactComplex denominator = Denominator.Evaluate(x);
        // Biegun to błąd, inaczej iloraz.
        return denominator.IsZero ? throw new DivideByZeroException("The function has a pole at this point.") : Numerator.Evaluate(x) / denominator;
    }

    /// <summary>The quotient rule with all its parts (not reduced), the formula (f/g)′ = (f′g − fg′)/g².</summary>
    // Wzór na pochodną ilorazu ze wszystkimi częściami (bez skracania).
    public DerivativeStep DerivativeStep()
    {
        // f.
        UnivariatePolynomial f = Numerator;
        // g.
        UnivariatePolynomial g = Denominator;
        // f′.
        UnivariatePolynomial fPrime = f.Derivative();
        // g′.
        UnivariatePolynomial gPrime = g.Derivative();
        // Licznik f′g − fg′ i mianownik g².
        return new DerivativeStep(f, g, fPrime, gPrime, (fPrime * g) - (f * gPrime), g * g);
    }

    /// <summary>The derivative, reduced by the common factor of the numerator and the denominator.</summary>
    // Pochodna po skróceniu.
    public UnivariateRational Derivative()
    {
        // Części wzoru.
        DerivativeStep step = DerivativeStep();
        // Skracamy wynik.
        return new UnivariateRational(step.ResultNumerator, step.ResultDenominator).Reduced();
    }

    /// <summary>The derivative of the given order (0 gives the function itself).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The order is negative.</exception>
    // Pochodna danego rzędu.
    public UnivariateRational Derivative(int order)
    {
        // Rząd nie może być ujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        // Zaczynamy od samej funkcji.
        UnivariateRational result = this;
        // Różniczkujemy tyle razy, ile wynosi rząd…
        for (int i = 0; i < order; i++)
        {
            // …kolejna pochodna.
            result = result.Derivative();
        }

        // Wynik.
        return result;
    }

    /// <summary>The same function with the common factor cancelled and a monic denominator.</summary>
    // Ta sama funkcja po skróceniu, z unormowanym mianownikiem.
    public UnivariateRational Reduced()
    {
        // Licznik zerowy…
        if (Numerator.IsZero)
        {
            // …to 0/1.
            return new UnivariateRational(UnivariatePolynomial.Zero, UnivariatePolynomial.FromCoefficients([BigRational.One]));
        }

        // NWD licznika i mianownika.
        UnivariatePolynomial gcd = UnivariatePolynomial.Gcd(Numerator, Denominator);
        // Licznik podzielony przez NWD.
        UnivariatePolynomial numerator = Numerator.DivideWithRemainder(gcd, out _);
        // Mianownik podzielony przez NWD.
        UnivariatePolynomial denominator = Denominator.DivideWithRemainder(gcd, out _);
        // Współczynnik wiodący mianownika.
        BigRational lead = denominator.LeadingCoefficient;
        // Dzielimy oba przez niego (mianownik zaczyna się od 1).
        return new UnivariateRational(
            UnivariatePolynomial.FromCoefficients(numerator.Coefficients.Select(c => c / lead)),
            denominator.Monic());
    }

    /// <summary>The function as the two coefficient lists (the display code makes the formula); mainly for debugging.</summary>
    // Tekst do debugowania: (licznik)/(mianownik).
    public override string ToString() => $"({Numerator})/({Denominator})";
}
