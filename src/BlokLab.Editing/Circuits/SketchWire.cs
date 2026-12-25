// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>A straight piece of wire of the sketch (horizontal or vertical), with its number.</summary>
// Odcinek przewodu szkicu: numer i dwa końce.
public sealed record SketchWire(int Id, LayoutPoint From, LayoutPoint To)
{
    /// <summary>True when the point lies on the wire (ends included).</summary>
    // Czy punkt leży na odcinku (z końcami).
    public bool Contains(LayoutPoint point) =>
        // Odcinek poziomy: ta sama wysokość i x między końcami.
        (From.Y == To.Y && point.Y == From.Y && point.X >= Math.Min(From.X, To.X) && point.X <= Math.Max(From.X, To.X))
        // Odcinek pionowy: to samo x i y między końcami.
        || (From.X == To.X && point.X == From.X && point.Y >= Math.Min(From.Y, To.Y) && point.Y <= Math.Max(From.Y, To.Y));

    /// <summary>The distance of the point to the wire (in units of the drawing).</summary>
    // Odległość punktu od odcinka.
    public int DistanceTo(LayoutPoint point)
    {
        // Najbliższy punkt odcinka w poziomie.
        int x = Math.Clamp(point.X, Math.Min(From.X, To.X), Math.Max(From.X, To.X));
        // Najbliższy punkt odcinka w pionie.
        int y = Math.Clamp(point.Y, Math.Min(From.Y, To.Y), Math.Max(From.Y, To.Y));
        // Odległość w metryce „miejskiej” (wystarcza do trafiania myszą).
        return Math.Abs(point.X - x) + Math.Abs(point.Y - y);
    }
}
