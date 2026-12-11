using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace;

/// <summary>
/// One entry of the inverse Laplace table with its coefficient: <c>c · t^n · e^(pt) · (sin ωt | cos ωt)</c>.
/// A sine or a cosine has no power of t (only <c>n = 0</c> is in the table).
/// </summary>
public sealed record TimeTerm
{
    /// <summary>Creates a term; <paramref name="power"/> is the power of t, <paramref name="rate"/> is p in <c>e^(pt)</c>, <paramref name="frequency"/> is ω (positive) for a sine or a cosine.</summary>
    public TimeTerm(BigRational coefficient, int power, BigRational rate, TimeShape shape = TimeShape.Plain, BigRational frequency = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(power);
        if (shape == TimeShape.Plain ? !frequency.IsZero : frequency.Sign <= 0 || power != 0)
        {
            throw new ArgumentException("A sine or a cosine needs a positive frequency and no power of t; a plain term has no frequency.");
        }

        Coefficient = coefficient;
        Power = power;
        Rate = rate;
        Shape = shape;
        Frequency = frequency;
    }

    /// <summary>The factor in front.</summary>
    public BigRational Coefficient { get; }

    /// <summary>The power of t.</summary>
    public int Power { get; }

    /// <summary>The number p in <c>e^(pt)</c> (negative for a decaying term).</summary>
    public BigRational Rate { get; }

    /// <summary>Plain, sine or cosine.</summary>
    public TimeShape Shape { get; }

    /// <summary>The angular frequency ω, zero for a plain term.</summary>
    public BigRational Frequency { get; }

    /// <summary>The Laplace transform of this term (the table read from time to s).</summary>
    public RationalFunction ToLaplace()
    {
        UnivariatePolynomial shift = UnivariatePolynomial.FromCoefficients([BigRational.One, -Rate]);
        UnivariatePolynomial numerator;
        UnivariatePolynomial denominator;
        switch (Shape)
        {
            case TimeShape.Plain:
                numerator = UnivariatePolynomial.FromCoefficients([Coefficient * Factorial(Power)]);
                denominator = shift.Pow(Power + 1);
                break;
            case TimeShape.Sine:
                numerator = UnivariatePolynomial.FromCoefficients([Coefficient * Frequency]);
                denominator = (shift * shift) - UnivariatePolynomial.FromCoefficients([-(Frequency * Frequency)]);
                break;
            default:
                numerator = shift * Coefficient;
                denominator = (shift * shift) - UnivariatePolynomial.FromCoefficients([-(Frequency * Frequency)]);
                break;
        }

        return new RationalFunction(numerator.ToPolynomial(Symbol.S), denominator.ToPolynomial(Symbol.S));
    }

    /// <summary>The term as a display tree in the variable t (the sign is not included: see <see cref="TimeFunction"/>).</summary>
    public MathNode ToMathNode()
    {
        MathNode time = new MathNode.Symbol("t");
        List<MathNode> factors = [];
        if (Coefficient.Abs() != BigRational.One)
        {
            factors.Add(new MathNode.Number(Coefficient.Abs()));
        }

        if (Power > 0)
        {
            factors.Add(Power == 1 ? time : new MathNode.Power(time, new MathNode.Number(Power)));
        }

        if (!Rate.IsZero)
        {
            MathNode exponent = Rate.Abs() == BigRational.One ? time : MathNode.ProductOf(new MathNode.Number(Rate.Abs()), time);
            factors.Add(new MathNode.Power(new MathNode.Symbol("e"), Rate.Sign < 0 ? MathNode.Negate(exponent) : exponent));
        }

        if (Shape != TimeShape.Plain)
        {
            MathNode angle = Frequency == BigRational.One ? time : MathNode.ProductOf(new MathNode.Number(Frequency), time);
            factors.Add(MathNode.RowOf(new MathNode.Text(Shape == TimeShape.Sine ? "sin" : "cos"), new MathNode.Group(angle)));
        }

        return factors.Count switch
        {
            0 => new MathNode.Number(BigRational.One),
            1 => factors[0],
            _ => MathNode.ProductOf(factors),
        };
    }

    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));
}
