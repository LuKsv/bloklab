// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>One equation of a system (LWE-007): Σ over the unknowns of Σₖ aₖ·x⁽ᵏ⁾ = f(t).</summary>
/// <param name="Coefficients">By the unknown, the coefficients a₀, a₁, … of its derivatives (no trailing zeros); missing unknowns do not appear.</param>
/// <param name="Forcing">The known function on the right side.</param>
// Jedno równanie układu: współczynniki przy niewiadomych i wymuszenie.
public sealed record OdeSystemEquation(ImmutableSortedDictionary<string, ImmutableArray<RationalFunction>> Coefficients, ImmutableArray<ParamTimeTerm> Forcing)
{
    /// <summary>The highest derivative of <paramref name="unknown"/> in this equation; −1 when it does not appear.</summary>
    // Rząd niewiadomej w tym równaniu.
    public int OrderOf(string unknown) => Coefficients.TryGetValue(unknown, out ImmutableArray<RationalFunction> values) ? values.Length - 1 : -1;
}
