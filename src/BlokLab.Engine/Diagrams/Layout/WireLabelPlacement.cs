// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Where the label of a wire is written (LAY-010).</summary>
/// <param name="Bounds">The cell block the text occupies, in grid units (one unit high).</param>
/// <param name="Above">True when the label stands above its segment, false when below.</param>
/// <param name="Center">The middle of the text on the segment's line: the x of the middle of <paramref name="Bounds"/> and the y of the segment.</param>
// Miejsce podpisu przewodu: prostokąt, nad czy pod przewodem, środek.
public readonly record struct WireLabelPlacement(GridRectangle Bounds, bool Above, GridPoint Center);
