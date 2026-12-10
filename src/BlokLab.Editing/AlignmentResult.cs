using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Editing;

/// <summary>What <see cref="AlignmentGuides.Find"/> found: the move that lines the elements up and the lines to draw.</summary>
/// <param name="Adjustment">Extra shift, in grid units, that puts the dragged elements exactly in line with their neighbours.</param>
/// <param name="Guides">Lines for every alignment that holds after the adjustment (empty when nothing lines up).</param>
public sealed record AlignmentResult(GridPoint Adjustment, ImmutableArray<AlignmentGuide> Guides)
{
    /// <summary>Nothing lines up.</summary>
    public static AlignmentResult None { get; } = new(default, []);
}
