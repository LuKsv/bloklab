// Biblioteki: funkcje wymierne i pierwiastki.
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The static gain G(0) of a transfer in <c>s</c> (infinite when the system integrates) and the steady value of its
/// unit step response from the final value theorem, which holds only for stable systems.
/// </summary>
// Wzmocnienie statyczne G(0) i wartość ustalona odpowiedzi skokowej.
public sealed record StaticGain
{
    // Konstruktor prywatny: obiekty tylko z metody Of.
    private StaticGain(BigRational? value, string? finalValueReason, BigRational? finalValue)
    {
        // Zapamiętujemy wzmocnienie.
        Value = value;
        // Zapamiętujemy powód braku wartości ustalonej.
        FinalValueReason = finalValueReason;
        // Zapamiętujemy wartość ustaloną.
        FinalValue = finalValue;
    }

    /// <summary>G(0), or null when it is infinite (a pole at s = 0).</summary>
    // G(0); brak, gdy układ ma biegun w zerze.
    public BigRational? Value { get; }

    /// <summary>True when G(0) is infinite.</summary>
    // Czy wzmocnienie jest nieskończone.
    public bool IsInfinite => Value is null;

    /// <summary>The steady value of the unit step response (lim s·G(s)/s = G(0)), or null when it does not apply.</summary>
    // Wartość ustalona odpowiedzi skokowej (gdy istnieje).
    public BigRational? FinalValue { get; }

    /// <summary>Polish reason why <see cref="FinalValue"/> is missing, or null when it exists.</summary>
    // Dlaczego wartości ustalonej nie ma.
    public string? FinalValueReason { get; }

    /// <summary>Computes the gain and the final value of a transfer in <c>s</c> only.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    // Liczy wzmocnienie i wartość ustaloną.
    public static StaticGain Of(RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Każda zmienna inna niż s to parametr.
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Błąd: parametry trzeba podstawić.
            throw new ArgumentException("Wzmocnienie statyczne liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        // Mianownik w s = 0.
        BigRational denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S).Evaluate(BigRational.Zero);
        // Biegun w zerze: wzmocnienie nieskończone.
        if (denominator.IsZero)
        {
            // Bez wzmocnienia, z powodem.
            return new StaticGain(null, "Układ ma biegun w s = 0 (całkuje), więc odpowiedź skokowa nie ustala się: twierdzenie o wartości końcowej nie ma zastosowania.", null);
        }

        // G(0) = licznik(0)/mianownik(0).
        BigRational gain = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S).Evaluate(BigRational.Zero) / denominator;
        // Stabilność układu.
        Stability stability = Stability.Of(PolesAndZeros.Of(transfer));
        // Wartość ustalona tylko dla układu stabilnego.
        return stability.Verdict == StabilityVerdict.Stable
            ? new StaticGain(gain, null, gain)
            : new StaticGain(gain, $"Twierdzenie o wartości końcowej wymaga układu stabilnego. {stability.Explanation}", null);
    }
}
