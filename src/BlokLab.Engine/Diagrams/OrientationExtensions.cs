// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Operations on <see cref="Orientation"/>.</summary>
// Metody rozszerzające dla obrotu (klasa statyczna).
public static class OrientationExtensions
{
    /// <summary>The opposite direction: flipping an element (docs/SPEC.md F7, “odwrócony” in BlokScript) swaps its input and output sides.</summary>
    // Obrót przeciwny.
    public static Orientation Flip(this Orientation orientation) => orientation switch
    {
        // Prawo na lewo.
        Orientation.Right => Orientation.Left,
        // Lewo na prawo.
        Orientation.Left => Orientation.Right,
        // Góra na dół.
        Orientation.Up => Orientation.Down,
        // Dół na górę.
        Orientation.Down => Orientation.Up,
        // Nieznany obrót: błąd programu.
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };
}
