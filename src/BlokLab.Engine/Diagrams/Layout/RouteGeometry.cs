using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Helpers for orthogonal routes given as point lists.</summary>
public static class RouteGeometry
{
    /// <summary>Removes repeated points and middle points of straight runs; keeps both ends.</summary>
    public static ImmutableArray<GridPoint> Simplify(IReadOnlyList<GridPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        List<GridPoint> result = [];
        foreach (GridPoint point in points)
        {
            if (result.Count > 0 && result[^1] == point)
            {
                continue;
            }

            if (result.Count >= 2 && IsCollinear(result[^2], result[^1], point))
            {
                result[^1] = point;
                continue;
            }

            result.Add(point);
        }

        if (result.Count == 1 && points.Count > 1)
        {
            result.Add(result[0]);
        }

        return [.. result];
    }

    /// <summary>True when some segment of one route lies on a segment of the other with positive length.</summary>
    public static bool Overlap(ImmutableArray<GridPoint> first, ImmutableArray<GridPoint> second)
    {
        for (int i = 0; i + 1 < first.Length; i++)
        {
            for (int j = 0; j + 1 < second.Length; j++)
            {
                if (SegmentsOverlap(first[i], first[i + 1], second[j], second[j + 1]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>True when two orthogonal segments are collinear and share a part of positive length.</summary>
    public static bool SegmentsOverlap(GridPoint a1, GridPoint a2, GridPoint b1, GridPoint b2)
    {
        if (a1.Y == a2.Y && b1.Y == b2.Y && a1.Y == b1.Y && a1.X != a2.X && b1.X != b2.X)
        {
            return Math.Max(Math.Min(a1.X, a2.X), Math.Min(b1.X, b2.X)) < Math.Min(Math.Max(a1.X, a2.X), Math.Max(b1.X, b2.X));
        }

        if (a1.X == a2.X && b1.X == b2.X && a1.X == b1.X && a1.Y != a2.Y && b1.Y != b2.Y)
        {
            return Math.Max(Math.Min(a1.Y, a2.Y), Math.Min(b1.Y, b2.Y)) < Math.Min(Math.Max(a1.Y, a2.Y), Math.Max(b1.Y, b2.Y));
        }

        return false;
    }

    /// <summary>The number of places where a segment of one route crosses a segment of the other at a right angle (an end point on the other route is a junction, not a crossing).</summary>
    public static int CrossingCount(ImmutableArray<GridPoint> first, ImmutableArray<GridPoint> second)
    {
        int count = 0;
        for (int i = 0; i + 1 < first.Length; i++)
        {
            for (int j = 0; j + 1 < second.Length; j++)
            {
                if (SegmentsCross(first[i], first[i + 1], second[j], second[j + 1]))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>True when a horizontal and a vertical segment meet at a point inside both (not at an end of either).</summary>
    public static bool SegmentsCross(GridPoint a1, GridPoint a2, GridPoint b1, GridPoint b2)
    {
        if (a1.Y == a2.Y && b1.X == b2.X)
        {
            return Inside(b1.X, a1.X, a2.X) && Inside(a1.Y, b1.Y, b2.Y);
        }

        if (a1.X == a2.X && b1.Y == b2.Y)
        {
            return Inside(a1.X, b1.X, b2.X) && Inside(b1.Y, a1.Y, a2.Y);
        }

        return false;
    }

    private static bool Inside(int value, int end1, int end2) => value > Math.Min(end1, end2) && value < Math.Max(end1, end2);

    /// <summary>True when an orthogonal segment passes through the inside of a rectangle (running along its edge does not count).</summary>
    public static bool SegmentCrossesInterior(GridPoint start, GridPoint end, GridRectangle bounds)
    {
        if (start.Y == end.Y)
        {
            return start.Y > bounds.Y && start.Y < bounds.Bottom
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        if (start.X == end.X)
        {
            return start.X > bounds.X && start.X < bounds.Right
                && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
        }

        return false;
    }

    /// <summary>True when an orthogonal segment lies on an edge of a rectangle for some length (touching a corner or a port does not count).</summary>
    public static bool SegmentRunsAlongEdge(GridPoint start, GridPoint end, GridRectangle bounds)
    {
        if (start.Y == end.Y)
        {
            return (start.Y == bounds.Y || start.Y == bounds.Bottom)
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        if (start.X == end.X)
        {
            return (start.X == bounds.X || start.X == bounds.Right)
                && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
        }

        return false;
    }

    /// <summary>
    /// True when an orthogonal segment runs alongside an edge of a rectangle, outside it, closer than
    /// <paramref name="gap"/> grid units, for some length (as if it were squeezed against the element).
    /// </summary>
    public static bool SegmentRunsNearEdge(GridPoint start, GridPoint end, GridRectangle bounds, int gap)
    {
        if (start.Y == end.Y && start.X != end.X)
        {
            return ((start.Y > bounds.Bottom && start.Y < bounds.Bottom + gap) || (start.Y < bounds.Y && start.Y > bounds.Y - gap))
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        if (start.X == end.X && start.Y != end.Y)
        {
            return ((start.X > bounds.Right && start.X < bounds.Right + gap) || (start.X < bounds.X && start.X > bounds.X - gap))
                && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
        }

        return false;
    }

    private static bool IsCollinear(GridPoint a, GridPoint b, GridPoint c) =>
        (a.X == b.X && b.X == c.X && Math.Sign(b.Y - a.Y) == Math.Sign(c.Y - b.Y))
        || (a.Y == b.Y && b.Y == c.Y && Math.Sign(b.X - a.X) == Math.Sign(c.X - b.X));
}
