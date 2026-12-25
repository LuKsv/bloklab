// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Helpers for orthogonal routes given as point lists.</summary>
// Geometria tras przewodów: upraszczanie, nachodzenie, skrzyżowania; klasa statyczna.
public static class RouteGeometry
{
    /// <summary>Removes repeated points and middle points of straight runs; keeps both ends.</summary>
    // Usuwa powtórzone punkty i punkty w środku prostych odcinków.
    public static ImmutableArray<GridPoint> Simplify(IReadOnlyList<GridPoint> points)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(points);
        // Wynik.
        List<GridPoint> result = [];
        // Dla każdego punktu…
        foreach (GridPoint point in points)
        {
            // …taki sam jak ostatni…
            if (result.Count > 0 && result[^1] == point)
            {
                // …pomijamy.
                continue;
            }

            // …na jednej prostej z dwoma ostatnimi…
            if (result.Count >= 2 && IsCollinear(result[^2], result[^1], point))
            {
                // …przesuwamy ostatni…
                result[^1] = point;
                // …dalej.
                continue;
            }

            // …dodajemy.
            result.Add(point);
        }

        // Został jeden punkt z kilku…
        if (result.Count == 1 && points.Count > 1)
        {
            // …podwajamy (trasa zerowej długości).
            result.Add(result[0]);
        }

        // Trasa.
        return [.. result];
    }

    /// <summary>True when some segment of one route lies on a segment of the other with positive length.</summary>
    // Czy dwie trasy mają wspólny odcinek.
    public static bool Overlap(ImmutableArray<GridPoint> first, ImmutableArray<GridPoint> second)
    {
        // Dla każdego odcinka pierwszej…
        for (int i = 0; i + 1 < first.Length; i++)
        {
            // …i drugiej…
            for (int j = 0; j + 1 < second.Length; j++)
            {
                // …nachodzą…
                if (SegmentsOverlap(first[i], first[i + 1], second[j], second[j + 1]))
                {
                    // …tak.
                    return true;
                }
            }
        }

        // Nie.
        return false;
    }

    /// <summary>True when two orthogonal segments are collinear and share a part of positive length.</summary>
    // Czy dwa odcinki leżą na sobie (wspólna część dłuższa niż punkt).
    public static bool SegmentsOverlap(GridPoint a1, GridPoint a2, GridPoint b1, GridPoint b2)
    {
        // Oba poziome w tym samym wierszu…
        if (a1.Y == a2.Y && b1.Y == b2.Y && a1.Y == b1.Y && a1.X != a2.X && b1.X != b2.X)
        {
            // …wspólna część w poziomie.
            return Math.Max(Math.Min(a1.X, a2.X), Math.Min(b1.X, b2.X)) < Math.Min(Math.Max(a1.X, a2.X), Math.Max(b1.X, b2.X));
        }

        // Oba pionowe w tej samej kolumnie…
        if (a1.X == a2.X && b1.X == b2.X && a1.X == b1.X && a1.Y != a2.Y && b1.Y != b2.Y)
        {
            // …wspólna część w pionie.
            return Math.Max(Math.Min(a1.Y, a2.Y), Math.Min(b1.Y, b2.Y)) < Math.Min(Math.Max(a1.Y, a2.Y), Math.Max(b1.Y, b2.Y));
        }

        // Inaczej nie.
        return false;
    }

    /// <summary>The number of places where a segment of one route crosses a segment of the other at a right angle (an end point on the other route is a junction, not a crossing).</summary>
    // Liczba skrzyżowań dwóch tras.
    public static int CrossingCount(ImmutableArray<GridPoint> first, ImmutableArray<GridPoint> second)
    {
        // Licznik.
        int count = 0;
        // Dla każdego odcinka pierwszej…
        for (int i = 0; i + 1 < first.Length; i++)
        {
            // …i drugiej…
            for (int j = 0; j + 1 < second.Length; j++)
            {
                // …krzyżują się…
                if (SegmentsCross(first[i], first[i + 1], second[j], second[j + 1]))
                {
                    // …liczymy.
                    count++;
                }
            }
        }

        // Liczba.
        return count;
    }

    /// <summary>True when a horizontal and a vertical segment meet at a point inside both (not at an end of either).</summary>
    // Czy odcinki krzyżują się pod kątem prostym (we wnętrzu obu).
    public static bool SegmentsCross(GridPoint a1, GridPoint a2, GridPoint b1, GridPoint b2)
    {
        // Pierwszy poziomy, drugi pionowy…
        if (a1.Y == a2.Y && b1.X == b2.X)
        {
            // …punkt wewnątrz obu.
            return Inside(b1.X, a1.X, a2.X) && Inside(a1.Y, b1.Y, b2.Y);
        }

        // Pierwszy pionowy, drugi poziomy…
        if (a1.X == a2.X && b1.Y == b2.Y)
        {
            // …punkt wewnątrz obu.
            return Inside(a1.X, b1.X, b2.X) && Inside(b1.Y, a1.Y, a2.Y);
        }

        // Równoległe: nie.
        return false;
    }

    // Czy liczba leży ściśle między końcami.
    private static bool Inside(int value, int end1, int end2) => value > Math.Min(end1, end2) && value < Math.Max(end1, end2);

    /// <summary>True when an orthogonal segment passes through the inside of a rectangle (running along its edge does not count).</summary>
    // Czy odcinek przechodzi przez wnętrze prostokąta.
    public static bool SegmentCrossesInterior(GridPoint start, GridPoint end, GridRectangle bounds)
    {
        // Poziomy…
        if (start.Y == end.Y)
        {
            // …wiersz wewnątrz i wspólna część kolumn.
            return start.Y > bounds.Y && start.Y < bounds.Bottom
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        // Pionowy…
        if (start.X == end.X)
        {
            // …kolumna wewnątrz i wspólna część wierszy.
            return start.X > bounds.X && start.X < bounds.Right
                && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
        }

        // Inaczej nie.
        return false;
    }

    /// <summary>True when an orthogonal segment lies on an edge of a rectangle for some length (touching a corner or a port does not count).</summary>
    // Czy odcinek biegnie po krawędzi prostokąta.
    public static bool SegmentRunsAlongEdge(GridPoint start, GridPoint end, GridRectangle bounds)
    {
        // Poziomy…
        if (start.Y == end.Y)
        {
            // …po górnej albo dolnej krawędzi.
            return (start.Y == bounds.Y || start.Y == bounds.Bottom)
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        // Pionowy…
        if (start.X == end.X)
        {
            // …po lewej albo prawej krawędzi.
            return (start.X == bounds.X || start.X == bounds.Right)
                && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
        }

        // Inaczej nie.
        return false;
    }

    /// <summary>
    /// True when an orthogonal segment runs alongside an edge of a rectangle, outside it, closer than
    /// <paramref name="gap"/> grid units, for some length (as if it were squeezed against the element).
    /// </summary>
    // Czy odcinek biegnie bliżej krawędzi niż odstęp.
    public static bool SegmentRunsNearEdge(GridPoint start, GridPoint end, GridRectangle bounds, int gap)
    {
        // Poziomy…
        if (start.Y == end.Y && start.X != end.X)
        {
            // …tuż pod albo nad prostokątem.
            return ((start.Y > bounds.Bottom && start.Y < bounds.Bottom + gap) || (start.Y < bounds.Y && start.Y > bounds.Y - gap))
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        // Pionowy…
        if (start.X == end.X && start.Y != end.Y)
        {
            // …tuż obok prostokąta.
            return ((start.X > bounds.Right && start.X < bounds.Right + gap) || (start.X < bounds.X && start.X > bounds.X - gap))
                && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
        }

        // Inaczej nie.
        return false;
    }

    // Czy trzy punkty leżą na jednej prostej w jednym kierunku.
    private static bool IsCollinear(GridPoint a, GridPoint b, GridPoint c) =>
        (a.X == b.X && b.X == c.X && Math.Sign(b.Y - a.Y) == Math.Sign(c.Y - b.Y))
        || (a.Y == b.Y && b.Y == c.Y && Math.Sign(b.X - a.X) == Math.Sign(c.X - b.X));
}
