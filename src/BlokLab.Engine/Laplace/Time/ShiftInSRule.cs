// Kolekcje niezmienne, atrybuty null; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>W2: ℒ[e^(at)·f(t)] = F(s − a): the exponential is taken off, then s is replaced by s − a.</summary>
// Twierdzenie W2: przesunięcie w s (implementuje ILaplaceRule).
public sealed class ShiftInSRule : ILaplaceRule
{
    /// <inheritdoc/>
    // Symbol.
    public string Label => "W2";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "przesunięcie w s (tłumienie)";

    /// <inheritdoc/>
    // Wzór.
    public string Formula => "ℒ[e^(at)·f(t)] = F(s − a)";

    /// <inheritdoc/>
    // Stosowana sama.
    public bool IsAutomatic => true;

    /// <inheritdoc/>
    // Rozkład: e^(at)·f(t) → f(t), a.
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Na razie brak.
        inner = null;
        // Bez parametrów.
        parameters = [];
        // Nie jeden wyraz z e^(at)…
        if (function.Terms is not [TimeWave { Delay.IsZero: true } wave] || wave.Rate.IsZero)
        {
            // …nie.
            return false;
        }

        // Bez e^(at).
        inner = TimeExpr.Of(new TimeWave(wave.Coefficient, wave.Power, RationalFunction.Zero, wave.Shape, wave.Frequency));
        // Parametr a.
        parameters = [new TableParameter("a", wave.Rate)];
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // F(s − a).
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(inner);
        // a.
        RationalFunction a = parameters.Single(p => p.Name == "a").Value;
        // Podstawienie.
        RationalFunction shifted = inner.Function.Substitute(Symbol.S, RationalFunction.Of(Symbol.S) - a);
        // Wynik.
        return new DelayedImage(Surds.Reduce(shifted), inner.Delay);
    }
}
