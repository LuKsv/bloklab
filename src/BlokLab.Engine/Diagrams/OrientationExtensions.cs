namespace BlokLab.Engine.Diagrams;

/// <summary>Operations on <see cref="Orientation"/>.</summary>
public static class OrientationExtensions
{
    /// <summary>The opposite direction: flipping an element (docs/SPEC.md F7, “odwrócony” in BlokScript) swaps its input and output sides.</summary>
    public static Orientation Flip(this Orientation orientation) => orientation switch
    {
        Orientation.Right => Orientation.Left,
        Orientation.Left => Orientation.Right,
        Orientation.Up => Orientation.Down,
        Orientation.Down => Orientation.Up,
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };
}
