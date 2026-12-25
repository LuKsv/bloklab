// Biblioteki: kolekcje niezmienne i model obwodu.
using System.Collections.Immutable;
using BlokLab.Engine.Electrical;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>
/// A part of the circuit on the sketch. Rotation 0: plus on the left, 1: plus at the top, 2: plus on the right, 3: plus at the
/// bottom. The node numbers inside <see cref="Part"/> do not matter: the nodes come from the wires.
/// </summary>
// Element obwodu na szkicu: obrót mówi, gdzie jest końcówka „+”.
public sealed record SketchPart(CircuitPart Part, LayoutPoint Center, int Rotation) : SketchElement(Part.Name, Center, Rotation)
{
    /// <summary>The plus terminal.</summary>
    // Końcówka „+”.
    public LayoutPoint Plus => Offset(Rotation);

    /// <summary>The minus terminal.</summary>
    // Końcówka „−” (naprzeciw „+”).
    public LayoutPoint Minus => Offset(Rotation + 2);

    /// <summary>True when the part lies horizontally.</summary>
    // Czy element leży poziomo.
    public bool IsHorizontal => Rotation % 2 == 0;

    /// <inheritdoc/>
    // Końcówki: „+”, potem „−”.
    public override ImmutableArray<LayoutPoint> Terminals => [Plus, Minus];

    /// <inheritdoc/>
    // Prostokąt jak na rysunku obwodu.
    public override (int Left, int Top, int Width, int Height) Body => IsHorizontal
        // Poziomo.
        ? (Center.X - (CircuitLayout.PartLength / 2), Center.Y - (CircuitLayout.PartThickness / 2), CircuitLayout.PartLength, CircuitLayout.PartThickness)
        // Pionowo.
        : (Center.X - (CircuitLayout.PartThickness / 2), Center.Y - (CircuitLayout.PartLength / 2), CircuitLayout.PartThickness, CircuitLayout.PartLength);

    /// <summary>The rotation of a drawn part: horizontal or vertical and which terminal comes first.</summary>
    // Obrót z ułożenia na rysunku.
    public static int RotationOf(PartOrientation orientation, bool plusFirst) => (orientation, plusFirst) switch
    {
        // Poziomo, „+” z lewej.
        (PartOrientation.Horizontal, true) => 0,
        // Pionowo, „+” u góry.
        (PartOrientation.Vertical, true) => 1,
        // Poziomo, „+” z prawej.
        (PartOrientation.Horizontal, false) => 2,
        // Pionowo, „+” na dole.
        _ => 3,
    };

    // Końcówka w kierunku obrotu: lewo, góra, prawo, dół.
    private LayoutPoint Offset(int rotation)
    {
        // Pół długości elementu.
        int half = CircuitLayout.PartLength / 2;
        // Kierunek.
        return (rotation % 4) switch
        {
            // Lewo.
            0 => new(Center.X - half, Center.Y),
            // Góra.
            1 => new(Center.X, Center.Y - half),
            // Prawo.
            2 => new(Center.X + half, Center.Y),
            // Dół.
            _ => new(Center.X, Center.Y + half),
        };
    }
}
