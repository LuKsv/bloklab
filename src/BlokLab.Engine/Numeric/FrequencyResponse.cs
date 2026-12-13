using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// The frequency response <c>G(jω)</c> of a transfer without parameters on a logarithmic grid of <c>ω</c>: the magnitude in decibels
/// (<c>20·log₁₀|G|</c>) and the phase in degrees, continuous (unwrapped). The grid covers the poles and zeros with one decade of margin.
/// The phase is the sum of the angles of the factors, so a pole at the origin gives −90° each and no jump of 360° appears.
/// </summary>
public sealed record FrequencyResponse
{
    /// <summary>Samples per decade of <c>ω</c> unless another number is asked for.</summary>
    public const int DefaultPointsPerDecade = 50;

    private const double Axis = 1e-9;

    private FrequencyResponse(ImmutableArray<double> frequencies, ImmutableArray<double> magnitudeDb, ImmutableArray<double> phaseDegrees, string? message)
    {
        Frequencies = frequencies;
        MagnitudeDb = magnitudeDb;
        PhaseDegrees = phaseDegrees;
        Message = message;
    }

    /// <summary>The angular frequencies in rad/s, increasing (empty when there is a <see cref="Message"/>).</summary>
    public ImmutableArray<double> Frequencies { get; }

    /// <summary>The magnitude in dB at <see cref="Frequencies"/>; NaN where <c>G(jω)</c> is infinite (a pole on the imaginary axis).</summary>
    public ImmutableArray<double> MagnitudeDb { get; }

    /// <summary>The unwrapped phase in degrees at <see cref="Frequencies"/>; NaN where the magnitude is.</summary>
    public ImmutableArray<double> PhaseDegrees { get; }

    /// <summary>A Polish reason why nothing was computed, or null.</summary>
    public string? Message { get; }

    /// <summary>The response on the grid chosen from the poles and zeros.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    public static FrequencyResponse Of(RationalFunction transfer, int pointsPerDecade = DefaultPointsPerDecade)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RequireNumeric(transfer);
        if (transfer.IsZero)
        {
            return Nothing("Transmitancja jest równa zero: charakterystyka częstotliwościowa nie istnieje (moduł to −∞ dB).");
        }

        (double from, double to) = Range(transfer);
        return Of(transfer, from, to, pointsPerDecade);
    }

    /// <summary>The response for <c>ω</c> from <paramref name="from"/> to <paramref name="to"/> (both positive, <c>from &lt; to</c>).</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>, or the range or the number of points is wrong.</exception>
    public static FrequencyResponse Of(RationalFunction transfer, double from, double to, int pointsPerDecade = DefaultPointsPerDecade)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RequireNumeric(transfer);
        if (!(from > 0) || !(to > from) || !double.IsFinite(to))
        {
            throw new ArgumentException("Zakres pulsacji ma być dodatni i rosnący (od < do).", nameof(from));
        }

        if (pointsPerDecade is < 2 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(pointsPerDecade), "Liczba punktów na dekadę: od 2 do 1000.");
        }

        if (transfer.IsZero)
        {
            return Nothing("Transmitancja jest równa zero: charakterystyka częstotliwościowa nie istnieje (moduł to −∞ dB).");
        }

        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        Complex[] zeros = Roots(numerator);
        Complex[] poles = Roots(denominator);
        double gain = (numerator.LeadingCoefficient / denominator.LeadingCoefficient).ToDouble();
        int count = Math.Max(2, (int)Math.Round(Math.Log10(to / from) * pointsPerDecade) + 1);
        double[] omega = new double[count];
        double[] magnitude = new double[count];
        double[] phase = new double[count];
        double scale = ReferenceScale(numerator, denominator);
        for (int i = 0; i < count; i++)
        {
            omega[i] = from * Math.Pow(to / from, (double)i / (count - 1));
            Complex s = new(0, omega[i]);
            Complex top = numerator.Evaluate(s);
            Complex bottom = denominator.Evaluate(s);
            if (bottom.Magnitude < 1e-12 * scale || top.Magnitude < 1e-12 * scale)
            {
                // G(jω) is infinite (a pole on the axis) or zero (a zero on the axis) exactly here.
                magnitude[i] = double.NaN;
                phase[i] = double.NaN;
                continue;
            }

            magnitude[i] = 20 * Math.Log10(top.Magnitude / bottom.Magnitude);
            double angle = gain < 0 ? Math.PI : 0;
            angle += zeros.Sum(zero => Angle(zero, omega[i])) - poles.Sum(pole => Angle(pole, omega[i]));
            phase[i] = angle * 180 / Math.PI;
        }

        return new FrequencyResponse([.. omega], [.. magnitude], [.. phase], null);
    }

    /// <summary>The magnitude in dB of <c>G(jω)</c> at one frequency, or NaN where it is infinite or zero.</summary>
    public static double MagnitudeDbAt(RationalFunction transfer, double omega)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RequireNumeric(transfer);
        Complex value = At(transfer, omega);
        return double.IsFinite(value.Magnitude) && value.Magnitude > 0 ? 20 * Math.Log10(value.Magnitude) : double.NaN;
    }

    /// <summary>The continuous (unwrapped) phase of <c>G(jω)</c> at one frequency in degrees, as in <see cref="PhaseDegrees"/>; it does not depend on the grid.</summary>
    /// <param name="transfer">A transfer without parameters, not zero.</param>
    /// <param name="omega">The frequency in rad/s, positive.</param>
    public static double PhaseDegreesAt(RationalFunction transfer, double omega)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RequireNumeric(transfer);
        if (transfer.IsZero || !(omega > 0))
        {
            throw new ArgumentException("Faza istnieje dla transmitancji różnej od zera i dodatniej pulsacji.", nameof(omega));
        }

        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        double gain = (numerator.LeadingCoefficient / denominator.LeadingCoefficient).ToDouble();
        double angle = gain < 0 ? Math.PI : 0;
        angle += Roots(numerator).Sum(zero => Angle(zero, omega)) - Roots(denominator).Sum(pole => Angle(pole, omega));
        return angle * 180 / Math.PI;
    }

    /// <summary>The value of <c>G(jω)</c> at one frequency (infinite or NaN components when the denominator vanishes).</summary>
    public static Complex At(RationalFunction transfer, double omega)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RequireNumeric(transfer);
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        Complex s = new(0, omega);
        return numerator.Evaluate(s) / denominator.Evaluate(s);
    }

    /// <summary>The range of <c>ω</c> of the default grid: from a decade below the smallest pole or zero to a decade above the largest (0,01 … 100 without any).</summary>
    public static (double From, double To) Range(RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RequireNumeric(transfer);
        double[] magnitudes =
        [
            .. Roots(UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S)).Concat(Roots(UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S)))
                .Select(root => root.Magnitude).Where(m => m > Axis),
        ];
        if (magnitudes.Length == 0)
        {
            return (0.01, 100);
        }

        double low = Math.Floor(Math.Log10(magnitudes.Min())) - 1;
        double high = Math.Ceiling(Math.Log10(magnitudes.Max())) + 1;
        return (Math.Pow(10, low), Math.Pow(10, Math.Max(high, low + 2)));
    }

    // The angle of (jω − root) as ω grows: continuous for a root off the imaginary axis, 90° for a root at the origin.
    private static double Angle(Complex root, double omega) => Math.Atan2(omega - root.Imaginary, -root.Real);

    private static Complex[] Roots(UnivariatePolynomial polynomial) =>
        polynomial.Degree < 1 ? [] : [.. RootFinder.Roots(polynomial).SelectMany(r => Enumerable.Repeat(r.Value, r.Multiplicity))];

    // The size of the coefficients, to tell a vanishing value from a small one.
    private static double ReferenceScale(UnivariatePolynomial numerator, UnivariatePolynomial denominator) =>
        Math.Max(1, numerator.Coefficients.Concat(denominator.Coefficients).Max(c => Math.Abs(c.ToDouble())));

    private static void RequireNumeric(RationalFunction transfer)
    {
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Charakterystykę częstotliwościową liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }
    }

    private static FrequencyResponse Nothing(string message) => new([], [], [], message);
}
