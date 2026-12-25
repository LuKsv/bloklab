// Biblioteki: niezmienne tablice, funkcje wymierne, wzory i pierwiastki.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// Poles (roots of the denominator) and zeros (roots of the numerator) of a reduced transfer, with multiplicities,
/// and a warning for every factor that cancelled while the result was reduced (docs/MATH.md §11).
/// </summary>
// Bieguny i zera transmitancji oraz bieguny skrócone przy upraszczaniu.
public sealed record PolesAndZeros
{
    // Konstruktor prywatny: obiekty tylko z metody Of.
    private PolesAndZeros(ImmutableArray<PolynomialRoot> poles, ImmutableArray<PolynomialRoot> zeros, ImmutableArray<PolynomialRoot> cancelled)
    {
        // Zapamiętujemy bieguny.
        Poles = poles;
        // Zapamiętujemy zera.
        Zeros = zeros;
        // Zapamiętujemy skrócone bieguny.
        Cancelled = cancelled;
    }

    /// <summary>The poles, sorted by real and then imaginary part.</summary>
    // Bieguny (pierwiastki mianownika).
    public ImmutableArray<PolynomialRoot> Poles { get; }

    /// <summary>The zeros, sorted by real and then imaginary part.</summary>
    // Zera (pierwiastki licznika).
    public ImmutableArray<PolynomialRoot> Zeros { get; }

    /// <summary>Roots of the common factor that was cancelled (empty when nothing cancelled).</summary>
    // Bieguny skrócone z zerami.
    public ImmutableArray<PolynomialRoot> Cancelled { get; }

    /// <summary>The poles as text, e.g. <c>−1 ± 2j</c>.</summary>
    // Bieguny jako teksty.
    public ImmutableArray<string> PoleTexts => RootText.Format(Poles);

    /// <summary>The poles as text with exact fractions written as <paramref name="numbers"/> says.</summary>
    // Bieguny jako teksty w wybranym zapisie liczb.
    public ImmutableArray<string> PoleTextsIn(NumberFormat numbers) => RootText.Format(Poles, numbers);

    /// <summary>The zeros as text in the given number format.</summary>
    // Zera jako teksty w wybranym zapisie liczb.
    public ImmutableArray<string> ZeroTextsIn(NumberFormat numbers) => RootText.Format(Zeros, numbers);

    /// <summary>The zeros as text.</summary>
    // Zera jako teksty.
    public ImmutableArray<string> ZeroTexts => RootText.Format(Zeros);

    /// <summary>Polish warnings about cancelled factors; the strongest (unstable pole cancelled) first.</summary>
    // Ostrzeżenia o skróconych biegunach (najpierw niestabilne).
    public ImmutableArray<string> Warnings
    {
        // Liczymy przy odczycie.
        get
        {
            // Ostrzeżenia z rangą do sortowania.
            List<(int Rank, string Text)> warnings = [];
            // Dla każdego skróconego bieguna.
            for (int i = 0; i < Cancelled.Length; i++)
            {
                // Biegun.
                PolynomialRoot root = Cancelled[i];
                // Biegun jako tekst.
                string text = RootText.Format([root])[0];
                // Część rzeczywista.
                double re = root.Value.Real;
                // Prawa półpłaszczyzna: najważniejsze ostrzeżenie.
                if (re > 1e-9)
                {
                    // Ostrzeżenie o niestabilnym biegunie.
                    warnings.Add((0, $"Skrócono czynnik z niestabilnym biegunem {text}: w wyniku go nie widać, ale układ jest wewnętrznie niestabilny."));
                }
                // Oś urojona.
                else if (re >= -1e-9)
                {
                    // Ostrzeżenie o biegunie na granicy stabilności.
                    warnings.Add((1, $"Skrócono czynnik z biegunem {text} na granicy stabilności: w wyniku go nie widać."));
                }
                // Lewa półpłaszczyzna.
                else
                {
                    // Informacja o skróconym biegunie.
                    warnings.Add((2, $"Skrócono czynnik z biegunem {text}: bieguna nie ma w wyniku, bo skrócił się z zerem."));
                }
            }

            // Sortujemy po randze.
            return [.. warnings.OrderBy(w => w.Rank).Select(w => w.Text)];
        }
    }

    /// <summary>
    /// Poles and zeros of a transfer in <c>s</c> only. <paramref name="cancelled"/> is the common factor removed when
    /// it was reduced (or null).
    /// </summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    // Liczy bieguny i zera transmitancji bez parametrów.
    public static PolesAndZeros Of(RationalFunction transfer, UnivariatePolynomial? cancelled = null)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Każda zmienna inna niż s to parametr.
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Błąd: parametry trzeba podstawić.
            throw new ArgumentException("Bieguny i zera wyznaczamy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        // Pierwiastki skróconego czynnika (gdy jest).
        ImmutableArray<PolynomialRoot> cancelledRoots = cancelled is { IsZero: false, Degree: > 0 } ? RootFinder.Roots(cancelled) : [];
        // Zero nie ma biegunów ani zer.
        if (transfer.IsZero)
        {
            // Tylko skrócone bieguny.
            return new PolesAndZeros([], [], cancelledRoots);
        }

        // Bieguny z mianownika, zera z licznika.
        return new PolesAndZeros(
            RootFinder.Roots(UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S)),
            RootFinder.Roots(UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S)),
            cancelledRoots);
    }
}
