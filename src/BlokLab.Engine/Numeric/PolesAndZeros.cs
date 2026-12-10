using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// Poles (roots of the denominator) and zeros (roots of the numerator) of a reduced transfer, with multiplicities,
/// and a warning for every factor that cancelled while the result was reduced (docs/MATH.md §11).
/// </summary>
public sealed record PolesAndZeros
{
    private PolesAndZeros(ImmutableArray<PolynomialRoot> poles, ImmutableArray<PolynomialRoot> zeros, ImmutableArray<PolynomialRoot> cancelled)
    {
        Poles = poles;
        Zeros = zeros;
        Cancelled = cancelled;
    }

    /// <summary>The poles, sorted by real and then imaginary part.</summary>
    public ImmutableArray<PolynomialRoot> Poles { get; }

    /// <summary>The zeros, sorted by real and then imaginary part.</summary>
    public ImmutableArray<PolynomialRoot> Zeros { get; }

    /// <summary>Roots of the common factor that was cancelled (empty when nothing cancelled).</summary>
    public ImmutableArray<PolynomialRoot> Cancelled { get; }

    /// <summary>The poles as text, e.g. <c>−1 ± 2j</c>.</summary>
    public ImmutableArray<string> PoleTexts => RootText.Format(Poles);

    /// <summary>The poles as text with exact fractions written as <paramref name="numbers"/> says.</summary>
    public ImmutableArray<string> PoleTextsIn(NumberFormat numbers) => RootText.Format(Poles, numbers);

    /// <summary>The zeros as text in the given number format.</summary>
    public ImmutableArray<string> ZeroTextsIn(NumberFormat numbers) => RootText.Format(Zeros, numbers);

    /// <summary>The zeros as text.</summary>
    public ImmutableArray<string> ZeroTexts => RootText.Format(Zeros);

    /// <summary>Polish warnings about cancelled factors; the strongest (unstable pole cancelled) first.</summary>
    public ImmutableArray<string> Warnings
    {
        get
        {
            List<(int Rank, string Text)> warnings = [];
            for (int i = 0; i < Cancelled.Length; i++)
            {
                PolynomialRoot root = Cancelled[i];
                string text = RootText.Format([root])[0];
                double re = root.Value.Real;
                if (re > 1e-9)
                {
                    warnings.Add((0, $"Skrócono czynnik z niestabilnym biegunem {text}: w wyniku go nie widać, ale układ jest wewnętrznie niestabilny."));
                }
                else if (re >= -1e-9)
                {
                    warnings.Add((1, $"Skrócono czynnik z biegunem {text} na granicy stabilności: w wyniku go nie widać."));
                }
                else
                {
                    warnings.Add((2, $"Skrócono czynnik z biegunem {text}: bieguna nie ma w wyniku, bo skrócił się z zerem."));
                }
            }

            return [.. warnings.OrderBy(w => w.Rank).Select(w => w.Text)];
        }
    }

    /// <summary>
    /// Poles and zeros of a transfer in <c>s</c> only. <paramref name="cancelled"/> is the common factor removed when
    /// it was reduced (or null).
    /// </summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    public static PolesAndZeros Of(RationalFunction transfer, UnivariatePolynomial? cancelled = null)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Bieguny i zera wyznaczamy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        ImmutableArray<PolynomialRoot> cancelledRoots = cancelled is { IsZero: false, Degree: > 0 } ? RootFinder.Roots(cancelled) : [];
        if (transfer.IsZero)
        {
            return new PolesAndZeros([], [], cancelledRoots);
        }

        return new PolesAndZeros(
            RootFinder.Roots(UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S)),
            RootFinder.Roots(UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S)),
            cancelledRoots);
    }
}
