// Kolekcje niezmienne, atrybuty null; potem przestrzeń nazw równań.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>W3: ℒ[f(t − τ)·1(t − τ)] = e^(−τs)·F(s): a term switched on at τ is transformed in its own time, times e^(−τs).</summary>
// Twierdzenie W3: przesunięcie w czasie (implementuje ILaplaceRule).
public sealed class TimeShiftRule : ILaplaceRule
{
    /// <inheritdoc/>
    // Symbol.
    public string Label => "W3";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "przesunięcie w czasie";

    /// <inheritdoc/>
    // Wzór.
    public string Formula => "ℒ[f(t − τ)·1(t − τ)] = e^(−τs)·F(s), τ ≥ 0";

    /// <inheritdoc/>
    // Stosowana sama.
    public bool IsAutomatic => true;

    /// <inheritdoc/>
    // Rozkład: f(t − τ)·1(t − τ) → f(t), τ.
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Na razie brak.
        inner = null;
        // Bez parametrów.
        parameters = [];
        // Nie jeden wyraz przesunięty…
        if (function.Terms is not [{ Delay.IsZero: false } term])
        {
            // …nie.
            return false;
        }

        // Ten sam wyraz bez przesunięcia.
        inner = TimeExpr.Of(term switch
        {
            TimeWave wave => new TimeWave(wave.Coefficient, wave.Power, wave.Rate, wave.Shape, wave.Frequency),
            TimeImpulse impulse => new TimeImpulse(impulse.Coefficient, impulse.Order),
            _ => term,
        });
        // Parametr τ.
        parameters = [new TableParameter("τ", ParamValue.Of(term.Delay))];
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // e^(−τs)·F(s).
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(inner);
        // τ.
        Algebra.BigRational tau = ParamValue.AsNumber(parameters.Single(p => p.Name == "τ").Value)!.Value;
        // Opóźnienie się dodaje.
        return inner with { Delay = inner.Delay + tau };
    }
}
