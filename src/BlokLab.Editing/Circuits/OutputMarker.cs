// Przestrzeń nazw rysunku obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The arrow of the output on the drawing (ELE-010): a voltage arrow beside the part (pointing to its plus terminal) or a current arrow on its wire.</summary>
/// <param name="From">The tail of the arrow.</param>
/// <param name="To">The head of the arrow.</param>
/// <param name="LabelAt">The top-left corner of the name.</param>
/// <param name="Label">The name, e.g. u_C(t).</param>
/// <param name="Current">True for a current arrow.</param>
// Strzałka wyjścia z nazwą.
public sealed record OutputMarker(LayoutPoint From, LayoutPoint To, LayoutPoint LabelAt, string Label, bool Current);
