using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>W3: ℒ[f(t − τ)·1(t − τ)] = e^(−τs)·F(s): a term switched on at τ is transformed in its own time, times e^(−τs).</summary>
public sealed class TimeShiftRule : ILaplaceRule
{
    /// <inheritdoc/>
    public string Label => "W3";

    /// <inheritdoc/>
    public string Name => "przesunięcie w czasie";

    /// <inheritdoc/>
    public string Formula => "ℒ[f(t − τ)·1(t − τ)] = e^(−τs)·F(s), τ ≥ 0";

    /// <inheritdoc/>
    public bool IsAutomatic => true;

    /// <inheritdoc/>
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(function);
        inner = null;
        parameters = [];
        if (function.Terms is not [{ Delay.IsZero: false } term])
        {
            return false;
        }

        inner = TimeExpr.Of(term switch
        {
            TimeWave wave => new TimeWave(wave.Coefficient, wave.Power, wave.Rate, wave.Shape, wave.Frequency),
            TimeImpulse impulse => new TimeImpulse(impulse.Coefficient, impulse.Order),
            _ => term,
        });
        parameters = [new TableParameter("τ", ParamValue.Of(term.Delay))];
        return true;
    }

    /// <inheritdoc/>
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(inner);
        Algebra.BigRational tau = ParamValue.AsNumber(parameters.Single(p => p.Name == "τ").Value)!.Value;
        return inner with { Delay = inner.Delay + tau };
    }
}
