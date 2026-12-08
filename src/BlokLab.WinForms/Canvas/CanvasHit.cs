using BlokLab.Engine.Diagrams;

namespace BlokLab.WinForms.Canvas;

/// <summary>What lies under the mouse on the canvas (most specific first: a port, a sign of a summing junction, an element, a wire).</summary>
public abstract record CanvasHit
{
    // Only the nested records derive from CanvasHit.
    private CanvasHit()
    {
    }

    /// <summary>Nothing: the empty canvas.</summary>
    public sealed record None : CanvasHit;

    /// <summary>A port of an element.</summary>
    public sealed record Port(PortRef Reference) : CanvasHit;

    /// <summary>The sign of input <paramref name="InputIndex"/> of the summing junction <paramref name="ElementId"/> (a click changes it).</summary>
    public sealed record SumSign(string ElementId, int InputIndex) : CanvasHit;

    /// <summary>An element (its body).</summary>
    public sealed record Element(string ElementId) : CanvasHit;

    /// <summary>A wire, with the grid point on it nearest to the mouse (where a branch would start).</summary>
    public sealed record Wire(string WireId, GridPoint PointOnWire) : CanvasHit;
}
