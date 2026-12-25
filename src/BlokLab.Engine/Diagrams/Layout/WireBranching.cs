// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Finds branch points on routed wires and splits their displayed route.</summary>
// Rozgałęzienie przewodu w miejscu kursora; klasa statyczna.
public static class WireBranching
{
    /// <summary>Finds the nearest grid point on a wire to a cursor position.</summary>
    /// <param name="diagram">Diagram containing the wire endpoints.</param>
    /// <param name="wire">Wire to branch.</param>
    /// <param name="cursor">Cursor position in grid coordinates.</param>
    /// <returns>The branch position, common source path, and remaining destination path.</returns>
    /// <exception cref="ArgumentNullException">The diagram or wire is null.</exception>
    /// <exception cref="ArgumentException">A wire endpoint is not part of the diagram.</exception>
    // Najbliższy kursora punkt przewodu i podział trasy.
    public static WireBranchRoute FindClosestBranchPoint(Diagram diagram, Wire wire, GridPoint cursor)
    {
        // Trasa.
        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, wire);
        // Najbliższy punkt.
        GridPoint closest = route[0];
        // Jego odległość.
        decimal closestDistance = decimal.MaxValue;
        // Numer odcinka.
        int closestSegment = 0;

        // Dla każdego odcinka…
        for (int index = 0; index < route.Length - 1; index++)
        {
            // …początek…
            GridPoint start = route[index];
            // …koniec…
            GridPoint end = route[index + 1];
            // …rzut kursora…
            GridPoint candidate = Project(cursor, start, end);
            // …odległość…
            decimal distance = SquaredDistance(cursor, candidate);
            // …bliżej…
            if (distance < closestDistance)
            {
                // …punkt…
                closest = candidate;
                // …odległość…
                closestDistance = distance;
                // …odcinek.
                closestSegment = index;
            }
        }

        // Część wspólna.
        ImmutableArray<GridPoint>.Builder sharedPath = ImmutableArray.CreateBuilder<GridPoint>(closestSegment + 2);
        // Punkty do odcinka…
        for (int index = 0; index <= closestSegment; index++)
        {
            // …dodajemy.
            sharedPath.Add(route[index]);
        }

        // Kończy się przed punktem…
        if (sharedPath[^1] != closest)
        {
            // …dodajemy punkt.
            sharedPath.Add(closest);
        }

        // Reszta trasy.
        ImmutableArray<GridPoint>.Builder remainingPath = ImmutableArray.CreateBuilder<GridPoint>(route.Length - closestSegment + 1);
        // Od punktu…
        remainingPath.Add(closest);
        // …dalsze punkty…
        for (int index = closestSegment + 1; index < route.Length; index++)
        {
            // …bez powtórzeń…
            if (remainingPath[^1] != route[index])
            {
                // …dodajemy.
                remainingPath.Add(route[index]);
            }
        }

        // Wynik.
        return new WireBranchRoute(closest, sharedPath.ToImmutable(), remainingPath.ToImmutable());
    }

    // Rzut punktu na odcinek poziomy albo pionowy.
    private static GridPoint Project(GridPoint point, GridPoint start, GridPoint end)
    {
        // Pionowy…
        if (start.X == end.X)
        {
            // …rzut.
            return new GridPoint(start.X, Math.Clamp(point.Y, Math.Min(start.Y, end.Y), Math.Max(start.Y, end.Y)));
        }

        // Poziomy…
        if (start.Y == end.Y)
        {
            // …rzut.
            return new GridPoint(Math.Clamp(point.X, Math.Min(start.X, end.X), Math.Max(start.X, end.X)), start.Y);
        }

        // Ukośny: błąd.
        throw new ArgumentException("Trasa przewodu musi składać się z odcinków poziomych i pionowych.", nameof(end));
    }

    // Kwadrat odległości.
    private static decimal SquaredDistance(GridPoint first, GridPoint second)
    {
        // Różnica kolumn.
        decimal deltaX = (decimal)first.X - second.X;
        // Różnica wierszy.
        decimal deltaY = (decimal)first.Y - second.Y;
        // Kwadrat odległości.
        return (deltaX * deltaX) + (deltaY * deltaY);
    }
}
