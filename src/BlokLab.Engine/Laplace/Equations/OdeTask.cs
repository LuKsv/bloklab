using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>A differential equation with the initial conditions typed together with it (the others are not given).</summary>
/// <param name="Equation">The equation.</param>
/// <param name="Conditions">The given values <c>x⁽ᵏ⁾(0⁺)</c> by the order k (0 … order − 1).</param>
public sealed record OdeTask(LinearOde Equation, ImmutableSortedDictionary<int, BigRational> Conditions)
{
    /// <summary>The values <c>x(0⁺), x′(0⁺), …, x⁽ⁿ⁻¹⁾(0⁺)</c>; the ones not given are zero.</summary>
    public ImmutableArray<BigRational> ConditionsOrZero() =>
        [.. Enumerable.Range(0, Equation.Order).Select(k => Conditions.TryGetValue(k, out BigRational value) ? value : BigRational.Zero)];
}
