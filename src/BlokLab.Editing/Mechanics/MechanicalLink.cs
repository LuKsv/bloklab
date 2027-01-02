// Biblioteki: punkty rysunku.
using BlokLab.Editing.Circuits;

// Przestrzeń nazw rysunku układów mechanicznych.
namespace BlokLab.Editing.Mechanics;

/// <summary>A spring or a damper on the drawing: its body from <see cref="Start"/> to <see cref="End"/> (horizontal or vertical).</summary>
// Sprężyna albo tłumik na rysunku.
public sealed record MechanicalLink(string Name, bool IsDamper, string Label, LayoutPoint Start, LayoutPoint End)
{
    /// <summary>True when the body is horizontal.</summary>
    // Czy element leży poziomo.
    public bool IsHorizontal => Start.Y == End.Y;
}
