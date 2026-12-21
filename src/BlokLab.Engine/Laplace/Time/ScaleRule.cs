using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// W4: ℒ[f(at)] = (1/a)·F(s/a), a &gt; 0: a sine, cosine or hyperbolic function of a·t written through the same function of t
/// (c·tⁿe^(bt)·sin at = (c/aⁿ)·g(at) with g(u) = uⁿe^((b/a)u)·sin u). Used on request, not chosen by itself.
/// </summary>
public sealed class ScaleRule : ILaplaceRule
{
    /// <inheritdoc/>
    public string Label => "W4";

    /// <inheritdoc/>
    public string Name => "zmiana skali";

    /// <inheritdoc/>
    public string Formula => "ℒ[f(at)] = (1/a)·F(s/a), a > 0";

    /// <inheritdoc/>
    public bool IsAutomatic => false;

    /// <inheritdoc/>
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(function);
        inner = null;
        parameters = [];
        if (function.Terms is not [TimeWave { Delay.IsZero: true, Shape: not WaveShape.Plain } wave]
            || ParamValue.AsNumber(wave.Frequency) is not { Sign: > 0 } a || a == BigRational.One)
        {
            return false;
        }

        RationalFunction scale = ParamValue.Of(a);
        inner = TimeExpr.Of(new TimeWave(wave.Coefficient / scale.Pow(wave.Power), wave.Power, wave.Rate / scale, wave.Shape, RationalFunction.One));
        parameters = [new TableParameter("a", scale)];
        return true;
    }

    /// <inheritdoc/>
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(inner);
        RationalFunction a = parameters.Single(p => p.Name == "a").Value;
        RationalFunction scaled = inner.Function.Substitute(Symbol.S, RationalFunction.Of(Symbol.S) / a) / a;
        return new DelayedImage(Surds.Reduce(scaled), inner.Delay);
    }
}
