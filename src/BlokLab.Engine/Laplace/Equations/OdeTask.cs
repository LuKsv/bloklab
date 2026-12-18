using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>A differential equation with the initial conditions typed together with it (the others are not given).</summary>
/// <param name="Equation">The equation.</param>
/// <param name="Conditions">The given values <c>x⁽ᵏ⁾(0⁺)</c> by the order k (0 … order − 1); numbers or expressions of the parameters.</param>
public sealed record OdeTask(LinearOde Equation, ImmutableSortedDictionary<int, RationalFunction> Conditions)
{
    /// <summary>The equation as it was typed (parentheses, <c>1(t)</c> kept), for the step „Dane”; null when not known.</summary>
    public Algebra.Display.MathNode? Typed { get; init; }

    /// <summary>The values <c>x(0⁺), x′(0⁺), …, x⁽ⁿ⁻¹⁾(0⁺)</c>; the ones not given are zero.</summary>
    public ImmutableArray<RationalFunction> ConditionsOrZero() =>
        [.. Enumerable.Range(0, Equation.Order).Select(k => Conditions.TryGetValue(k, out RationalFunction? value) ? value : RationalFunction.Zero)];

    /// <summary>The orders k of the conditions <c>x⁽ᵏ⁾(0⁺)</c> that were not typed (taken as zero), in increasing order.</summary>
    public ImmutableArray<int> NotGiven() => [.. Enumerable.Range(0, Equation.Order).Where(k => !Conditions.ContainsKey(k))];
}
