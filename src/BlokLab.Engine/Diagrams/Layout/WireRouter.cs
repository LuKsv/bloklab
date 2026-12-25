// Kolekcje niezmienne i słabe odwołania do pamięci tras.
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Creates orthogonal, grid-aligned routes for diagram wires.</summary>
// Prowadzenie przewodów (D20: bez nakładania i bez przechodzenia przez elementy); klasa statyczna.
public static class WireRouter
{
    // Odstęp torów.
    private const int TrackSpacing = 2;
    // Limit prób toru.
    private const int MaximumTrackAttempts = 64;

    // A route without crossings may be at most this many times longer than one with crossings.
    private const int DetourFactor = 2;

    // A wire alongside a block keeps at least one cell of the grid (two units) from it.
    private const int BlockClearance = 2;
    // Pamięć tras dla schematu (znika razem ze schematem).
    private static readonly ConditionalWeakTable<Diagram, ImmutableDictionary<string, ImmutableArray<GridPoint>>> Cache = new();

    /// <summary>Routes a wire between its element ports using straight, L, Z, or feedback U geometry.</summary>
    /// <param name="diagram">Diagram containing the wire's endpoint elements.</param>
    /// <param name="wire">Wire to route.</param>
    /// <returns>Ordered route points, including the source and destination port positions.</returns>
    /// <remarks>
    /// Wires of <paramref name="diagram"/> get the route from <see cref="RouteAll"/>, so feedback tracks do not overlap;
    /// a wire that is not part of the diagram (for example a preview) is routed on its own.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The diagram or wire is null.</exception>
    /// <exception cref="ArgumentException">An endpoint element or port is not part of the diagram.</exception>
    // Trasa jednego przewodu.
    public static ImmutableArray<GridPoint> Route(Diagram diagram, Wire wire)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Przewód nie może być null.
        ArgumentNullException.ThrowIfNull(wire);
        // Przewód ze schematu…
        if (diagram.Wires.Contains(wire) && RouteAll(diagram).TryGetValue(wire.Id, out ImmutableArray<GridPoint> route))
        {
            // …trasa z pamięci.
            return route;
        }

        // Inaczej plan…
        WirePlan plan = Plan(diagram, wire);
        // …przeszkody…
        ElementGeometry[] obstacles = Obstacles(diagram);
        // …trasa z torem albo stała.
        return plan.UsesTrack
            ? ChooseTrack(diagram, wire, plan, plan.DefaultTrack, obstacles, routes: null)
            : ChooseFixed(plan, obstacles, wire);
    }

    /// <summary>
    /// Routes every wire of the diagram. Feedback tracks get separate levels below (or, for inputs from the top, above)
    /// the main path: inner loops closer to it, outer loops further away, and no track lies on another wire.
    /// </summary>
    /// <param name="diagram">Diagram to route.</param>
    /// <returns>Route points by wire id.</returns>
    // Trasy wszystkich przewodów schematu (z pamięci).
    public static ImmutableDictionary<string, ImmutableArray<GridPoint>> RouteAll(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Liczymy raz na schemat.
        return Cache.GetValue(diagram, Compute);
    }

    // Liczy trasy wszystkich przewodów.
    private static ImmutableDictionary<string, ImmutableArray<GridPoint>> Compute(Diagram diagram)
    {
        // Plany.
        Dictionary<string, WirePlan> plans = new(StringComparer.Ordinal);
        // Trasy.
        Dictionary<string, ImmutableArray<GridPoint>> routes = new(StringComparer.Ordinal);
        // Przeszkody.
        ElementGeometry[] obstacles = Obstacles(diagram);
        // Dla każdego przewodu…
        foreach (Wire wire in diagram.Wires)
        {
            // …plan…
            WirePlan plan = Plan(diagram, wire);
            // …zapamiętujemy…
            plans.Add(wire.Id, plan);
            // …bez toru…
            if (!plan.UsesTrack)
            {
                // …trasa stała.
                routes.Add(wire.Id, ChooseFixed(plan, obstacles, wire));
            }
        }

        // Inner loops (shorter tracks) first; ties in diagram order, so the result is deterministic.
        Wire[] trackWires = [.. diagram.Wires
            .Where(wire => plans[wire.Id].UsesTrack)
            .Select((wire, index) => (wire, index))
            .OrderBy(item => plans[item.wire.Id].Span)
            .ThenBy(item => item.index)
            .Select(item => item.wire)];
        // Dla każdego przewodu z torem…
        foreach (Wire wire in trackWires)
        {
            // …plan…
            WirePlan plan = plans[wire.Id];
            // …pierwszy wolny tor…
            int track = FirstTrackBeyondNested(diagram, plan, routes);
            // …trasa.
            routes.Add(wire.Id, ChooseTrack(diagram, wire, plan, track, obstacles, routes));
        }

        // Naprawiamy konflikty.
        RepairConflicts(diagram, plans, routes, obstacles);
        // Trasy.
        return routes.ToImmutableDictionary(StringComparer.Ordinal);
    }

    // The main drawing rule: no wire lies on another wire or runs through an element. A wire that still does is searched anew on the grid.
    private static void RepairConflicts(
        Diagram diagram,
        Dictionary<string, WirePlan> plans,
        Dictionary<string, ImmutableArray<GridPoint>> routes,
        ElementGeometry[] obstacles)
    {
        // Prostokąty przeszkód.
        GridRectangle[] boxes = [.. obstacles.Select(obstacle => obstacle.Bounds)];
        // Prawa granica.
        int? rightLimit = RightLimit(diagram);
        // Lewy brzeg schematu.
        int left = boxes.Length == 0 ? 0 : boxes.Min(box => box.X);
        // Prawy brzeg.
        int right = boxes.Length == 0 ? 0 : boxes.Max(box => box.Right);
        // Najwyżej 3 przejścia…
        for (int pass = 0; pass < 3; pass++)
        {
            // …czy coś zmieniono…
            bool changed = false;
            // …dla każdego przewodu…
            foreach (Wire wire in diagram.Wires)
            {
                // …plan…
                WirePlan plan = plans[wire.Id];
                // …ustawiony ręcznie…
                if (plan.IsManual)
                {
                    // …zostaje.
                    continue;
                }

                // …nakłada się albo przechodzi przez element…
                bool hard = HasConflict(diagram, wire, routes[wire.Id], routes, obstacles);
                // …krzyżuje się…
                bool crossing = CrossingsOf(diagram, wire, routes[wire.Id], routes) > 0;
                // …bez problemu…
                if (!hard && !crossing)
                {
                    // …dalej.
                    continue;
                }

                // …inne trasy…
                ImmutableArray<GridPoint>[] others = [.. diagram.Wires
                    .Where(other => other.Id != wire.Id && other.From != wire.From)
                    .Select(other => routes[other.Id])];
                // …końce…
                Endpoints ends = plan.Ends;
                // …przeszkody bez końców przewodu…
                ElementGeometry[] unconnected = [.. obstacles.Where(obstacle => obstacle.Element.Id != wire.From.ElementId && obstacle.Element.Id != wire.To.ElementId)];
                // …bloki.
                GridRectangle[] blocks = [.. unconnected.Where(obstacle => obstacle.Element is BlockElement).Select(obstacle => obstacle.Bounds)];
                // The names written above the other blocks are closed to the wire like the elements.
                GridRectangle[] closed = [.. boxes, .. unconnected.Select(obstacle => obstacle.NameBounds).OfType<GridRectangle>()];
                // First a route that crosses nothing; only a wire that overlaps or runs through an element settles for crossings.
                ImmutableArray<GridPoint>? found = WireSearch.Find(ends.Start, ends.SourceIsPoint ? null : ends.SourceSide, ends.End, ends.DestinationSide, closed, others, allowCrossings: false, blocks, rightLimit);
                // Trasa ze skrzyżowaniami, gdy trzeba.
                ImmutableArray<GridPoint>? across = hard
                    ? WireSearch.Find(ends.Start, ends.SourceIsPoint ? null : ends.SourceSide, ends.End, ends.DestinationSide, closed, others, allowCrossings: true, blocks, rightLimit)
                    : routes[wire.Id];

                // A route round the whole diagram (out past its first or last element) is worse than a crossing at a right angle.
                if (found is { } free && across is { } shorter && free.Any(point => point.X < left || point.X > right) && Length(free) > DetourFactor * Length(shorter))
                {
                    // Odrzucamy objazd.
                    found = null;
                }

                // Without crossings the wire would still be squeezed against a block or run through one: a crossing is better.
                if (hard && found is { } still && CrossesElement(still, obstacles, wire) && across is { } clear && !CrossesElement(clear, obstacles, wire))
                {
                    // Bierzemy krótszą ze skrzyżowaniem.
                    found = clear;
                }

                // Brak trasy, a jest problem…
                if (found is null && hard)
                {
                    // …ze skrzyżowaniem.
                    found = across;
                }

                // Lepsza trasa…
                if (found is { } route && !route.SequenceEqual(routes[wire.Id]) && (hard || CrossingsOf(diagram, wire, route, routes) < CrossingsOf(diagram, wire, routes[wire.Id], routes)))
                {
                    // …podmieniamy…
                    routes[wire.Id] = route;
                    // …zmieniono.
                    changed = true;
                }
            }

            // Bez zmian…
            if (!changed)
            {
                // …koniec.
                break;
            }
        }
    }

    // The crossings of the route with the wires that carry other signals (wires from one port share the way to their branch).
    private static int CrossingsOf(Diagram diagram, Wire wire, ImmutableArray<GridPoint> route, Dictionary<string, ImmutableArray<GridPoint>> routes) =>
        diagram.Wires
            .Where(other => other.Id != wire.Id && other.From != wire.From)
            .Sum(other => RouteGeometry.CrossingCount(route, routes[other.Id]));

    // Czy trasa przechodzi przez element albo leży na innym przewodzie.
    private static bool HasConflict(
        Diagram diagram,
        Wire wire,
        ImmutableArray<GridPoint> route,
        Dictionary<string, ImmutableArray<GridPoint>> routes,
        ElementGeometry[] obstacles) =>
        CrossesElement(route, obstacles, wire) || OverlapsOtherWire(diagram, wire, route, routes);

    // Moves the track away from the main path until it neither lies on another wire nor crosses an element.
    private static ImmutableArray<GridPoint> ChooseTrack(
        Diagram diagram,
        Wire wire,
        WirePlan plan,
        int firstTrack,
        ElementGeometry[] obstacles,
        Dictionary<string, ImmutableArray<GridPoint>>? routes)
    {
        // Pierwsza trasa bez elementów.
        ImmutableArray<GridPoint>? firstClearOfElements = null;
        // Kolejne tory…
        for (int attempt = 0; attempt < MaximumTrackAttempts; attempt++)
        {
            // …trasa na torze…
            ImmutableArray<GridPoint> route = plan.Build(checked(firstTrack + (attempt * plan.Direction * TrackSpacing)));
            // …przez element…
            if (CrossesElement(route, obstacles, wire))
            {
                // …dalej.
                continue;
            }

            // …zapamiętujemy pierwszą bez elementów…
            firstClearOfElements ??= route;
            // …bez nakładania…
            if (routes is null || !OverlapsOtherWire(diagram, wire, route, routes))
            {
                // …zwracamy.
                return route;
            }
        }

        // Pierwsza bez elementów albo domyślna.
        return firstClearOfElements ?? plan.Build(firstTrack);
    }

    // Keeps the simple shape when it is clear; otherwise tries shifted middles, then detours below and above.
    // A route set by the user is never changed.
    private static ImmutableArray<GridPoint> ChooseFixed(WirePlan plan, ElementGeometry[] obstacles, Wire wire)
    {
        // Prosty kształt.
        ImmutableArray<GridPoint> preferred = plan.Build(0);
        // Ręczny albo bez elementów…
        if (plan.IsManual || !CrossesElement(preferred, obstacles, wire))
        {
            // …zostaje.
            return preferred;
        }

        // Dla każdej innej…
        foreach (ImmutableArray<GridPoint> candidate in plan.Alternatives())
        {
            // …bez elementów…
            if (!CrossesElement(candidate, obstacles, wire))
            {
                // …zwracamy.
                return candidate;
            }
        }

        // Nic lepszego.
        return preferred;
    }

    // Długość trasy.
    private static int Length(ImmutableArray<GridPoint> route)
    {
        // Suma.
        int length = 0;
        // Dla każdego odcinka…
        for (int index = 0; index + 1 < route.Length; index++)
        {
            // …długość.
            length = checked(length + Math.Abs(route[index + 1].X - route[index].X) + Math.Abs(route[index + 1].Y - route[index].Y));
        }

        // Długość.
        return length;
    }

    // Wires do not go round the output: they stay left of the rightmost output (a column short of it).
    private static int? RightLimit(Diagram diagram)
    {
        // Lewe krawędzie wyjść.
        int[] outputs = [.. diagram.Elements.OfType<OutputElement>().Select(output => new ElementGeometry(output).Bounds.X)];
        // Kolumna przed najdalszym wyjściem.
        return outputs.Length == 0 ? null : checked(outputs.Max() - 1);
    }

    // Przeszkody: elementy poza rozgałęzieniami.
    private static ElementGeometry[] Obstacles(Diagram diagram) =>
        [.. diagram.Elements.Where(element => element is not BranchElement).Select(element => new ElementGeometry(element))];

    /// <summary>
    /// True when some segment of the route passes through the inside of an element, runs along the edge of a block the
    /// wire does not connect (there it would look like part of the block) or closer than a cell to it, or crosses the name
    /// written above such a block.
    /// </summary>
    // Czy trasa przechodzi przez element (albo biegnie za blisko bloku lub nazwy).
    private static bool CrossesElement(ImmutableArray<GridPoint> route, ElementGeometry[] obstacles, Wire wire)
    {
        // Dla każdego odcinka…
        for (int index = 0; index + 1 < route.Length; index++)
        {
            // …dla każdej przeszkody…
            foreach (ElementGeometry obstacle in obstacles)
            {
                // …nie koniec przewodu…
                bool other = obstacle.Element.Id != wire.From.ElementId && obstacle.Element.Id != wire.To.ElementId;
                // …wnętrze, krawędź, bliskość bloku, nazwa…
                if (RouteGeometry.SegmentCrossesInterior(route[index], route[index + 1], obstacle.Bounds)
                    || (other && obstacle.Element is BlockElement && RouteGeometry.SegmentRunsAlongEdge(route[index], route[index + 1], obstacle.Bounds))
                    || (other && obstacle.Element is BlockElement && RouteGeometry.SegmentRunsNearEdge(route[index], route[index + 1], obstacle.Bounds, BlockClearance))
                    || (other && obstacle.NameBounds is { } name && RouteGeometry.SegmentCrossesInterior(route[index], route[index + 1], name)))
                {
                    // …tak.
                    return true;
                }
            }
        }

        // Nie.
        return false;
    }

    // A track is placed beyond every element and route nested within its horizontal span on the same side of the main path.
    private static int FirstTrackBeyondNested(Diagram diagram, WirePlan plan, Dictionary<string, ImmutableArray<GridPoint>> routes)
    {
        // Tor domyślny.
        int track = plan.DefaultTrack;
        // Lewy koniec toru.
        int left = plan.TrackLeft;
        // Prawy koniec.
        int right = plan.TrackRight;
        // Krawędź.
        int edge = plan.TrackEdge;
        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …prostokąt…
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            // …wewnątrz zakresu toru…
            if (bounds.X > left && bounds.Right < right)
            {
                // …tor dalej od elementu.
                track = plan.Direction > 0
                    ? bounds.Y > edge ? Math.Max(track, checked(bounds.Bottom + TrackSpacing)) : track
                    : bounds.Bottom < edge ? Math.Min(track, checked(bounds.Y - TrackSpacing)) : track;
            }
        }

        // Dla każdej trasy…
        foreach (ImmutableArray<GridPoint> route in routes.Values)
        {
            // …wewnątrz zakresu…
            if (route.All(point => point.X >= left && point.X <= right))
            {
                // …tor dalej od trasy.
                track = plan.Direction > 0
                    ? route.Any(point => point.Y > edge) ? Math.Max(track, checked(route.Max(point => point.Y) + TrackSpacing)) : track
                    : route.Any(point => point.Y < edge) ? Math.Min(track, checked(route.Min(point => point.Y) - TrackSpacing)) : track;
            }
        }

        // Tor.
        return track;
    }

    // Czy trasa leży na innym przewodzie.
    private static bool OverlapsOtherWire(Diagram diagram, Wire wire, ImmutableArray<GridPoint> route, Dictionary<string, ImmutableArray<GridPoint>> routes)
    {
        // Dla każdego przewodu…
        foreach (Wire other in diagram.Wires)
        {
            // Wires from the same port carry the same signal and may share the segment up to their branch point.
            if (other.Id == wire.Id || other.From == wire.From || !routes.TryGetValue(other.Id, out ImmutableArray<GridPoint> otherRoute))
            {
                // …pomijamy.
                continue;
            }

            // …nakładają się…
            if (RouteGeometry.Overlap(route, otherRoute))
            {
                // …tak.
                return true;
            }
        }

        // Nie.
        return false;
    }

    // Plan trasy przewodu.
    private static WirePlan Plan(Diagram diagram, Wire wire)
    {
        // Źródło.
        Element? source = diagram.Elements.FirstOrDefault(element => element.Id == wire.From.ElementId);
        // Cel.
        Element? destination = diagram.Elements.FirstOrDefault(element => element.Id == wire.To.ElementId);
        // Brak któregoś…
        if (source is null || destination is null)
        {
            // …błąd.
            throw new ArgumentException("Przewód musi łączyć elementy należące do schematu.", nameof(wire));
        }

        // Geometria źródła.
        ElementGeometry sourceGeometry = new(source);
        // Geometria celu.
        ElementGeometry destinationGeometry = new(destination);
        // Początek.
        GridPoint start = sourceGeometry.PortPosition(wire.From);
        // Koniec.
        GridPoint end = destinationGeometry.PortPosition(wire.To);
        // Strona źródła.
        Side sourceSide = sourceGeometry.Ports.Single(port => port.Reference == wire.From).Side;
        // Strona celu.
        Side destinationSide = destinationGeometry.Ports.Single(port => port.Reference == wire.To).Side;
        // Czy źródło to rozgałęzienie.
        bool sourceIsPoint = source is BranchElement;

        // Końce.
        Endpoints ends = new(start, end, sourceSide, destinationSide, sourceIsPoint);
        // Są punkty ustawione ręcznie…
        if (!wire.Waypoints.IsDefaultOrEmpty)
        {
            // …plan ręczny.
            return WirePlan.Manual(ManualPoints(wire.Waypoints, ends), ends);
        }

        // W jednym wierszu, oba poziome…
        if (start.Y == end.Y && IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            // …prosta.
            return WirePlan.Fixed([start, end], ends);
        }

        // W jednej kolumnie, oba pionowe…
        if (start.X == end.X && IsVertical(sourceSide) && IsVertical(destinationSide))
        {
            // …prosta.
            return WirePlan.Fixed([start, end], ends);
        }

        // Do sumatora wstecz…
        if (destination is SumElement && end.X <= start.X)
        {
            // …sprzężenie zwrotne.
            return PlanFeedback(start, end, sourceSide, destinationSide, sourceIsPoint);
        }

        // A branch is a point on a wire: towards another row it leaves vertically instead of running along that wire.
        if (sourceIsPoint && start.Y != end.Y && IsHorizontal(destinationSide)
            && ((end.X < start.X && destinationSide == Side.Right) || (end.X > start.X && destinationSide == Side.Left)))
        {
            // Z rozgałęzienia pionowo, potem poziomo.
            return WirePlan.Fixed([start, new GridPoint(start.X, end.Y), end], ends);
        }

        // From a branch point into a top or bottom input in another row: vertical, across between the rows, vertical.
        if (sourceIsPoint && IsVertical(destinationSide) && start.X != end.X && start.Y != end.Y)
        {
            // Wiersz pośrodku.
            int betweenRows = (int)(((long)start.Y + end.Y) / 2);
            // Pionowo, poziomo, pionowo.
            return WirePlan.Fixed([start, new GridPoint(start.X, betweenRows), new GridPoint(end.X, betweenRows), end], ends);
        }

        // Oba poziome…
        if (IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            // …kolumna pośrodku…
            int middleX = (int)(((long)start.X + end.X) / 2);
            // …poziomo, pionowo, poziomo.
            return WirePlan.Fixed([start, new GridPoint(middleX, start.Y), new GridPoint(middleX, end.Y), end], ends);
        }

        // Pionowe źródło, poziomy cel…
        if (IsVertical(sourceSide) && IsHorizontal(destinationSide))
        {
            // …L.
            return WirePlan.Fixed([start, new GridPoint(start.X, end.Y), end], ends);
        }

        // Poziome źródło, pionowy cel…
        if (IsHorizontal(sourceSide) && IsVertical(destinationSide))
        {
            // …L.
            return WirePlan.Fixed([start, new GridPoint(end.X, start.Y), end], ends);
        }

        // Oba pionowe: wiersz pośrodku…
        int middleY = (int)(((long)start.Y + end.Y) / 2);
        // …pionowo, poziomo, pionowo.
        return WirePlan.Fixed([start, new GridPoint(start.X, middleY), new GridPoint(end.X, middleY), end], ends);
    }

    // Plan sprzężenia zwrotnego (tor pod albo nad torem głównym).
    private static WirePlan PlanFeedback(GridPoint start, GridPoint end, Side sourceSide, Side destinationSide, bool sourceIsPoint)
    {
        // From a reversed block below (or above) the sum straight into its bottom (or top) input: an L is enough.
        if (sourceSide == Side.Left
            && ((destinationSide == Side.Bottom && start.Y > end.Y) || (destinationSide == Side.Top && start.Y < end.Y)))
        {
            // Kształt L.
            return WirePlan.Fixed([start, new GridPoint(end.X, start.Y), end], new Endpoints(start, end, sourceSide, destinationSide, sourceIsPoint));
        }

        // W dół albo w górę.
        int direction = destinationSide == Side.Top ? -1 : 1;
        // Into a top or bottom input the track runs just beyond that input; into a side input it runs below both ends.
        int edge = destinationSide is Side.Top or Side.Bottom ? end.Y : Math.Max(start.Y, end.Y);
        // Tor domyślny.
        int defaultTrack = checked(edge + (direction * TrackSpacing));
        // Kolumna wyjścia ze źródła.
        int exitX = sourceIsPoint ? start.X : sourceSide == Side.Left ? checked(start.X - TrackSpacing) : checked(start.X + TrackSpacing);
        // Kolumna dojścia do celu…
        int approachX = destinationSide switch
        {
            // …lewe wejście…
            Side.Left => checked(end.X - TrackSpacing),
            // …prawe…
            Side.Right => checked(end.X + TrackSpacing),
            // …górne lub dolne…
            Side.Top or Side.Bottom => end.X,
            // …nieznane: błąd.
            _ => throw new ArgumentOutOfRangeException(nameof(destinationSide), destinationSide, "Strona portu jest nieobsługiwana."),
        };

        // Plan z torem: trasa przez sześć punktów.
        return new WirePlan(
            track => RouteGeometry.Simplify([
                start,
                new GridPoint(exitX, start.Y),
                new GridPoint(exitX, track),
                new GridPoint(approachX, track),
                new GridPoint(approachX, end.Y),
                end,
            ]),
            UsesTrack: true,
            defaultTrack,
            direction,
            edge,
            Math.Min(exitX, approachX),
            Math.Max(exitX, approachX),
            new Endpoints(start, end, sourceSide, destinationSide, sourceIsPoint));
    }

    // The route of a wire the user has pulled through points: the ports and the points joined by right angles.
    // The wire leaves the source and enters the destination in the direction of the port; elsewhere it goes along first.
    private static ImmutableArray<GridPoint> ManualPoints(ImmutableArray<GridPoint> waypoints, Endpoints ends)
    {
        // Punkty: początek, ręczne, koniec.
        GridPoint[] points = [ends.Start, .. waypoints, ends.End];
        // Trasa.
        List<GridPoint> route = [points[0]];
        // Dla każdej pary…
        for (int index = 0; index + 1 < points.Length; index++)
        {
            // …skąd…
            GridPoint from = points[index];
            // …dokąd…
            GridPoint to = points[index + 1];
            // …ukośnie…
            if (from.X != to.X && from.Y != to.Y)
            {
                // …najpierw poziomo czy pionowo…
                bool horizontalFirst = index == 0
                    ? IsHorizontal(ends.SourceSide)
                    : index + 2 == points.Length ? IsVertical(ends.DestinationSide) : true;
                // …załamanie.
                route.Add(horizontalFirst ? new GridPoint(to.X, from.Y) : new GridPoint(from.X, to.Y));
            }

            // …punkt.
            route.Add(to);
        }

        // Uproszczona trasa.
        return RouteGeometry.Simplify(route);
    }

    // Czy strona pozioma.
    private static bool IsHorizontal(Side side) => side is Side.Left or Side.Right;

    // Czy strona pionowa.
    private static bool IsVertical(Side side) => side is Side.Top or Side.Bottom;

    // Końce przewodu: punkty i strony.
    private sealed record Endpoints(GridPoint Start, GridPoint End, Side SourceSide, Side DestinationSide, bool SourceIsPoint)
    {
        // The point a little outside a port, in the direction the port faces (a branch point stays where it is).
        public GridPoint Exit => SourceIsPoint ? Start : Outside(Start, SourceSide);

        // Punkt przed wejściem.
        public GridPoint Approach => Outside(End, DestinationSide);

        // Punkt obok portu, w stronę, w którą port patrzy.
        private static GridPoint Outside(GridPoint point, Side side) => side switch
        {
            // Lewa.
            Side.Left => new(checked(point.X - TrackSpacing), point.Y),
            // Prawa.
            Side.Right => new(checked(point.X + TrackSpacing), point.Y),
            // Górna.
            Side.Top => new(point.X, checked(point.Y - TrackSpacing)),
            // Dolna.
            _ => new(point.X, checked(point.Y + TrackSpacing)),
        };
    }

    // Plan trasy: funkcja toru i dane toru.
    private sealed record WirePlan(
        Func<int, ImmutableArray<GridPoint>> Build,
        bool UsesTrack,
        int DefaultTrack,
        int Direction,
        int TrackEdge,
        int TrackLeft,
        int TrackRight,
        Endpoints Ends,
        bool IsManual = false)
    {
        // Szerokość toru.
        public int Span => TrackRight - TrackLeft;

        // Plan ręczny.
        public static WirePlan Manual(ImmutableArray<GridPoint> points, Endpoints ends) =>
            new(_ => points, UsesTrack: false, 0, 1, 0, 0, 0, ends, IsManual: true);

        // Plan stały.
        public static WirePlan Fixed(ImmutableArray<GridPoint> points, Endpoints ends)
        {
            // Uproszczona trasa.
            ImmutableArray<GridPoint> simplified = RouteGeometry.Simplify(points);
            // Plan.
            return new WirePlan(_ => simplified, UsesTrack: false, 0, 1, 0, 0, 0, ends);
        }

        /// <summary>Other shapes for a fixed route, simplest first: shifted Z middles, then detours below and above.</summary>
        // Inne trasy do wypróbowania.
        public IEnumerable<ImmutableArray<GridPoint>> Alternatives()
        {
            // Końce.
            (GridPoint start, GridPoint end) = (Ends.Start, Ends.End);
            // Oba poziome…
            if (IsHorizontal(Ends.SourceSide) && IsHorizontal(Ends.DestinationSide) && start.X != end.X)
            {
                // …od…
                int low = Math.Min(start.X, end.X);
                // …do…
                int high = Math.Max(start.X, end.X);
                // …każda kolumna pośrodku…
                for (int x = low + 1; x < high; x++)
                {
                    // …trasa.
                    yield return RouteGeometry.Simplify([start, new GridPoint(x, start.Y), new GridPoint(x, end.Y), end]);
                }
            }

            // Oba pionowe…
            if (IsVertical(Ends.SourceSide) && IsVertical(Ends.DestinationSide) && start.Y != end.Y)
            {
                // …od…
                int low = Math.Min(start.Y, end.Y);
                // …do…
                int high = Math.Max(start.Y, end.Y);
                // …każdy wiersz pośrodku…
                for (int y = low + 1; y < high; y++)
                {
                    // …trasa.
                    yield return RouteGeometry.Simplify([start, new GridPoint(start.X, y), new GridPoint(end.X, y), end]);
                }
            }

            // Wyjście.
            GridPoint exit = Ends.Exit;
            // Dojście.
            GridPoint approach = Ends.Approach;
            // Dół.
            int bottom = Math.Max(Math.Max(start.Y, end.Y), Math.Max(exit.Y, approach.Y));
            // Góra.
            int top = Math.Min(Math.Min(start.Y, end.Y), Math.Min(exit.Y, approach.Y));
            // Coraz dalsze objazdy…
            for (int attempt = 1; attempt <= MaximumTrackAttempts; attempt++)
            {
                // …pod i nad…
                foreach (int track in new[] { checked(bottom + (attempt * TrackSpacing)), checked(top - (attempt * TrackSpacing)) })
                {
                    // …trasa objazdu.
                    yield return RouteGeometry.Simplify([
                        start,
                        exit,
                        new GridPoint(exit.X, track),
                        new GridPoint(approach.X, track),
                        approach,
                        end,
                    ]);
                }
            }
        }
    }
}
