namespace BlokLab.Engine.Diagrams;

/// <summary>The direction in which the signal flows through an element (<see cref="Right"/>: input on the left, output on the right).</summary>
public enum Orientation
{
    /// <summary>The signal flows to the right (the usual direction).</summary>
    Right,

    /// <summary>The signal flows to the left (a flipped element, e.g. a feedback block).</summary>
    Left,

    /// <summary>The signal flows upwards.</summary>
    Up,

    /// <summary>The signal flows downwards.</summary>
    Down,
}
