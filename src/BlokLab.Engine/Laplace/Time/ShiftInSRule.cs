using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>W2: ℒ[e^(at)·f(t)] = F(s − a): the exponential is taken off, then s is replaced by s − a.</summary>
public sealed class ShiftInSRule : ILaplaceRule
{
    /// <inheritdoc/>
    public string Label => "W2";

    /// <inheritdoc/>
    public string Name => "przesunięcie w s (tłumienie)";

    /// <inheritdoc/>
    public string Formula => "ℒ[e^(at)·f(t)] = F(s − a)";

    /// <inheritdoc/>
    public bool IsAutomatic => true;

    /// <inheritdoc/>
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(function);
        inner = null;
        parameters = [];
        if (function.Terms is not [TimeWave { Delay.IsZero: true } wave] || wave.Rate.IsZero)
        {
            return false;
        }

        inner = TimeExpr.Of(new TimeWave(wave.Coefficient, wave.Power, RationalFunction.Zero, wave.Shape, wave.Frequency));
        parameters = [new TableParameter("a", wave.Rate)];
        return true;
    }

    /// <inheritdoc/>
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(inner);
        RationalFunction a = parameters.Single(p => p.Name == "a").Value;
        RationalFunction shifted = inner.Function.Substitute(Symbol.S, RationalFunction.Of(Symbol.S) - a);
        return new DelayedImage(Surds.Reduce(shifted), inner.Delay);
    }
}
