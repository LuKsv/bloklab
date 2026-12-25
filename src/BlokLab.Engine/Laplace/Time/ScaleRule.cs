// Kolekcje niezmienne, atrybuty null; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// W4: ℒ[f(at)] = (1/a)·F(s/a), a &gt; 0: a sine, cosine or hyperbolic function of a·t written through the same function of t
/// (c·tⁿe^(bt)·sin at = (c/aⁿ)·g(at) with g(u) = uⁿe^((b/a)u)·sin u). Used on request, not chosen by itself.
/// </summary>
// Twierdzenie W4: zmiana skali (implementuje ILaplaceRule).
public sealed class ScaleRule : ILaplaceRule
{
    /// <inheritdoc/>
    // Symbol.
    public string Label => "W4";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "zmiana skali";

    /// <inheritdoc/>
    // Wzór.
    public string Formula => "ℒ[f(at)] = (1/a)·F(s/a), a > 0";

    /// <inheritdoc/>
    // Tylko na życzenie.
    public bool IsAutomatic => false;

    /// <inheritdoc/>
    // Rozkład: f(at) → f(t), a.
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Na razie brak.
        inner = null;
        // Bez parametrów.
        parameters = [];
        // Nie fala z liczbą a ≠ 1…
        if (function.Terms is not [TimeWave { Delay.IsZero: true, Shape: not WaveShape.Plain } wave]
            || ParamValue.AsNumber(wave.Frequency) is not { Sign: > 0 } a || a == BigRational.One)
        {
            // …nie.
            return false;
        }

        // a.
        RationalFunction scale = ParamValue.Of(a);
        // Fala z ω = 1.
        inner = TimeExpr.Of(new TimeWave(wave.Coefficient / scale.Pow(wave.Power), wave.Power, wave.Rate / scale, wave.Shape, RationalFunction.One));
        // Parametr a.
        parameters = [new TableParameter("a", scale)];
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // (1/a)·F(s/a).
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(inner);
        // a.
        RationalFunction a = parameters.Single(p => p.Name == "a").Value;
        // Podstawienie.
        RationalFunction scaled = inner.Function.Substitute(Symbol.S, RationalFunction.Of(Symbol.S) / a) / a;
        // Wynik.
        return new DelayedImage(Surds.Reduce(scaled), inner.Delay);
    }
}
