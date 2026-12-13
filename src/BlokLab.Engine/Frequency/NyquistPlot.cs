using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Frequency;

/// <summary>
/// The Nyquist plot of an open loop <c>G</c> without parameters and the Nyquist criterion for the unity-feedback loop:
/// the number of clockwise encirclements <c>N</c> of the point −1 by <c>G(s)</c> along the contour (the imaginary axis from −j∞ to +j∞,
/// closed on the right; poles on the axis are bypassed by small semicircles into the right half-plane), the number <c>P</c> of open-loop poles
/// in the right half-plane, and <c>Z = N + P</c>, the number of closed-loop poles there. The loop is stable when <c>Z = 0</c>.
/// </summary>
public sealed record NyquistPlot
{
    private const int PointsPerDecade = 120;

    private NyquistPlot(ImmutableArray<double> frequencies, ImmutableArray<Complex> curve, int encirclements, int openLoopRightPoles, bool onCriticalPoint, string? message)
    {
        Frequencies = frequencies;
        Curve = curve;
        ClockwiseEncirclements = encirclements;
        OpenLoopRightPoles = openLoopRightPoles;
        PassesThroughMinusOne = onCriticalPoint;
        Message = message;
    }

    /// <summary>The frequencies ω &gt; 0 of the drawn branch (the branch for ω &lt; 0 is its mirror image in the real axis).</summary>
    public ImmutableArray<double> Frequencies { get; }

    /// <summary>The values <c>G(jω)</c> at <see cref="Frequencies"/> (NaN where G is infinite).</summary>
    public ImmutableArray<Complex> Curve { get; }

    /// <summary>The number N of clockwise encirclements of −1 (negative: counterclockwise).</summary>
    public int ClockwiseEncirclements { get; }

    /// <summary>The number P of poles of G in the open right half-plane.</summary>
    public int OpenLoopRightPoles { get; }

    /// <summary>The number Z = N + P of closed-loop poles in the right half-plane (valid unless <see cref="PassesThroughMinusOne"/>).</summary>
    public int ClosedLoopRightPoles => ClockwiseEncirclements + OpenLoopRightPoles;

    /// <summary>Whether the curve passes through −1 (the loop is on the stability limit and the criterion gives no count).</summary>
    public bool PassesThroughMinusOne { get; }

    /// <summary>Whether the closed loop is asymptotically stable by the criterion (Z = 0 and the curve does not touch −1).</summary>
    public bool IsStable => Message is null && !PassesThroughMinusOne && ClosedLoopRightPoles == 0;

    /// <summary>A Polish reason why nothing was computed (an improper transfer), or null.</summary>
    public string? Message { get; }

    /// <summary>Draws the curve and counts the encirclements.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    public static NyquistPlot Of(RationalFunction openLoop)
    {
        ArgumentNullException.ThrowIfNull(openLoop);
        if (openLoop.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Wykres Nyquista rysujemy tylko dla transmitancji bez parametrów.", nameof(openLoop));
        }

        if (openLoop.IsZero)
        {
            throw new ArgumentException("Transmitancja równa zero nie ma wykresu Nyquista.", nameof(openLoop));
        }

        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(openLoop.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(openLoop.Denominator, Symbol.S);
        if (numerator.Degree > denominator.Degree)
        {
            return new NyquistPlot([], [], 0, 0, false, "Transmitancja jest niewłaściwa (stopień licznika większy od stopnia mianownika): wykres Nyquista nie zamyka się na nieskończoności.");
        }

        Complex[] poles = denominator.Degree < 1 ? [] : [.. RootFinder.Roots(denominator).SelectMany(r => Enumerable.Repeat(r.Value, r.Multiplicity))];
        int rightPoles = poles.Count(p => p.Real > 1e-9 * Math.Max(1, p.Magnitude));
        double[] axisPoles = [.. poles.Where(p => Math.Abs(p.Real) <= 1e-9 * Math.Max(1, p.Magnitude)).Select(p => p.Imaginary)];

        (double low, double high) = FrequencyResponse.Range(openLoop);
        low /= 100;
        high *= 100;
        double[] positive = Grid(low, high);
        Complex[] curve = [.. positive.Select(w => Value(numerator, denominator, new Complex(0, w)))];

        (int turns, bool onPoint) = Winding(numerator, denominator, positive, axisPoles);
        return new NyquistPlot([.. positive], [.. curve], -turns, rightPoles, onPoint, null);
    }

    private static double[] Grid(double low, double high)
    {
        int count = (int)Math.Ceiling(Math.Log10(high / low) * PointsPerDecade) + 1;
        return [.. Enumerable.Range(0, count).Select(i => low * Math.Pow(high / low, (double)i / (count - 1)))];
    }

    private static Complex Value(UnivariatePolynomial numerator, UnivariatePolynomial denominator, Complex s) =>
        numerator.Evaluate(s) / denominator.Evaluate(s);

    // The smallest distance of G(jω) from −1 for ω > 0, refined around the closest grid point (the curve may pass between two samples).
    private static double ClosestApproach(UnivariatePolynomial numerator, UnivariatePolynomial denominator, double[] positive)
    {
        double Distance(double w) => (Value(numerator, denominator, new Complex(0, w)) + 1).Magnitude;
        int best = 0;
        for (int i = 1; i < positive.Length; i++)
        {
            if (Distance(positive[i]) < Distance(positive[best]))
            {
                best = i;
            }
        }

        double low = Math.Log(positive[Math.Max(0, best - 1)]);
        double high = Math.Log(positive[Math.Min(positive.Length - 1, best + 1)]);
        for (int step = 0; step < 100; step++)
        {
            double a = low + ((high - low) / 3);
            double b = high - ((high - low) / 3);
            if (Distance(Math.Exp(a)) < Distance(Math.Exp(b)))
            {
                high = b;
            }
            else
            {
                low = a;
            }
        }

        return Distance(Math.Exp((low + high) / 2));
    }

    // The counterclockwise turns of G(s) + 1 around 0 along the whole contour, and whether the curve comes very close to 0.
    private static (int Turns, bool OnPoint) Winding(UnivariatePolynomial numerator, UnivariatePolynomial denominator, double[] positive, double[] axisPoles)
    {
        List<Complex> path = [];
        double[] centres = [.. axisPoles.Concat([0.0]).Distinct()];
        double[] all = [.. positive.Reverse().Select(w => -w).Concat(positive).Concat(centres).Order()];
        double radius = 1e-4;
        int i = 0;
        // The point of the contour at the frequency w, or semicircles into the right half-plane around the poles on the axis.
        void Add(Complex s) => path.Add(Value(numerator, denominator, s));
        while (i < all.Length)
        {
            double w = all[i];
            double? pole = centres.Where(p => Math.Abs(w - p) < Math.Max(radius, 0.03 * Math.Abs(p))).Cast<double?>().FirstOrDefault();
            if (pole is null)
            {
                Add(new Complex(0, w));
                i++;
                continue;
            }

            // Approach: points closing in on the pole, the semicircle (θ from −90° to 90°), then points leaving it.
            double p = pole.Value;
            double reach = Math.Max(radius, 0.03 * Math.Abs(p));
            for (int k = 8; k >= 0; k--)
            {
                Add(new Complex(0, p - radius - (radius * Math.Pow(2, k) * (reach / radius) / 256)));
            }

            for (int step = 0; step <= 120; step++)
            {
                double theta = (-Math.PI / 2) + (Math.PI * step / 120);
                Add(new Complex(radius * Math.Cos(theta), p + (radius * Math.Sin(theta))));
            }

            for (int k = 0; k <= 8; k++)
            {
                Add(new Complex(0, p + radius + (radius * Math.Pow(2, k) * (reach / radius) / 256)));
            }

            while (i < all.Length && all[i] < p + reach)
            {
                i++;
            }
        }

        double total = 0;
        double nearest = double.PositiveInfinity;
        Complex previous = path[0] + 1;
        foreach (Complex point in path.Skip(1))
        {
            Complex current = point + 1;
            nearest = Math.Min(nearest, current.Magnitude);
            total += Math.Atan2((previous.Real * current.Imaginary) - (previous.Imaginary * current.Real), (previous.Real * current.Real) + (previous.Imaginary * current.Imaginary));
            previous = current;
        }

        return ((int)Math.Round(total / (2 * Math.PI)), nearest < 1e-4 || ClosestApproach(numerator, denominator, positive) < 1e-6);
    }
}
