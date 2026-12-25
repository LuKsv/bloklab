// Kolekcje niezmienne, atrybuty null.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// W6: ℒ[∫₀ᵗ f(u)du] = F(s)/s: a function that is the integral of its derivative from 0 (no delays, no impulses, f(0⁺) = 0)
/// is transformed through the derivative. Used on request, not chosen by itself.
/// </summary>
// Twierdzenie W6: całka oryginału (implementuje ILaplaceRule).
public sealed class IntegralRule : ILaplaceRule
{
    /// <inheritdoc/>
    // Symbol.
    public string Label => "W6";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "całka oryginału";

    /// <inheritdoc/>
    // Wzór.
    public string Formula => "ℒ[∫₀ᵗ f(u)du] = F(s)/s";

    /// <inheritdoc/>
    // Tylko na życzenie.
    public bool IsAutomatic => false;

    /// <inheritdoc/>
    // Rozkład: funkcja jako całka swojej pochodnej.
    public bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Bez parametrów.
        parameters = [];
        // Na razie brak.
        inner = null;
        // Zero, impuls albo przesunięcie…
        if (function.IsZero || function.Terms.Any(term => term is TimeImpulse || !term.Delay.IsZero))
        {
            // …nie.
            return false;
        }

        // Pochodna.
        TimeExpr derivative = function.Derivative();
        // Całka pochodnej nie daje funkcji…
        if (derivative.Integral() != function)
        {
            // …nie.
            return false;
        }

        // Część: pochodna.
        inner = derivative;
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // F(s)/s.
    public DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(inner);
        // Wynik.
        return inner with { Function = Equations.Surds.Reduce(inner.Function / Algebra.RationalFunction.Of(Algebra.Symbol.S)) };
    }
}
