// BigInteger; potem przestrzenie nazw algebry.
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>
/// One entry of the inverse Laplace table with its coefficient: <c>c · t^n · e^(pt) · (sin ωt | cos ωt)</c>.
/// A sine or a cosine has no power of t (only <c>n = 0</c> is in the table).
/// </summary>
// Wyraz liczbowy c·tⁿ·e^(at)·(1, sin, cos).
public sealed record TimeTerm
{
    /// <summary>Creates a term; <paramref name="power"/> is the power of t, <paramref name="rate"/> is p in <c>e^(pt)</c>, <paramref name="frequency"/> is ω (positive) for a sine or a cosine.</summary>
    // Konstruktor: sprawdza.
    public TimeTerm(BigRational coefficient, int power, BigRational rate, TimeShape shape = TimeShape.Plain, BigRational frequency = default)
    {
        // Potęga nieujemna.
        ArgumentOutOfRangeException.ThrowIfNegative(power);
        // Zły kształt…
        if (shape == TimeShape.Plain ? !frequency.IsZero : frequency.Sign <= 0 || power != 0)
        {
            // …błąd.
            throw new ArgumentException("A sine or a cosine needs a positive frequency and no power of t; a plain term has no frequency.");
        }

        // Współczynnik.
        Coefficient = coefficient;
        // Potęga.
        Power = power;
        // Wykładnik.
        Rate = rate;
        // Kształt.
        Shape = shape;
        // ω.
        Frequency = frequency;
    }

    /// <summary>The factor in front.</summary>
    // Współczynnik.
    public BigRational Coefficient { get; }

    /// <summary>The power of t.</summary>
    // Potęga t.
    public int Power { get; }

    /// <summary>The number p in <c>e^(pt)</c> (negative for a decaying term).</summary>
    // Wykładnik e.
    public BigRational Rate { get; }

    /// <summary>Plain, sine or cosine.</summary>
    // Kształt.
    public TimeShape Shape { get; }

    /// <summary>The angular frequency ω, zero for a plain term.</summary>
    // ω.
    public BigRational Frequency { get; }

    /// <summary>The Laplace transform of this term (the table read from time to s).</summary>
    // Transformata.
    public RationalFunction ToLaplace()
    {
        // s − a.
        UnivariatePolynomial shift = UnivariatePolynomial.FromCoefficients([BigRational.One, -Rate]);
        // Licznik.
        UnivariatePolynomial numerator;
        // Mianownik.
        UnivariatePolynomial denominator;
        // Według kształtu…
        switch (Shape)
        {
            // …zwykły…
            case TimeShape.Plain:
                // …c·n!…
                numerator = UnivariatePolynomial.FromCoefficients([Coefficient * Factorial(Power)]);
                // …(s − a)ⁿ⁺¹…
                denominator = shift.Pow(Power + 1);
                // …dalej.
                break;
            // …sin…
            case TimeShape.Sine:
                // …c·ω…
                numerator = UnivariatePolynomial.FromCoefficients([Coefficient * Frequency]);
                // …(s − a)² + ω²…
                denominator = (shift * shift) - UnivariatePolynomial.FromCoefficients([-(Frequency * Frequency)]);
                // …dalej.
                break;
            // …cos…
            default:
                // …c(s − a)…
                numerator = shift * Coefficient;
                // …(s − a)² + ω²…
                denominator = (shift * shift) - UnivariatePolynomial.FromCoefficients([-(Frequency * Frequency)]);
                // …dalej.
                break;
        }

        // Funkcja wymierna.
        return new RationalFunction(numerator.ToPolynomial(Symbol.S), denominator.ToPolynomial(Symbol.S));
    }

    /// <summary>The term as a display tree in the variable t (the sign is not included: see <see cref="TimeFunction"/>).</summary>
    // Wzór.
    public MathNode ToMathNode()
    {
        // t.
        MathNode time = new MathNode.Symbol("t");
        // Czynniki.
        List<MathNode> factors = [];
        // Współczynnik nie 1…
        if (Coefficient.Abs() != BigRational.One)
        {
            // …dodajemy.
            factors.Add(new MathNode.Number(Coefficient.Abs()));
        }

        // Potęga t…
        if (Power > 0)
        {
            // …t albo tⁿ.
            factors.Add(Power == 1 ? time : new MathNode.Power(time, new MathNode.Number(Power)));
        }

        // Wykładnik…
        if (!Rate.IsZero)
        {
            // …at…
            MathNode exponent = Rate.Abs() == BigRational.One ? time : MathNode.ProductOf(new MathNode.Number(Rate.Abs()), time);
            // …e^(±at).
            factors.Add(new MathNode.Power(new MathNode.Symbol("e"), Rate.Sign < 0 ? MathNode.Negate(exponent) : exponent));
        }

        // Fala…
        if (Shape != TimeShape.Plain)
        {
            // …ωt…
            MathNode angle = Frequency == BigRational.One ? time : MathNode.ProductOf(new MathNode.Number(Frequency), time);
            // …sin albo cos.
            factors.Add(MathNode.RowOf(new MathNode.Text(Shape == TimeShape.Sine ? "sin" : "cos"), new MathNode.Group(angle)));
        }

        // Postać…
        return factors.Count switch
        {
            // …1…
            0 => new MathNode.Number(BigRational.One),
            // …jeden…
            1 => factors[0],
            // …iloczyn.
            _ => MathNode.ProductOf(factors),
        };
    }

    // n!.
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));
}
