// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>The route of the wire that is being pulled out of a port or a wire, shown under the mouse before it is dropped.</summary>
// Podgląd przewodu w trakcie rysowania (od portu do kursora).
public static class ConnectionDraft
{
    // Długość odcinka wychodzącego z portu.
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
    // Linia od portu do kursora albo, przy przyciągnięciu, prawdziwa trasa do portu.
    public static ImmutableArray<GridPoint> FromPort(Diagram diagram, PortRef start, GridPoint end, PortRef? snapped)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Element, z którego wychodzi przewód.
        Element owner = diagram.Elements.First(element => element.Id == start.ElementId);
        // Jego geometria.
        ElementGeometry geometry = new(owner);
        // Przyciągnięty port…
        if (snapped is PortRef target)
        {
            // …ustalamy kierunek: zawsze od wyjścia do wejścia…
            (PortRef from, PortRef to) = start.Direction == PortDirection.Output ? (start, target) : (target, start);
            // …próbujemy poprowadzić przewód…
            try
            {
                // …tak jak prawdziwy.
                return WireRouter.Route(diagram, new Wire("draft", from, to, [], null));
            }
            // Nie da się…
            catch (ArgumentException)
            {
                // Falls back to the plain path below.
            }
        }

        // Strona elementu, z której wychodzi port.
        Side side = geometry.Ports.First(port => port.Reference == start).Side;
        // Prosta linia z kątami prostymi do kursora.
        return Orthogonal(geometry.PortPosition(start), side, end);
    }

    /// <summary>The route of a wire pulled out of a point of an existing wire (a new branch) to <paramref name="end"/>.</summary>
    /// <param name="start">The point on the wire where the branch would be.</param>
    /// <param name="end">The grid point under the mouse, or the position of the port that accepts the branch.</param>
    // Podgląd od punktu na przewodzie (rozgałęzienie).
    public static ImmutableArray<GridPoint> FromWirePoint(GridPoint start, GridPoint end) => Orthogonal(start, Side.Right, end);

    // Straight out of the side, then across and along: no diagonal lines.
    private static ImmutableArray<GridPoint> Orthogonal(GridPoint start, Side side, GridPoint end)
    {
        // Lista punktów od początku.
        List<GridPoint> points = [start];
        // Czy port jest z lewej albo z prawej.
        bool horizontal = side is Side.Left or Side.Right;
        // Kierunek wyjścia (+1 albo −1).
        int direction = side is Side.Right or Side.Bottom ? 1 : -1;
        // W poziomie…
        if (horizontal)
        {
            // …odległość w kierunku wyjścia…
            int span = direction * (end.X - start.X);
            // …załamanie w połowie albo zaraz za portem…
            int middle = span >= (2 * Run) ? start.X + ((end.X - start.X) / 2) : start.X + (direction * Run);
            // …punkt załamania…
            points.Add(new GridPoint(middle, start.Y));
            // …drugi punkt na wysokości kursora.
            points.Add(new GridPoint(middle, end.Y));
        }
        // W pionie…
        else
        {
            // …odległość w kierunku wyjścia…
            int span = direction * (end.Y - start.Y);
            // …załamanie w połowie albo zaraz za portem…
            int middle = span >= (2 * Run) ? start.Y + ((end.Y - start.Y) / 2) : start.Y + (direction * Run);
            // …punkt załamania…
            points.Add(new GridPoint(start.X, middle));
            // …drugi punkt w kolumnie kursora.
            points.Add(new GridPoint(end.X, middle));
        }

        // Koniec przy kursorze.
        points.Add(end);
        // Usuwamy zbędne punkty.
        return Simplify(points);
    }

    // Removes repeated points and points in the middle of a straight run.
    private static ImmutableArray<GridPoint> Simplify(List<GridPoint> points)
    {
        // Lista wyniku.
        List<GridPoint> result = [];
        // Dla każdego punktu…
        foreach (GridPoint point in points)
        {
            // …powtórzony…
            if (result.Count > 0 && result[^1] == point)
            {
                // …pomijamy.
                continue;
            }

            // Dodajemy.
            result.Add(point);
            // Trzy punkty na jednej prostej…
            while (result.Count >= 3 && Collinear(result[^3], result[^2], result[^1]))
            {
                // …środkowy jest zbędny.
                result.RemoveAt(result.Count - 2);
            }
        }

        // Wynik.
        return [.. result];
    }

    // Czy trzy punkty leżą na jednej prostej poziomej albo pionowej.
    private static bool Collinear(GridPoint a, GridPoint b, GridPoint c) =>
        (a.X == b.X && b.X == c.X) || (a.Y == b.Y && b.Y == c.Y);
}
