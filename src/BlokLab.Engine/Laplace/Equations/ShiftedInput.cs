using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>A delayed step <c>c·1(t − τ)</c> or an impulse <c>c·δ(t − τ)</c> on the right side of an equation.</summary>
/// <param name="Coefficient">The factor c (never zero).</param>
/// <param name="Delay">τ ≥ 0.</param>
/// <param name="Impulse">True for δ, false for the step 1.</param>
public sealed record ShiftedInput(RationalFunction Coefficient, BigRational Delay, bool Impulse);
