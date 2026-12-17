using System.Numerics;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// One entry of the table with its coefficient, where the coefficient, the rate and the frequency may hold parameters:
/// <c>c · tⁿ · e^(pt) · (1 | sin ωt | cos ωt)</c>, e.g. <c>(E/R)·e^(−Rt/L)</c>, <c>A cos ωt</c>. A sine or a cosine has no power of t.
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
        if (shape == TimeShape.Plain ? !frequency.IsZero : frequency.IsZero || power != 0)
        {
            throw new ArgumentException("A sine or a cosine needs a frequency and no power of t; a plain term has no frequency.");
        }

        Coefficient = coefficient;
        Power = power;
        Rate = rate;
        Shape = shape;
        Frequency = frequency;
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
    public ParamPolynomial TransformNumerator() => Shape switch
    {
        TimeShape.Plain => ParamPolynomial.Constant(Coefficient * Factorial(Power)),
        TimeShape.Sine => ParamPolynomial.Constant(Coefficient * Frequency),
        _ => ParamPolynomial.Linear(Rate) * Coefficient,
    };

    /// <summary>The denominator of the transform: <c>(s − p)ⁿ⁺¹</c> or <c>(s − p)² + ω²</c>.</summary>
    public ParamPolynomial TransformDenominator() => Shape == TimeShape.Plain
        ? ParamPolynomial.Linear(Rate).Pow(Power + 1)
        : ParamPolynomial.Linear(Rate).Pow(2) + ParamPolynomial.Constant(Frequency * Frequency);

    /// <summary>The factor of the denominator of the transform (for the factorization of X(s)).</summary>
    public ParamFactor Factor() => Shape == TimeShape.Plain
        ? ParamFactor.LinearOf(Rate)
        : ParamFactor.QuadraticOf(Rate, Frequency);

    /// <summary>The Laplace transform (table read from time to s), a rational function of s and the parameters.</summary>
    public RationalFunction ToLaplace() => TransformNumerator().ToRational() / TransformDenominator().ToRational();

    // n!
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));
}
