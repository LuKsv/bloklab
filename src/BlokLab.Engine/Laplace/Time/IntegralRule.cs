using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// W6: ℒ[∫₀ᵗ f(u)du] = F(s)/s: a function that is the integral of its derivative from 0 (no delays, no impulses, f(0⁺) = 0)
/// is transformed through the derivative. Used on request, not chosen by itself.
/// </summary>
public sealed class IntegralRule : ILaplaceRule
{
    /// <inheritdoc/>
    public string Label => "W6";

    /// <inheritdoc/>
    public string Name => "całka oryginału";

    /// <inheritdoc/>
    public string Formula => "ℒ[∫₀ᵗ f(u)du] = F(s)/s";

    /// <inheritdoc/>
    public bool IsAutomatic => false;

    /// <inheritdoc/>
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(function);
        parameters = [];
        inner = null;
        if (function.IsZero || function.Terms.Any(term => term is TimeImpulse || !term.Delay.IsZero))
        {
            return false;
        }

        TimeExpr derivative = function.Derivative();
        if (derivative.Integral() != function)
        {
            return false;
        }

        inner = derivative;
        return true;
    }

    /// <inheritdoc/>
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(inner);
        return inner with { Function = Equations.Surds.Reduce(inner.Function / Algebra.RationalFunction.Of(Algebra.Symbol.S)) };
    }
}
