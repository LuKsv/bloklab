// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>The direction in which the signal flows through an element (<see cref="Right"/>: input on the left, output on the right).</summary>
// Wyliczenie: kierunek przepływu sygnału przez element.
public enum Orientation
{
    /// <summary>The signal flows to the right (the usual direction).</summary>
    // W prawo.
    Right,

    /// <summary>The signal flows to the left (a flipped element, e.g. a feedback block).</summary>
    // W lewo.
    Left,

    /// <summary>The signal flows upwards.</summary>
    // W górę.
    Up,

    /// <summary>The signal flows downwards.</summary>
    // W dół.
    Down,
}
