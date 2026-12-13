using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Frequency;

/// <summary>
/// The asymptotic Bode magnitude of a transfer without parameters. The transfer is written as
/// <c>G(s) = K · sᵐ · Π(1 + s/zᵢ) / Π(1 + s/pⱼ)</c> (pairs of complex roots as <c>s²/ωₙ² + 2ζs/ωₙ + 1</c>); then the asymptote is a straight
/// line of slope <c>20·m</c> dB/dec below the first corner, and every corner bends it by 20 dB/dec per first-order factor
/// (up for a zero, down for a pole) and by 40 dB/dec per second-order one.
/// </summary>
public sealed class BodeAsymptotes
{
    private const double Axis = 1e-9;

    private BodeAsymptotes(RationalFunction transfer, BigRational gain, int originPower, ImmutableArray<BodeTerm> terms, ImmutableArray<BodeCorner> corners)
    {
        Transfer = transfer;
        Gain = gain;
        OriginPower = originPower;
        Terms = terms;
        Corners = corners;
    }

    /// <summary>The transfer.</summary>
    public RationalFunction Transfer { get; }

    /// <summary>The gain <c>K</c> of the Bode form: the transfer without <c>sᵐ</c> at <c>s → 0</c> (it may be negative; the magnitude uses <c>|K|</c>).</summary>
    public BigRational Gain { get; }

    /// <summary>The power <c>m</c> of <c>s</c> in front: zeros at the origin minus poles at the origin (−1 for an integrator).</summary>
    public int OriginPower { get; }

    /// <summary>The elementary factors, by corner frequency (zeros before poles at the same frequency).</summary>
    public ImmutableArray<BodeTerm> Terms { get; }

    /// <summary>The corners in increasing order of frequency (equal frequencies are merged).</summary>
    public ImmutableArray<BodeCorner> Corners { get; }

    /// <summary>The slope of the asymptote below the first corner, in units of 20 dB per decade (equal to <see cref="OriginPower"/>).</summary>
    public int InitialSlope => OriginPower;

    /// <summary>The slope above the last corner, in units of 20 dB per decade (the degree of the numerator minus the degree of the denominator).</summary>
    public int FinalSlope => Corners.IsEmpty ? OriginPower : Corners[^1].SlopeAfter;

    /// <summary>The asymptote at <c>ω = 1</c> if no corner were below it: <c>20·log₁₀|K|</c> (the starting height of the first segment at ω = 1).</summary>
    public double GainDb => 20 * Math.Log10(Math.Abs(Gain.ToDouble()));

    /// <summary>Builds the Bode form of a transfer.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    public static BodeAsymptotes Of(RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Charakterystyki asymptotyczne liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        if (transfer.IsZero)
        {
            throw new ArgumentException("Transmitancja równa zero nie ma charakterystyki asymptotycznej.", nameof(transfer));
        }

        (UnivariatePolynomial numerator, int zerosAtOrigin) = WithoutOrigin(UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S));
        (UnivariatePolynomial denominator, int polesAtOrigin) = WithoutOrigin(UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S));
        BigRational gain = LowestCoefficient(numerator) / LowestCoefficient(denominator);
        List<BodeTerm> terms = [.. Factors(numerator, inNumerator: true), .. Factors(denominator, inNumerator: false)];
        terms.Sort((a, b) =>
        {
            int byFrequency = a.Frequency.CompareTo(b.Frequency);
            return byFrequency != 0 ? byFrequency : b.InNumerator.CompareTo(a.InNumerator);
        });
        int origin = zerosAtOrigin - polesAtOrigin;
        double baseDb = 20 * Math.Log10(Math.Abs(gain.ToDouble()));
        List<BodeCorner> corners = [];
        int slope = origin;
        int index = 0;
        while (index < terms.Count)
        {
            double frequency = terms[index].Frequency;
            List<BodeTerm> here = [];
            while (index < terms.Count && Same(terms[index].Frequency, frequency))
            {
                here.Add(terms[index++]);
            }

            // The asymptote at this corner: the starting line plus the bends of the corners below.
            double value = baseDb + (20 * origin * Math.Log10(frequency)) + corners.Sum(corner => 20 * (corner.SlopeAfter - corner.SlopeBefore) * Math.Log10(frequency / corner.Frequency));
            int after = slope + here.Sum(term => term.SlopeChange);
            corners.Add(new BodeCorner(frequency, [.. here], slope, after, value));
            slope = after;
        }

        return new BodeAsymptotes(transfer, gain, origin, [.. terms], [.. corners]);
    }

    /// <summary>The value of the asymptote at <paramref name="omega"/> in dB.</summary>
    /// <param name="omega">The frequency in rad/s, positive.</param>
    public double MagnitudeDbAt(double omega)
    {
        if (!(omega > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(omega), "Pulsacja ma być dodatnia.");
        }

        double value = GainDb + (20 * OriginPower * Math.Log10(omega));
        foreach (BodeCorner corner in Corners.TakeWhile(corner => corner.Frequency < omega))
        {
            value += 20 * (corner.SlopeAfter - corner.SlopeBefore) * Math.Log10(omega / corner.Frequency);
        }

        return value;
    }

    /// <summary>Whether two corner frequencies are the same up to rounding of the root finder.</summary>
    private static bool Same(double a, double b) => Math.Abs(a - b) <= 1e-7 * Math.Max(a, b);

    // The polynomial divided by the highest power of s that divides it, and that power.
    private static (UnivariatePolynomial Reduced, int Power) WithoutOrigin(UnivariatePolynomial polynomial)
    {
        // Coefficients are listed from the highest power; trailing zeros are the factors s.
        int power = 0;
        for (int i = polynomial.Coefficients.Length - 1; i >= 0 && polynomial.Coefficients[i].IsZero; i--)
        {
            power++;
        }

        return (UnivariatePolynomial.FromCoefficients(polynomial.Coefficients.Take(polynomial.Coefficients.Length - power)), power);
    }

    private static BigRational LowestCoefficient(UnivariatePolynomial polynomial) => polynomial.Coefficients[^1];

    // First-order terms from the real roots and second-order terms from the pairs of complex ones.
    private static IEnumerable<BodeTerm> Factors(UnivariatePolynomial polynomial, bool inNumerator)
    {
        if (polynomial.Degree < 1)
        {
            yield break;
        }

        foreach (PolynomialRoot root in RootFinder.Roots(polynomial))
        {
            double scale = Math.Max(1, root.Value.Magnitude);
            if (Math.Abs(root.Value.Imaginary) <= 1e-9 * scale)
            {
                double real = root.Value.Real;
                yield return new BodeTerm(BodeTermKind.FirstOrder, Math.Abs(real), inNumerator, root.Multiplicity, null, real > 0);
            }
            else if (root.Value.Imaginary > 0)
            {
                // One term per pair: the root with a positive imaginary part stands for both.
                double natural = root.Value.Magnitude;
                yield return new BodeTerm(BodeTermKind.SecondOrder, natural, inNumerator, root.Multiplicity, -root.Value.Real / natural, root.Value.Real > 0);
            }
        }
    }
}
