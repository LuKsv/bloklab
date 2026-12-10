using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// The static gain G(0) of a transfer in <c>s</c> (infinite when the system integrates) and the steady value of its
/// unit step response from the final value theorem, which holds only for stable systems.
/// </summary>
public sealed record StaticGain
{
    private StaticGain(BigRational? value, string? finalValueReason, BigRational? finalValue)
    {
        Value = value;
        FinalValueReason = finalValueReason;
        FinalValue = finalValue;
    }

    /// <summary>G(0), or null when it is infinite (a pole at s = 0).</summary>
    public BigRational? Value { get; }

    /// <summary>True when G(0) is infinite.</summary>
    public bool IsInfinite => Value is null;

    /// <summary>The steady value of the unit step response (lim s·G(s)/s = G(0)), or null when it does not apply.</summary>
    public BigRational? FinalValue { get; }

    /// <summary>Polish reason why <see cref="FinalValue"/> is missing, or null when it exists.</summary>
    public string? FinalValueReason { get; }

    /// <summary>Computes the gain and the final value of a transfer in <c>s</c> only.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    public static StaticGain Of(RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Wzmocnienie statyczne liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        BigRational denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S).Evaluate(BigRational.Zero);
        if (denominator.IsZero)
        {
            return new StaticGain(null, "Układ ma biegun w s = 0 (całkuje), więc odpowiedź skokowa nie ustala się: twierdzenie o wartości końcowej nie ma zastosowania.", null);
        }

        BigRational gain = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S).Evaluate(BigRational.Zero) / denominator;
        Stability stability = Stability.Of(PolesAndZeros.Of(transfer));
        return stability.Verdict == StabilityVerdict.Stable
            ? new StaticGain(gain, null, gain)
            : new StaticGain(gain, $"Twierdzenie o wartości końcowej wymaga układu stabilnego. {stability.Explanation}", null);
    }
}
