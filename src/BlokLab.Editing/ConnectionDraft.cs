using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Editing;

/// <summary>The route of the wire that is being pulled out of a port or a wire, shown under the mouse before it is dropped.</summary>
public static class ConnectionDraft
{
    private const int Run = PortStub.Length;

    /// <summary>
    /// The route of a wire pulled out of <paramref name="start"/> to <paramref name="end"/>. When it is held over a port
    /// that can take it (<paramref name="snapped"/>), the route is the one the finished wire would get; otherwise it is an
    /// orthogonal path that leaves the port straight out of its side and ends at the mouse.
    /// </summary>
    /// <param name="diagram">The diagram.</param>
    /// <param name="start">The port the pull began at.</param>
    /// <param name="end">The grid point under the mouse (ignored when <paramref name="snapped"/> is set).</param>
    /// <param name="snapped">The port under the mouse that accepts the wire, or null.</param>
    /// <returns>The route points from the start port to the end.</returns>
    public static ImmutableArray<GridPoint> FromPort(Diagram diagram, PortRef start, GridPoint end, PortRef? snapped)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        Element owner = diagram.Elements.First(element => element.Id == start.ElementId);
        ElementGeometry geometry = new(owner);
        if (snapped is PortRef target)
        {
            (PortRef from, PortRef to) = start.Direction == PortDirection.Output ? (start, target) : (target, start);
            try
            {
                return WireRouter.Route(diagram, new Wire("draft", from, to, [], null));
            }
            catch (ArgumentException)
            {
                // Falls back to the plain path below.
            }
        }

        Side side = geometry.Ports.First(port => port.Reference == start).Side;
        return Orthogonal(geometry.PortPosition(start), side, end);
    }

    /// <summary>The route of a wire pulled out of a point of an existing wire (a new branch) to <paramref name="end"/>.</summary>
    /// <param name="start">The point on the wire where the branch would be.</param>
    /// <param name="end">The grid point under the mouse, or the position of the port that accepts the branch.</param>
    public static ImmutableArray<GridPoint> FromWirePoint(GridPoint start, GridPoint end) => Orthogonal(start, Side.Right, end);

    // Straight out of the side, then across and along: no diagonal lines.
    private static ImmutableArray<GridPoint> Orthogonal(GridPoint start, Side side, GridPoint end)
    {
        List<GridPoint> points = [start];
        bool horizontal = side is Side.Left or Side.Right;
        int direction = side is Side.Right or Side.Bottom ? 1 : -1;
        if (horizontal)
        {
            int span = direction * (end.X - start.X);
            int middle = span >= (2 * Run) ? start.X + ((end.X - start.X) / 2) : start.X + (direction * Run);
            points.Add(new GridPoint(middle, start.Y));
            points.Add(new GridPoint(middle, end.Y));
        }
        else
        {
            int span = direction * (end.Y - start.Y);
            int middle = span >= (2 * Run) ? start.Y + ((end.Y - start.Y) / 2) : start.Y + (direction * Run);
            points.Add(new GridPoint(start.X, middle));
            points.Add(new GridPoint(end.X, middle));
        }

        points.Add(end);
        return Simplify(points);
    }

    // Removes repeated points and points in the middle of a straight run.
    private static ImmutableArray<GridPoint> Simplify(List<GridPoint> points)
    {
        List<GridPoint> result = [];
        foreach (GridPoint point in points)
        {
            if (result.Count > 0 && result[^1] == point)
            {
                continue;
            }

            result.Add(point);
            while (result.Count >= 3 && Collinear(result[^3], result[^2], result[^1]))
            {
                result.RemoveAt(result.Count - 2);
            }
        }

        return [.. result];
    }

    private static bool Collinear(GridPoint a, GridPoint b, GridPoint c) =>
        (a.X == b.X && b.X == c.X) || (a.Y == b.Y && b.Y == c.Y);
}
