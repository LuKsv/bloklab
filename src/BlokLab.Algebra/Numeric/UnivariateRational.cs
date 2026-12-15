namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A rational function f(s)/g(s) of one variable with exact rational coefficients (LAL-005), made for residues:
/// the value at a point of Q(√d) or a complex point, and the derivative (also higher ones) for multiple poles.
/// </summary>
public sealed class UnivariateRational
{
    /// <summary>Creates f/g.</summary>
    /// <exception cref="ArgumentException">The denominator is zero.</exception>
    public UnivariateRational(UnivariatePolynomial numerator, UnivariatePolynomial denominator)
    {
        ArgumentNullException.ThrowIfNull(numerator);
        ArgumentNullException.ThrowIfNull(denominator);
        if (denominator.IsZero)
        {
            throw new ArgumentException("The denominator must not be zero.", nameof(denominator));
        }

        Numerator = numerator;
        Denominator = denominator;
    }

    /// <summary>The numerator f.</summary>
    public UnivariatePolynomial Numerator { get; }

    /// <summary>The denominator g.</summary>
    public UnivariatePolynomial Denominator { get; }

    /// <summary>The value at <paramref name="x"/>.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="x"/> is a pole (the denominator is zero there).</exception>
    public QuadraticSurd Evaluate(QuadraticSurd x)
    {
        QuadraticSurd denominator = Denominator.Evaluate(x);
        return denominator.IsZero ? throw new DivideByZeroException("The function has a pole at this point.") : Numerator.Evaluate(x) / denominator;
    }

    /// <summary>The value at the complex number <paramref name="x"/>.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="x"/> is a pole.</exception>
    public ExactComplex Evaluate(ExactComplex x)
    {
        ExactComplex denominator = Denominator.Evaluate(x);
        return denominator.IsZero ? throw new DivideByZeroException("The function has a pole at this point.") : Numerator.Evaluate(x) / denominator;
    }

    /// <summary>The quotient rule with all its parts (not reduced), the formula (f/g)′ = (f′g − fg′)/g².</summary>
    public DerivativeStep DerivativeStep()
    {
        UnivariatePolynomial f = Numerator;
        UnivariatePolynomial g = Denominator;
        UnivariatePolynomial fPrime = f.Derivative();
        UnivariatePolynomial gPrime = g.Derivative();
        return new DerivativeStep(f, g, fPrime, gPrime, (fPrime * g) - (f * gPrime), g * g);
    }

    /// <summary>The derivative, reduced by the common factor of the numerator and the denominator.</summary>
    public UnivariateRational Derivative()
    {
        DerivativeStep step = DerivativeStep();
        return new UnivariateRational(step.ResultNumerator, step.ResultDenominator).Reduced();
    }

    /// <summary>The derivative of the given order (0 gives the function itself).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The order is negative.</exception>
    public UnivariateRational Derivative(int order)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        UnivariateRational result = this;
        for (int i = 0; i < order; i++)
        {
            result = result.Derivative();
        }

        return result;
    }

    /// <summary>The same function with the common factor cancelled and a monic denominator.</summary>
    public UnivariateRational Reduced()
    {
        if (Numerator.IsZero)
        {
            return new UnivariateRational(UnivariatePolynomial.Zero, UnivariatePolynomial.FromCoefficients([BigRational.One]));
        }

        UnivariatePolynomial gcd = UnivariatePolynomial.Gcd(Numerator, Denominator);
        UnivariatePolynomial numerator = Numerator.DivideWithRemainder(gcd, out _);
        UnivariatePolynomial denominator = Denominator.DivideWithRemainder(gcd, out _);
        BigRational lead = denominator.LeadingCoefficient;
        return new UnivariateRational(
            UnivariatePolynomial.FromCoefficients(numerator.Coefficients.Select(c => c / lead)),
            denominator.Monic());
    }

    /// <summary>The function as the two coefficient lists (the display code makes the formula); mainly for debugging.</summary>
    public override string ToString() => $"({Numerator})/({Denominator})";
}
