// BigInteger; potem przestrzeń nazw algebry.
using System.Numerics;
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// One entry of the table with its coefficient, where the coefficient, the rate and the frequency may hold parameters:
/// <c>c · tⁿ · e^(pt) · (1 | sin ωt | cos ωt)</c>, e.g. <c>(E/R)·e^(−Rt/L)</c>, <c>A cos ωt</c>. A sine or a cosine may have a power of t (t·sin ωt in resonance).
/// </summary>
// Wyraz w czasie: c·tⁿ·e^(at)·(1, sin ωt albo cos ωt) z parametrami.
public sealed record ParamTimeTerm
{
    /// <summary>Creates a term; <paramref name="power"/> is the power of t, <paramref name="rate"/> is p in <c>e^(pt)</c>, <paramref name="frequency"/> is ω for a sine or a cosine (zero for a plain term).</summary>
    // Konstruktor: sprawdza i upraszcza.
    public ParamTimeTerm(RationalFunction coefficient, int power, RationalFunction rate, TimeShape shape = TimeShape.Plain, RationalFunction? frequency = null)
    {
        // Współczynnik nie null.
        ArgumentNullException.ThrowIfNull(coefficient);
        // Wykładnik e nie null.
        ArgumentNullException.ThrowIfNull(rate);
        // Potęga t nieujemna.
        ArgumentOutOfRangeException.ThrowIfNegative(power);
        // Brak ω to 0.
        frequency ??= RationalFunction.Zero;
        // Sin/cos bez ω albo zwykły z ω…
        if (shape == TimeShape.Plain ? !frequency.IsZero : frequency.IsZero)
        {
            // …błąd.
            throw new ArgumentException("A sine or a cosine needs a frequency; a plain term has no frequency.");
        }

        // Współczynnik.
        Coefficient = Surds.Reduce(coefficient);
        // Potęga t.
        Power = power;
        // Wykładnik e.
        Rate = Surds.Reduce(rate);
        // Kształt.
        Shape = shape;
        // ω.
        Frequency = Surds.Reduce(frequency);
    }

    /// <summary>The factor in front.</summary>
    // Współczynnik.
    public RationalFunction Coefficient { get; }

    /// <summary>The power of t.</summary>
    // Potęga t.
    public int Power { get; }

    /// <summary>The p in <c>e^(pt)</c>.</summary>
    // Wykładnik e.
    public RationalFunction Rate { get; }

    /// <summary>Plain, sine or cosine.</summary>
    // Kształt.
    public TimeShape Shape { get; }

    /// <summary>ω for a sine or a cosine, zero for a plain term.</summary>
    // ω.
    public RationalFunction Frequency { get; }

    /// <summary>The same function with another coefficient.</summary>
    // Ten sam wyraz z innym współczynnikiem.
    public ParamTimeTerm WithCoefficient(RationalFunction coefficient) => new(coefficient, Power, Rate, Shape, Frequency);

    /// <summary>The numerator of the transform (the denominator is <see cref="TransformDenominator"/>).</summary>
    /// <remarks>
    /// For a sine or a cosine with tⁿ: ℒ{tⁿe^(pt)e^(iωt)} = n!/(u − iω)ⁿ⁺¹ with u = s − p, so the numerator is
    /// n!·Im or n!·Re of (u + iω)ⁿ⁺¹ over ((s − p)² + ω²)ⁿ⁺¹ (T7–T10, T13, T14).
    /// </remarks>
    // Licznik transformaty.
    public ParamPolynomial TransformNumerator()
    {
        // Zwykły…
        if (Shape == TimeShape.Plain)
        {
            // …c·n!.
            return ParamPolynomial.Constant(Coefficient * Factorial(Power));
        }

        // Trygonometryczny.
        return Surds.Reduce(TrigonometricNumerator());
    }

    // Licznik dla sin/cos (rozwinięcie dwumianowe).
    private ParamPolynomial TrigonometricNumerator()
    {

        // s − a.
        ParamPolynomial u = ParamPolynomial.Linear(Rate);
        // m.
        int m = Power + 1;
        // Suma.
        ParamPolynomial sum = ParamPolynomial.Zero;
        // Dwumian.
        BigInteger binomial = BigInteger.One;
        // Potęga ω.
        RationalFunction omegaPower = RationalFunction.One;
        // Dla każdego k…
        for (int k = 0; k <= m; k++)
        {
            // iᵏ: the real part for even k, the imaginary part for odd k, with the sign (−1)^⌊k/2⌋.
            if ((k % 2 == 1) == (Shape == TimeShape.Sine))
            {
                // …składnik…
                RationalFunction factor = omegaPower * ParamValue.Of(new BigRational((k / 2) % 2 == 0 ? binomial : -binomial));
                // …dodajemy.
                sum += u.Pow(m - k) * factor;
            }

            // …następny dwumian…
            binomial = binomial * (m - k) / (k + 1);
            // …następna potęga ω.
            omegaPower *= Frequency;
        }

        // Razy c·n!.
        return sum * (Coefficient * Factorial(Power));
    }

    /// <summary>The denominator of the transform: <c>(s − p)ⁿ⁺¹</c> or <c>((s − p)² + ω²)ⁿ⁺¹</c>.</summary>
    // Mianownik transformaty.
    public ParamPolynomial TransformDenominator() => Surds.Reduce(Shape == TimeShape.Plain
        ? ParamPolynomial.Linear(Rate).Pow(Power + 1)
        : (ParamPolynomial.Linear(Rate).Pow(2) + ParamPolynomial.Constant(Surds.Reduce(Frequency * Frequency))).Pow(Power + 1));

    /// <summary>The factor of the denominator of the transform (for the factorization of X(s)).</summary>
    // Czynnik mianownika.
    public ParamFactor Factor() => Shape == TimeShape.Plain
        ? ParamFactor.LinearOf(Rate)
        : ParamFactor.QuadraticOf(Rate, Frequency);

    /// <summary>The Laplace transform (table read from time to s), a rational function of s and the parameters.</summary>
    // Transformata.
    public RationalFunction ToLaplace() => Surds.Reduce(TransformNumerator().ToRational() / TransformDenominator().ToRational());

    // n!
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));
}
