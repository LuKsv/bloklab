using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>The solution of a differential equation by the Laplace transform.</summary>
/// <param name="Solution">The steps in the style of the classes (docs/STYL.md §2).</param>
/// <param name="Transform">The transform X(s) of the unknown (a function of s and the parameters).</param>
/// <param name="Result">The unknown x(t) for t ≥ 0 as a sum of table entries.</param>
/// <remarks>With delayed steps or impulses the full x(t) is <see cref="Result"/> plus the parts of <see cref="Shifted"/>, and <see cref="Transform"/> is the transform of <see cref="Result"/> alone.</remarks>
public sealed record OdeSolution(Solution Solution, RationalFunction Transform, ImmutableArray<ParamTimeTerm> Result)
{
    /// <summary>The parts that start later, <c>g(t − τ)·1(t − τ)</c>, by growing τ; empty without delayed steps and impulses.</summary>
    public ImmutableArray<ShiftedPart> Shifted { get; init; } = [];
}
