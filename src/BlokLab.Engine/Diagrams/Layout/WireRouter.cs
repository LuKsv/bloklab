using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Creates orthogonal, grid-aligned routes for diagram wires.</summary>
public static class WireRouter
{
    private const int TrackSpacing = 2;
    private const int MaximumTrackAttempts = 64;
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
        return plan.Build(plan.DefaultTrack);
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
        foreach (Wire wire in diagram.Wires)
        {
            WirePlan plan = Plan(diagram, wire);
            plans.Add(wire.Id, plan);
            if (!plan.UsesTrack)
            {
                routes.Add(wire.Id, plan.Build(0));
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
            ImmutableArray<GridPoint> route = plan.Build(track);
            for (int attempt = 0; attempt < MaximumTrackAttempts && OverlapsOtherWire(diagram, wire, route, routes); attempt++)
            {
                track += plan.Direction * TrackSpacing;
                route = plan.Build(track);
            }

            routes.Add(wire.Id, route);
        }

        return routes.ToImmutableDictionary(StringComparer.Ordinal);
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

        if (start.Y == end.Y && IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            return WirePlan.Fixed([start, end]);
        }

        if (start.X == end.X && IsVertical(sourceSide) && IsVertical(destinationSide))
        {
            return WirePlan.Fixed([start, end]);
        }

        if (destination is SumElement && end.X <= start.X)
        {
            return PlanFeedback(start, end, sourceSide, destinationSide, sourceIsPoint);
        }

        // A branch is a point: going back to the left, it leaves vertically instead of running along the main path.
        if (sourceIsPoint && end.X < start.X && IsHorizontal(destinationSide))
        {
            return WirePlan.Fixed([start, new GridPoint(start.X, end.Y), end]);
        }

        if (IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            int middleX = (int)(((long)start.X + end.X) / 2);
            return WirePlan.Fixed([start, new GridPoint(middleX, start.Y), new GridPoint(middleX, end.Y), end]);
        }

        if (IsVertical(sourceSide) && IsHorizontal(destinationSide))
        {
            return WirePlan.Fixed([start, new GridPoint(start.X, end.Y), end]);
        }

        if (IsHorizontal(sourceSide) && IsVertical(destinationSide))
        {
            return WirePlan.Fixed([start, new GridPoint(end.X, start.Y), end]);
        }

        int middleY = (int)(((long)start.Y + end.Y) / 2);
        return WirePlan.Fixed([start, new GridPoint(start.X, middleY), new GridPoint(end.X, middleY), end]);
    }

    private static WirePlan PlanFeedback(GridPoint start, GridPoint end, Side sourceSide, Side destinationSide, bool sourceIsPoint)
    {
        // From a reversed block below (or above) the sum straight into its bottom (or top) input: an L is enough.
        if (sourceSide == Side.Left
            && ((destinationSide == Side.Bottom && start.Y > end.Y) || (destinationSide == Side.Top && start.Y < end.Y)))
        {
            return WirePlan.Fixed([start, new GridPoint(end.X, start.Y), end]);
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
            Math.Max(exitX, approachX));
    }

    private static bool IsHorizontal(Side side) => side is Side.Left or Side.Right;

    private static bool IsVertical(Side side) => side is Side.Top or Side.Bottom;

    private sealed record WirePlan(
        Func<int, ImmutableArray<GridPoint>> Build,
        bool UsesTrack,
        int DefaultTrack,
        int Direction,
        int TrackEdge,
        int TrackLeft,
        int TrackRight)
    {
        public int Span => TrackRight - TrackLeft;

        public static WirePlan Fixed(ImmutableArray<GridPoint> points)
        {
            ImmutableArray<GridPoint> simplified = RouteGeometry.Simplify(points);
            return new WirePlan(_ => simplified, UsesTrack: false, 0, 1, 0, 0, 0);
        }
    }
}
