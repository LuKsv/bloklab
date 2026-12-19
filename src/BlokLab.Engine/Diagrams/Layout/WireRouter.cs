using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Creates orthogonal, grid-aligned routes for diagram wires.</summary>
public static class WireRouter
{
    private const int TrackSpacing = 2;
    private const int MaximumTrackAttempts = 64;

    // A route without crossings may be at most this many times longer than one with crossings.
    private const int DetourFactor = 2;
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
    public static ImmutableArray<GridPoint> Route(Diagram diagram, Wire wire)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(wire);
        if (diagram.Wires.Contains(wire) && RouteAll(diagram).TryGetValue(wire.Id, out ImmutableArray<GridPoint> route))
        {
            return route;
        }

        WirePlan plan = Plan(diagram, wire);
        ElementGeometry[] obstacles = Obstacles(diagram);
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
    public static ImmutableDictionary<string, ImmutableArray<GridPoint>> RouteAll(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return Cache.GetValue(diagram, Compute);
    }

    private static ImmutableDictionary<string, ImmutableArray<GridPoint>> Compute(Diagram diagram)
    {
        Dictionary<string, WirePlan> plans = new(StringComparer.Ordinal);
        Dictionary<string, ImmutableArray<GridPoint>> routes = new(StringComparer.Ordinal);
        ElementGeometry[] obstacles = Obstacles(diagram);
        foreach (Wire wire in diagram.Wires)
        {
            WirePlan plan = Plan(diagram, wire);
            plans.Add(wire.Id, plan);
            if (!plan.UsesTrack)
            {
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
        foreach (Wire wire in trackWires)
        {
            WirePlan plan = plans[wire.Id];
            int track = FirstTrackBeyondNested(diagram, plan, routes);
            routes.Add(wire.Id, ChooseTrack(diagram, wire, plan, track, obstacles, routes));
        }

        RepairConflicts(diagram, plans, routes, obstacles);
        return routes.ToImmutableDictionary(StringComparer.Ordinal);
    }

    // The main drawing rule: no wire lies on another wire or runs through an element. A wire that still does is searched anew on the grid.
    private static void RepairConflicts(
        Diagram diagram,
        Dictionary<string, WirePlan> plans,
        Dictionary<string, ImmutableArray<GridPoint>> routes,
        ElementGeometry[] obstacles)
    {
        GridRectangle[] boxes = [.. obstacles.Select(obstacle => obstacle.Bounds)];
        int? rightLimit = RightLimit(diagram);
        int left = boxes.Length == 0 ? 0 : boxes.Min(box => box.X);
        int right = boxes.Length == 0 ? 0 : boxes.Max(box => box.Right);
        for (int pass = 0; pass < 3; pass++)
        {
            bool changed = false;
            foreach (Wire wire in diagram.Wires)
            {
                WirePlan plan = plans[wire.Id];
                if (plan.IsManual)
                {
                    continue;
                }

                bool hard = HasConflict(diagram, wire, routes[wire.Id], routes, obstacles);
                bool crossing = CrossingsOf(diagram, wire, routes[wire.Id], routes) > 0;
                if (!hard && !crossing)
                {
                    continue;
                }

                ImmutableArray<GridPoint>[] others = [.. diagram.Wires
                    .Where(other => other.Id != wire.Id && other.From != wire.From)
                    .Select(other => routes[other.Id])];
                Endpoints ends = plan.Ends;
                ElementGeometry[] unconnected = [.. obstacles.Where(obstacle => obstacle.Element.Id != wire.From.ElementId && obstacle.Element.Id != wire.To.ElementId)];
                GridRectangle[] blocks = [.. unconnected.Where(obstacle => obstacle.Element is BlockElement).Select(obstacle => obstacle.Bounds)];
                // The names written above the other blocks are closed to the wire like the elements.
                GridRectangle[] closed = [.. boxes, .. unconnected.Select(obstacle => obstacle.NameBounds).OfType<GridRectangle>()];
                // First a route that crosses nothing; only a wire that overlaps or runs through an element settles for crossings.
                ImmutableArray<GridPoint>? found = WireSearch.Find(ends.Start, ends.SourceIsPoint ? null : ends.SourceSide, ends.End, ends.DestinationSide, closed, others, allowCrossings: false, blocks, rightLimit);
                ImmutableArray<GridPoint>? across = hard
                    ? WireSearch.Find(ends.Start, ends.SourceIsPoint ? null : ends.SourceSide, ends.End, ends.DestinationSide, closed, others, allowCrossings: true, blocks, rightLimit)
                    : routes[wire.Id];

                // A route round the whole diagram (out past its first or last element) is worse than a crossing at a right angle.
                if (found is { } free && across is { } shorter && free.Any(point => point.X < left || point.X > right) && Length(free) > DetourFactor * Length(shorter))
                {
                    found = null;
                }

                if (found is null && hard)
                {
                    found = across;
                }

                if (found is { } route && !route.SequenceEqual(routes[wire.Id]) && (hard || CrossingsOf(diagram, wire, route, routes) < CrossingsOf(diagram, wire, routes[wire.Id], routes)))
                {
                    routes[wire.Id] = route;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }
    }

    // The crossings of the route with the wires that carry other signals (wires from one port share the way to their branch).
    private static int CrossingsOf(Diagram diagram, Wire wire, ImmutableArray<GridPoint> route, Dictionary<string, ImmutableArray<GridPoint>> routes) =>
        diagram.Wires
            .Where(other => other.Id != wire.Id && other.From != wire.From)
            .Sum(other => RouteGeometry.CrossingCount(route, routes[other.Id]));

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
        ImmutableArray<GridPoint>? firstClearOfElements = null;
        for (int attempt = 0; attempt < MaximumTrackAttempts; attempt++)
        {
            ImmutableArray<GridPoint> route = plan.Build(checked(firstTrack + (attempt * plan.Direction * TrackSpacing)));
            if (CrossesElement(route, obstacles, wire))
            {
                continue;
            }

            firstClearOfElements ??= route;
            if (routes is null || !OverlapsOtherWire(diagram, wire, route, routes))
            {
                return route;
            }
        }

        return firstClearOfElements ?? plan.Build(firstTrack);
    }

    // Keeps the simple shape when it is clear; otherwise tries shifted middles, then detours below and above.
    // A route set by the user is never changed.
    private static ImmutableArray<GridPoint> ChooseFixed(WirePlan plan, ElementGeometry[] obstacles, Wire wire)
    {
        ImmutableArray<GridPoint> preferred = plan.Build(0);
        if (plan.IsManual || !CrossesElement(preferred, obstacles, wire))
        {
            return preferred;
        }

        foreach (ImmutableArray<GridPoint> candidate in plan.Alternatives())
        {
            if (!CrossesElement(candidate, obstacles, wire))
            {
                return candidate;
            }
        }

        return preferred;
    }

    private static int Length(ImmutableArray<GridPoint> route)
    {
        int length = 0;
        for (int index = 0; index + 1 < route.Length; index++)
        {
            length = checked(length + Math.Abs(route[index + 1].X - route[index].X) + Math.Abs(route[index + 1].Y - route[index].Y));
        }

        return length;
    }

    // Wires do not go round the output: they stay left of the rightmost output (a column short of it).
    private static int? RightLimit(Diagram diagram)
    {
        int[] outputs = [.. diagram.Elements.OfType<OutputElement>().Select(output => new ElementGeometry(output).Bounds.X)];
        return outputs.Length == 0 ? null : checked(outputs.Max() - 1);
    }

    private static ElementGeometry[] Obstacles(Diagram diagram) =>
        [.. diagram.Elements.Where(element => element is not BranchElement).Select(element => new ElementGeometry(element))];

    /// <summary>
    /// True when some segment of the route passes through the inside of an element, runs along the edge of a block the
    /// wire does not connect (there it would look like part of the block) or crosses the name written above such a block.
    /// </summary>
    private static bool CrossesElement(ImmutableArray<GridPoint> route, ElementGeometry[] obstacles, Wire wire)
    {
        for (int index = 0; index + 1 < route.Length; index++)
        {
            foreach (ElementGeometry obstacle in obstacles)
            {
                bool other = obstacle.Element.Id != wire.From.ElementId && obstacle.Element.Id != wire.To.ElementId;
                if (RouteGeometry.SegmentCrossesInterior(route[index], route[index + 1], obstacle.Bounds)
                    || (other && obstacle.Element is BlockElement && RouteGeometry.SegmentRunsAlongEdge(route[index], route[index + 1], obstacle.Bounds))
                    || (other && obstacle.NameBounds is { } name && RouteGeometry.SegmentCrossesInterior(route[index], route[index + 1], name)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // A track is placed beyond every element and route nested within its horizontal span on the same side of the main path.
    private static int FirstTrackBeyondNested(Diagram diagram, WirePlan plan, Dictionary<string, ImmutableArray<GridPoint>> routes)
    {
        int track = plan.DefaultTrack;
        int left = plan.TrackLeft;
        int right = plan.TrackRight;
        int edge = plan.TrackEdge;
        foreach (Element element in diagram.Elements)
        {
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            if (bounds.X > left && bounds.Right < right)
            {
                track = plan.Direction > 0
                    ? bounds.Y > edge ? Math.Max(track, checked(bounds.Bottom + TrackSpacing)) : track
                    : bounds.Bottom < edge ? Math.Min(track, checked(bounds.Y - TrackSpacing)) : track;
            }
        }

        foreach (ImmutableArray<GridPoint> route in routes.Values)
        {
            if (route.All(point => point.X >= left && point.X <= right))
            {
                track = plan.Direction > 0
                    ? route.Any(point => point.Y > edge) ? Math.Max(track, checked(route.Max(point => point.Y) + TrackSpacing)) : track
                    : route.Any(point => point.Y < edge) ? Math.Min(track, checked(route.Min(point => point.Y) - TrackSpacing)) : track;
            }
        }

        return track;
    }

    private static bool OverlapsOtherWire(Diagram diagram, Wire wire, ImmutableArray<GridPoint> route, Dictionary<string, ImmutableArray<GridPoint>> routes)
    {
        foreach (Wire other in diagram.Wires)
        {
            // Wires from the same port carry the same signal and may share the segment up to their branch point.
            if (other.Id == wire.Id || other.From == wire.From || !routes.TryGetValue(other.Id, out ImmutableArray<GridPoint> otherRoute))
            {
                continue;
            }

            if (RouteGeometry.Overlap(route, otherRoute))
            {
                return true;
            }
        }

        return false;
    }

    private static WirePlan Plan(Diagram diagram, Wire wire)
    {
        Element? source = diagram.Elements.FirstOrDefault(element => element.Id == wire.From.ElementId);
        Element? destination = diagram.Elements.FirstOrDefault(element => element.Id == wire.To.ElementId);
        if (source is null || destination is null)
        {
            throw new ArgumentException("Przewód musi łączyć elementy należące do schematu.", nameof(wire));
        }

        ElementGeometry sourceGeometry = new(source);
        ElementGeometry destinationGeometry = new(destination);
        GridPoint start = sourceGeometry.PortPosition(wire.From);
        GridPoint end = destinationGeometry.PortPosition(wire.To);
        Side sourceSide = sourceGeometry.Ports.Single(port => port.Reference == wire.From).Side;
        Side destinationSide = destinationGeometry.Ports.Single(port => port.Reference == wire.To).Side;
        bool sourceIsPoint = source is BranchElement;

        Endpoints ends = new(start, end, sourceSide, destinationSide, sourceIsPoint);
        if (!wire.Waypoints.IsDefaultOrEmpty)
        {
            return WirePlan.Manual(ManualPoints(wire.Waypoints, ends), ends);
        }

        if (SharesPortSideWithEarlierWire(diagram, wire, destinationGeometry, destinationSide)
            && IsVertical(destinationSide) && IsHorizontal(sourceSide) && !sourceIsPoint)
        {
            // A sum with more inputs than sides: the later wire reaches the shared port along the edge of the element,
            // so that it does not lie on the earlier wire.
            bool fromLeft = start.X <= end.X;
            int cornerX = fromLeft ? checked(destinationGeometry.Bounds.X - 1) : checked(destinationGeometry.Bounds.Right + 1);
            bool exitsTowardsCorner = sourceSide == Side.Right ? cornerX >= start.X : cornerX <= start.X;
            if (exitsTowardsCorner)
            {
                return WirePlan.Fixed([start, new GridPoint(cornerX, start.Y), new GridPoint(cornerX, end.Y), end], ends);
            }
        }

        if (start.Y == end.Y && IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            return WirePlan.Fixed([start, end], ends);
        }

        if (start.X == end.X && IsVertical(sourceSide) && IsVertical(destinationSide))
        {
            return WirePlan.Fixed([start, end], ends);
        }

        if (destination is SumElement && end.X <= start.X)
        {
            return PlanFeedback(start, end, sourceSide, destinationSide, sourceIsPoint);
        }

        // A branch is a point on a wire: towards another row it leaves vertically instead of running along that wire.
        if (sourceIsPoint && start.Y != end.Y && IsHorizontal(destinationSide)
            && ((end.X < start.X && destinationSide == Side.Right) || (end.X > start.X && destinationSide == Side.Left)))
        {
            return WirePlan.Fixed([start, new GridPoint(start.X, end.Y), end], ends);
        }

        // From a branch point into a top or bottom input in another row: vertical, across between the rows, vertical.
        if (sourceIsPoint && IsVertical(destinationSide) && start.X != end.X && start.Y != end.Y)
        {
            int betweenRows = (int)(((long)start.Y + end.Y) / 2);
            return WirePlan.Fixed([start, new GridPoint(start.X, betweenRows), new GridPoint(end.X, betweenRows), end], ends);
        }

        if (IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            int middleX = (int)(((long)start.X + end.X) / 2);
            return WirePlan.Fixed([start, new GridPoint(middleX, start.Y), new GridPoint(middleX, end.Y), end], ends);
        }

        if (IsVertical(sourceSide) && IsHorizontal(destinationSide))
        {
            return WirePlan.Fixed([start, new GridPoint(start.X, end.Y), end], ends);
        }

        if (IsHorizontal(sourceSide) && IsVertical(destinationSide))
        {
            return WirePlan.Fixed([start, new GridPoint(end.X, start.Y), end], ends);
        }

        int middleY = (int)(((long)start.Y + end.Y) / 2);
        return WirePlan.Fixed([start, new GridPoint(start.X, middleY), new GridPoint(end.X, middleY), end], ends);
    }

    // True when an earlier wire of the diagram enters the same side of the same element through another input.
    private static bool SharesPortSideWithEarlierWire(Diagram diagram, Wire wire, ElementGeometry destination, Side side)
    {
        foreach (Wire other in diagram.Wires)
        {
            if (other.Id == wire.Id)
            {
                return false;
            }

            if (other.To.ElementId == wire.To.ElementId
                && other.To != wire.To
                && destination.Ports.Any(port => port.Reference == other.To && port.Side == side))
            {
                return true;
            }
        }

        return false;
    }

    private static WirePlan PlanFeedback(GridPoint start, GridPoint end, Side sourceSide, Side destinationSide, bool sourceIsPoint)
    {
        // From a reversed block below (or above) the sum straight into its bottom (or top) input: an L is enough.
        if (sourceSide == Side.Left
            && ((destinationSide == Side.Bottom && start.Y > end.Y) || (destinationSide == Side.Top && start.Y < end.Y)))
        {
            return WirePlan.Fixed([start, new GridPoint(end.X, start.Y), end], new Endpoints(start, end, sourceSide, destinationSide, sourceIsPoint));
        }

        int direction = destinationSide == Side.Top ? -1 : 1;
        // Into a top or bottom input the track runs just beyond that input; into a side input it runs below both ends.
        int edge = destinationSide is Side.Top or Side.Bottom ? end.Y : Math.Max(start.Y, end.Y);
        int defaultTrack = checked(edge + (direction * TrackSpacing));
        int exitX = sourceIsPoint ? start.X : sourceSide == Side.Left ? checked(start.X - TrackSpacing) : checked(start.X + TrackSpacing);
        int approachX = destinationSide switch
        {
            Side.Left => checked(end.X - TrackSpacing),
            Side.Right => checked(end.X + TrackSpacing),
            Side.Top or Side.Bottom => end.X,
            _ => throw new ArgumentOutOfRangeException(nameof(destinationSide), destinationSide, "Strona portu jest nieobsługiwana."),
        };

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
        GridPoint[] points = [ends.Start, .. waypoints, ends.End];
        List<GridPoint> route = [points[0]];
        for (int index = 0; index + 1 < points.Length; index++)
        {
            GridPoint from = points[index];
            GridPoint to = points[index + 1];
            if (from.X != to.X && from.Y != to.Y)
            {
                bool horizontalFirst = index == 0
                    ? IsHorizontal(ends.SourceSide)
                    : index + 2 == points.Length ? IsVertical(ends.DestinationSide) : true;
                route.Add(horizontalFirst ? new GridPoint(to.X, from.Y) : new GridPoint(from.X, to.Y));
            }

            route.Add(to);
        }

        return RouteGeometry.Simplify(route);
    }

    private static bool IsHorizontal(Side side) => side is Side.Left or Side.Right;

    private static bool IsVertical(Side side) => side is Side.Top or Side.Bottom;

    private sealed record Endpoints(GridPoint Start, GridPoint End, Side SourceSide, Side DestinationSide, bool SourceIsPoint)
    {
        // The point a little outside a port, in the direction the port faces (a branch point stays where it is).
        public GridPoint Exit => SourceIsPoint ? Start : Outside(Start, SourceSide);

        public GridPoint Approach => Outside(End, DestinationSide);

        private static GridPoint Outside(GridPoint point, Side side) => side switch
        {
            Side.Left => new(checked(point.X - TrackSpacing), point.Y),
            Side.Right => new(checked(point.X + TrackSpacing), point.Y),
            Side.Top => new(point.X, checked(point.Y - TrackSpacing)),
            _ => new(point.X, checked(point.Y + TrackSpacing)),
        };
    }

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
        public int Span => TrackRight - TrackLeft;

        public static WirePlan Manual(ImmutableArray<GridPoint> points, Endpoints ends) =>
            new(_ => points, UsesTrack: false, 0, 1, 0, 0, 0, ends, IsManual: true);

        public static WirePlan Fixed(ImmutableArray<GridPoint> points, Endpoints ends)
        {
            ImmutableArray<GridPoint> simplified = RouteGeometry.Simplify(points);
            return new WirePlan(_ => simplified, UsesTrack: false, 0, 1, 0, 0, 0, ends);
        }

        /// <summary>Other shapes for a fixed route, simplest first: shifted Z middles, then detours below and above.</summary>
        public IEnumerable<ImmutableArray<GridPoint>> Alternatives()
        {
            (GridPoint start, GridPoint end) = (Ends.Start, Ends.End);
            if (IsHorizontal(Ends.SourceSide) && IsHorizontal(Ends.DestinationSide) && start.X != end.X)
            {
                int low = Math.Min(start.X, end.X);
                int high = Math.Max(start.X, end.X);
                for (int x = low + 1; x < high; x++)
                {
                    yield return RouteGeometry.Simplify([start, new GridPoint(x, start.Y), new GridPoint(x, end.Y), end]);
                }
            }

            if (IsVertical(Ends.SourceSide) && IsVertical(Ends.DestinationSide) && start.Y != end.Y)
            {
                int low = Math.Min(start.Y, end.Y);
                int high = Math.Max(start.Y, end.Y);
                for (int y = low + 1; y < high; y++)
                {
                    yield return RouteGeometry.Simplify([start, new GridPoint(start.X, y), new GridPoint(end.X, y), end]);
                }
            }

            GridPoint exit = Ends.Exit;
            GridPoint approach = Ends.Approach;
            int bottom = Math.Max(Math.Max(start.Y, end.Y), Math.Max(exit.Y, approach.Y));
            int top = Math.Min(Math.Min(start.Y, end.Y), Math.Min(exit.Y, approach.Y));
            for (int attempt = 1; attempt <= MaximumTrackAttempts; attempt++)
            {
                foreach (int track in new[] { checked(bottom + (attempt * TrackSpacing)), checked(top - (attempt * TrackSpacing)) })
                {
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
