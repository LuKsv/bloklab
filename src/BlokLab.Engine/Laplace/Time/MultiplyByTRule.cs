// Kolekcje niezmienne, atrybuty null; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>W7: ℒ[t·f(t)] = −F′(s): one power of t is taken off and the transform is differentiated with a minus.</summary>
// Twierdzenie W7: mnożenie przez t (implementuje ILaplaceRule).
public sealed class MultiplyByTRule : ILaplaceRule
{
    /// <inheritdoc/>
    // Symbol.
    public string Label => "W7";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "mnożenie przez t";

    /// <inheritdoc/>
    // Wzór.
    public string Formula => "ℒ[t·f(t)] = −F′(s); ℒ[tⁿ·f(t)] = (−1)ⁿ·F⁽ⁿ⁾(s)";

    /// <inheritdoc/>
    // Stosowana sama.
    public bool IsAutomatic => true;

    /// <inheritdoc/>
    // Rozkład: t·f(t) → f(t).
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Na razie brak.
        inner = null;
        // Bez parametrów.
        parameters = [];
        // Nie jeden wyraz z t…
        if (function.Terms is not [TimeWave { Delay.IsZero: true, Power: > 0 } wave])
        {
            // …nie.
            return false;
        }

        // Potęga t o jeden mniejsza.
        inner = TimeExpr.Of(new TimeWave(wave.Coefficient, wave.Power - 1, wave.Rate, wave.Shape, wave.Frequency));
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // −F′(s).
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(inner);
        // Wynik.
        return new DelayedImage(-SDerivative.Of(inner.Function), inner.Delay);
    }
}
