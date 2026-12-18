using System.Numerics;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// One entry of the table with its coefficient, where the coefficient, the rate and the frequency may hold parameters:
/// <c>c · tⁿ · e^(pt) · (1 | sin ωt | cos ωt)</c>, e.g. <c>(E/R)·e^(−Rt/L)</c>, <c>A cos ωt</c>. A sine or a cosine may have a power of t (t·sin ωt in resonance).
/// </summary>
public sealed record ParamTimeTerm
{
    /// <summary>Creates a term; <paramref name="power"/> is the power of t, <paramref name="rate"/> is p in <c>e^(pt)</c>, <paramref name="frequency"/> is ω for a sine or a cosine (zero for a plain term).</summary>
    public ParamTimeTerm(RationalFunction coefficient, int power, RationalFunction rate, TimeShape shape = TimeShape.Plain, RationalFunction? frequency = null)
    {
        ArgumentNullException.ThrowIfNull(coefficient);
        ArgumentNullException.ThrowIfNull(rate);
        ArgumentOutOfRangeException.ThrowIfNegative(power);
        frequency ??= RationalFunction.Zero;
        if (shape == TimeShape.Plain ? !frequency.IsZero : frequency.IsZero)
        {
            throw new ArgumentException("A sine or a cosine needs a frequency; a plain term has no frequency.");
        }

        Coefficient = Surds.Reduce(coefficient);
        Power = power;
        Rate = Surds.Reduce(rate);
        Shape = shape;
        Frequency = Surds.Reduce(frequency);
    }

    /// <summary>The factor in front.</summary>
    public RationalFunction Coefficient { get; }

    /// <summary>The power of t.</summary>
    public int Power { get; }

    /// <summary>The p in <c>e^(pt)</c>.</summary>
    public RationalFunction Rate { get; }

    /// <summary>Plain, sine or cosine.</summary>
    public TimeShape Shape { get; }

    /// <summary>ω for a sine or a cosine, zero for a plain term.</summary>
    public RationalFunction Frequency { get; }

    /// <summary>The same function with another coefficient.</summary>
    public ParamTimeTerm WithCoefficient(RationalFunction coefficient) => new(coefficient, Power, Rate, Shape, Frequency);

    /// <summary>The numerator of the transform (the denominator is <see cref="TransformDenominator"/>).</summary>
    /// <remarks>
    /// For a sine or a cosine with tⁿ: ℒ{tⁿe^(pt)e^(iωt)} = n!/(u − iω)ⁿ⁺¹ with u = s − p, so the numerator is
    /// n!·Im or n!·Re of (u + iω)ⁿ⁺¹ over ((s − p)² + ω²)ⁿ⁺¹ (T7–T10, T13, T14).
    /// </remarks>
    public ParamPolynomial TransformNumerator()
    {
        if (Shape == TimeShape.Plain)
        {
            return ParamPolynomial.Constant(Coefficient * Factorial(Power));
        }

        return Surds.Reduce(TrigonometricNumerator());
    }

    private ParamPolynomial TrigonometricNumerator()
    {

        ParamPolynomial u = ParamPolynomial.Linear(Rate);
        int m = Power + 1;
        ParamPolynomial sum = ParamPolynomial.Zero;
        BigInteger binomial = BigInteger.One;
        RationalFunction omegaPower = RationalFunction.One;
        for (int k = 0; k <= m; k++)
        {
            // iᵏ: the real part for even k, the imaginary part for odd k, with the sign (−1)^⌊k/2⌋.
            if ((k % 2 == 1) == (Shape == TimeShape.Sine))
            {
                RationalFunction factor = omegaPower * ParamValue.Of(new BigRational((k / 2) % 2 == 0 ? binomial : -binomial));
                sum += u.Pow(m - k) * factor;
            }

            binomial = binomial * (m - k) / (k + 1);
            omegaPower *= Frequency;
        }

        return sum * (Coefficient * Factorial(Power));
    }

    /// <summary>The denominator of the transform: <c>(s − p)ⁿ⁺¹</c> or <c>((s − p)² + ω²)ⁿ⁺¹</c>.</summary>
    public ParamPolynomial TransformDenominator() => Surds.Reduce(Shape == TimeShape.Plain
        ? ParamPolynomial.Linear(Rate).Pow(Power + 1)
        : (ParamPolynomial.Linear(Rate).Pow(2) + ParamPolynomial.Constant(Surds.Reduce(Frequency * Frequency))).Pow(Power + 1));

    /// <summary>The factor of the denominator of the transform (for the factorization of X(s)).</summary>
    public ParamFactor Factor() => Shape == TimeShape.Plain
        ? ParamFactor.LinearOf(Rate)
        : ParamFactor.QuadraticOf(Rate, Frequency);

    /// <summary>The Laplace transform (table read from time to s), a rational function of s and the parameters.</summary>
    public RationalFunction ToLaplace() => Surds.Reduce(TransformNumerator().ToRational() / TransformDenominator().ToRational());

    // n!
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));
}
