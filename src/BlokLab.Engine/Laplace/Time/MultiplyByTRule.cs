using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>W7: ℒ[t·f(t)] = −F′(s): one power of t is taken off and the transform is differentiated with a minus.</summary>
public sealed class MultiplyByTRule : ILaplaceRule
{
    /// <inheritdoc/>
    public string Label => "W7";

    /// <inheritdoc/>
    public string Name => "mnożenie przez t";

    /// <inheritdoc/>
    public string Formula => "ℒ[t·f(t)] = −F′(s); ℒ[tⁿ·f(t)] = (−1)ⁿ·F⁽ⁿ⁾(s)";

    /// <inheritdoc/>
    public bool IsAutomatic => true;

    /// <inheritdoc/>
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(function);
        inner = null;
        parameters = [];
        if (function.Terms is not [TimeWave { Delay.IsZero: true, Power: > 0 } wave])
        {
            return false;
        }

        inner = TimeExpr.Of(new TimeWave(wave.Coefficient, wave.Power - 1, wave.Rate, wave.Shape, wave.Frequency));
        return true;
    }

    /// <inheritdoc/>
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(inner);
        return new DelayedImage(-SDerivative.Of(inner.Function), inner.Delay);
    }
}
