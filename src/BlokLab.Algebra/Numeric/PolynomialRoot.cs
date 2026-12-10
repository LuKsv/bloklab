using System.Numerics;

namespace BlokLab.Algebra.Numeric;

/// <summary>A root of a polynomial with its multiplicity.</summary>
/// <param name="Value">The root (approximate unless <paramref name="Exact"/> is set).</param>
/// <param name="Multiplicity">How many times the root occurs.</param>
/// <param name="Exact">The root as an exact fraction when it is rational, otherwise null.</param>
public readonly record struct PolynomialRoot(Complex Value, int Multiplicity, BigRational? Exact);
