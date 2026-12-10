using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Editing;

/// <summary>
/// The short loose end of a wire that sticks out of a free port: the student grabs its tip and pulls it to another port.
/// </summary>
/// <param name="Port">The free port the end belongs to.</param>
/// <param name="Start">The port position (where the end leaves the element).</param>
/// <param name="End">The tip of the end, <see cref="Length"/> grid units away from the element.</param>
/// <param name="Side">The side of the element the end sticks out of.</param>
public readonly record struct PortStub(PortRef Port, GridPoint Start, GridPoint End, Side Side)
{
    /// <summary>How far a loose end sticks out of its element, in grid units.</summary>
    public const int Length = 2;

    /// <summary>The loose ends of all free ports of the diagram, in element order.</summary>
    /// <param name="diagram">The diagram.</param>
    public static ImmutableArray<PortStub> OfDiagram(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return [.. diagram.Elements.SelectMany(element => OfElement(diagram, element))];
    }

    /// <summary>The loose ends of the free ports of one element (an element outside the diagram has all its ports free).</summary>
    /// <param name="diagram">The diagram the wires are looked up in.</param>
    /// <param name="element">The element.</param>
    public static ImmutableArray<PortStub> OfElement(Diagram diagram, Element element)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(element);
        if (element is BranchElement)
        {
            return [];
        }

        ElementGeometry geometry = new(element);
        bool inDiagram = diagram.Elements.Any(candidate => candidate.Id == element.Id);
        return [.. geometry.Ports
            .Where(port => !inDiagram || IsFree(diagram, port.Reference))
            .Select(port =>
            {
                GridPoint start = geometry.PortPosition(port.Reference);
                return new PortStub(port.Reference, start, Outwards(start, port.Side), port.Side);
            })];
    }

    private static bool IsFree(Diagram diagram, PortRef port) => port.Direction == PortDirection.Input
        ? diagram.IncomingWire(port) is null
        : diagram.OutgoingWires(port).IsEmpty;

    private static GridPoint Outwards(GridPoint start, Side side) => side switch
    {
        Side.Left => new GridPoint(start.X - Length, start.Y),
        Side.Right => new GridPoint(start.X + Length, start.Y),
        Side.Top => new GridPoint(start.X, start.Y - Length),
        _ => new GridPoint(start.X, start.Y + Length),
    };
}
