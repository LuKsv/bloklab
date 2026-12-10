using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Criteria;

/// <summary>A row of the Routh table: the power of <c>s</c> it stands at and its elements (functions of the parameters).</summary>
/// <param name="Power">The power of <c>s</c> in the row label (<c>sⁿ</c> … <c>s⁰</c>).</param>
/// <param name="Cells">The elements; every row has the same number of them.</param>
/// <param name="Kind">How the row came about.</param>
public sealed record RouthRow(int Power, ImmutableArray<RationalFunction> Cells, RouthRowKind Kind = RouthRowKind.Normal)
{
    /// <summary>The first element (the one the sign changes are counted on).</summary>
    public RationalFunction First => Cells[0];

    /// <summary>Whether every element is zero.</summary>
    public bool IsZero => Cells.All(cell => cell.IsZero);
}
