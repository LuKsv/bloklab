// Biblioteka działu elektrycznego.
using BlokLab.Engine.Electrical;

// Przestrzeń nazw rysunku obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>A part placed on the drawing (ELE-010): its centre, its direction and where its plus terminal is.</summary>
/// <param name="Part">The part of the circuit.</param>
/// <param name="Center">The centre of the symbol.</param>
/// <param name="Orientation">Horizontal or vertical.</param>
/// <param name="PlusFirst">True when the plus terminal is on the left (horizontal) or at the top (vertical).</param>
/// <param name="Label">The caption: the name and the value, e.g. R or R = 2, e(t).</param>
/// <param name="LabelAt">The top-left corner of the caption.</param>
// Element na rysunku: środek, kierunek, plus i podpis.
public sealed record PlacedPart(CircuitPart Part, LayoutPoint Center, PartOrientation Orientation, bool PlusFirst, string Label, LayoutPoint LabelAt)
{
    /// <summary>The first terminal (left or top).</summary>
    // Pierwszy zacisk.
    public LayoutPoint First => Orientation == PartOrientation.Horizontal ? new(Center.X - (CircuitLayout.PartLength / 2), Center.Y) : new(Center.X, Center.Y - (CircuitLayout.PartLength / 2));

    /// <summary>The second terminal (right or bottom).</summary>
    // Drugi zacisk.
    public LayoutPoint Second => Orientation == PartOrientation.Horizontal ? new(Center.X + (CircuitLayout.PartLength / 2), Center.Y) : new(Center.X, Center.Y + (CircuitLayout.PartLength / 2));

    /// <summary>The body of the symbol: left, top, width, height.</summary>
    // Prostokąt symbolu.
    public (int Left, int Top, int Width, int Height) Body => Orientation == PartOrientation.Horizontal
        ? (Center.X - (CircuitLayout.PartLength / 2), Center.Y - (CircuitLayout.PartThickness / 2), CircuitLayout.PartLength, CircuitLayout.PartThickness)
        : (Center.X - (CircuitLayout.PartThickness / 2), Center.Y - (CircuitLayout.PartLength / 2), CircuitLayout.PartThickness, CircuitLayout.PartLength);
}
