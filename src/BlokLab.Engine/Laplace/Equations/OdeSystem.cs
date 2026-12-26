// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>A system of linear differential equations with constant coefficients and its initial conditions (LWE-007).</summary>
/// <param name="Unknowns">The unknown functions in the order of the text.</param>
/// <param name="Equations">The equations, as many as the unknowns.</param>
/// <param name="Conditions">By the unknown, the given values x⁽ᵏ⁾(0⁺) by the order k; the ones not given are zero.</param>
// Układ równań różniczkowych z warunkami początkowymi.
public sealed record OdeSystem(ImmutableArray<string> Unknowns, ImmutableArray<OdeSystemEquation> Equations, ImmutableSortedDictionary<string, ImmutableSortedDictionary<int, RationalFunction>> Conditions)
{
    /// <summary>The instant of the typed conditions: 0⁺ (the default) or 0⁻.</summary>
    // Chwila warunków początkowych.
    public ConditionInstant Instant { get; init; } = ConditionInstant.AfterStart;

    /// <summary>The highest derivative of <paramref name="unknown"/> in the whole system.</summary>
    // Rząd niewiadomej w układzie.
    public int OrderOf(string unknown) => Equations.Max(equation => equation.OrderOf(unknown));
}
