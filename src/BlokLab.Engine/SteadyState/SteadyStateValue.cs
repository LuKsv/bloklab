using BlokLab.Algebra;

namespace BlokLab.Engine.SteadyState;

/// <summary>The steady-state error: finite (a number or a function of the parameters), unlimited, or not existing.</summary>
/// <param name="Kind">Which of the three.</param>
/// <param name="Value">The value when <paramref name="Kind"/> is <see cref="SteadyStateKind.Finite"/>, otherwise null.</param>
public sealed record SteadyStateValue(SteadyStateKind Kind, RationalFunction? Value = null);
