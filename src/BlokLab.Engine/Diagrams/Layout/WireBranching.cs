using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Finds branch points on routed wires and splits their displayed route.</summary>
public static class WireBranching
{
    /// <summary>Finds the nearest grid point on a wire to a cursor position.</summary>
    /// <param name="diagram">Diagram containing the wire endpoints.</param>
    /// <param name="wire">Wire to branch.</param>
    /// <param name="cursor">Cursor position in grid coordinates.</param>
    /// <returns>The branch position, common source path, and remaining destination path.</returns>
    /// <exception cref="ArgumentNullException">The diagram or wire is null.</exception>
    /// <exception cref="ArgumentException">A wire endpoint is not part of the diagram.</exception>
    public static WireBranchRoute FindClosestBranchPoint(Diagram diagram, Wire wire, GridPoint cursor)
    {
        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, wire);
        GridPoint closest = route[0];
        decimal closestDistance = decimal.MaxValue;
        int closestSegment = 0;

        for (int index = 0; index < route.Length - 1; index++)
        {
            GridPoint start = route[index];
            GridPoint end = route[index + 1];
            GridPoint candidate = Project(cursor, start, end);
            decimal distance = SquaredDistance(cursor, candidate);
            if (distance < closestDistance)
            {
                closest = candidate;
                closestDistance = distance;
                closestSegment = index;
            }
        }

        ImmutableArray<GridPoint>.Builder sharedPath = ImmutableArray.CreateBuilder<GridPoint>(closestSegment + 2);
        for (int index = 0; index <= closestSegment; index++)
        {
            sharedPath.Add(route[index]);
        }

        if (sharedPath[^1] != closest)
        {
            sharedPath.Add(closest);
        }

        ImmutableArray<GridPoint>.Builder remainingPath = ImmutableArray.CreateBuilder<GridPoint>(route.Length - closestSegment + 1);
        remainingPath.Add(closest);
        for (int index = closestSegment + 1; index < route.Length; index++)
        {
            if (remainingPath[^1] != route[index])
            {
                remainingPath.Add(route[index]);
            }
        }

        return new WireBranchRoute(closest, sharedPath.ToImmutable(), remainingPath.ToImmutable());
    }

    private static GridPoint Project(GridPoint point, GridPoint start, GridPoint end)
    {
        if (start.X == end.X)
        {
            return new GridPoint(start.X, Math.Clamp(point.Y, Math.Min(start.Y, end.Y), Math.Max(start.Y, end.Y)));
        }

        if (start.Y == end.Y)
        {
            return new GridPoint(Math.Clamp(point.X, Math.Min(start.X, end.X), Math.Max(start.X, end.X)), start.Y);
        }

        throw new ArgumentException("Trasa przewodu musi składać się z odcinków poziomych i pionowych.", nameof(end));
    }

    private static decimal SquaredDistance(GridPoint first, GridPoint second)
    {
        decimal deltaX = (decimal)first.X - second.X;
        decimal deltaY = (decimal)first.Y - second.Y;
        return (deltaX * deltaX) + (deltaY * deltaY);
    }
}
