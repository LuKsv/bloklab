using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Finds an orthogonal route on the grid that avoids element interiors and never lies on another wire
/// (the main drawing rule: no line on another line). Crossing another wire at a right angle is allowed but costs extra.
/// </summary>
internal static class WireSearch
{
    private const int Stub = 2;
    private const int BendCost = 3;
    private const int CrossingCost = 4;
    private const int EdgeCost = 3;
    private const int BlockEdgeCost = 40;
    private const int NearBlockCost = 10;
    private const int Margin = 8;
    private static readonly (int Dx, int Dy)[] Directions = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    /// <summary>Finds a route from <paramref name="start"/> to <paramref name="end"/>, or null when there is none.</summary>
    /// <param name="start">Source port position.</param>
    /// <param name="startSide">Side of the source port, or null for a branch point (it may leave in any direction).</param>
    /// <param name="end">Destination port position.</param>
    /// <param name="endSide">Side of the destination port.</param>
    /// <param name="obstacles">Bounds of the elements (their interiors are closed to wires).</param>
    /// <param name="others">Routes of the wires carrying other signals; no segment may lie on them.</param>
    /// <param name="allowCrossings">False: the route may not cross the other wires at all (it is then null when there is no such route); true: a crossing costs extra.</param>
    /// <param name="rightLimit">The route stays left of this column (the output of the diagram), unless an end of it is further right.</param>
    /// <param name="blocks">Bounds of the blocks the wire does not connect: running along their edges costs much more (it looks like part of the block).</param>
    public static ImmutableArray<GridPoint>? Find(
        GridPoint start,
        Side? startSide,
        GridPoint end,
        Side endSide,
        IReadOnlyList<GridRectangle> obstacles,
        IReadOnlyList<ImmutableArray<GridPoint>> others,
        bool allowCrossings = true,
        IReadOnlyList<GridRectangle>? blocks = null,
        int? rightLimit = null)
    {
        Area area = Area.Of(start, end, obstacles, others);
        if (rightLimit is { } limit)
        {
            area = area with { Right = Math.Min(area.Right, Math.Max(limit, Math.Max(start.X, end.X) + Stub)) };
        }

        HashSet<long> blocked = [];
        HashSet<long> edgeCells = [];
        HashSet<long> blockEdges = [];
        HashSet<long> nearBlocks = [];
        foreach (GridRectangle box in obstacles)
        {
            for (int x = box.X; x <= box.Right; x++)
            {
                for (int y = box.Y; y <= box.Bottom; y++)
                {
                    bool insideX = x > box.X && x < box.Right;
                    bool insideY = y > box.Y && y < box.Bottom;
                    if (x < box.Right && insideY)
                    {
                        blocked.Add(Edge(x, y, horizontal: true));
                    }

                    if (y < box.Bottom && insideX)
                    {
                        blocked.Add(Edge(x, y, horizontal: false));
                    }

                    if (x < box.Right && (y == box.Y || y == box.Bottom))
                    {
                        edgeCells.Add(Edge(x, y, horizontal: true));
                    }

                    if (y < box.Bottom && (x == box.X || x == box.Right))
                    {
                        edgeCells.Add(Edge(x, y, horizontal: false));
                    }
                }
            }
        }

        foreach (GridRectangle box in blocks ?? [])
        {
            for (int x = box.X; x < box.Right; x++)
            {
                blockEdges.Add(Edge(x, box.Y, horizontal: true));
                blockEdges.Add(Edge(x, box.Bottom, horizontal: true));
            }

            for (int y = box.Y; y < box.Bottom; y++)
            {
                blockEdges.Add(Edge(box.X, y, horizontal: false));
                blockEdges.Add(Edge(box.Right, y, horizontal: false));
            }

            // Alongside the block, closer than a cell of the grid: allowed, but it looks squeezed.
            for (int x = box.X; x < box.Right; x++)
            {
                nearBlocks.Add(Edge(x, box.Y - 1, horizontal: true));
                nearBlocks.Add(Edge(x, box.Bottom + 1, horizontal: true));
            }

            for (int y = box.Y; y < box.Bottom; y++)
            {
                nearBlocks.Add(Edge(box.X - 1, y, horizontal: false));
                nearBlocks.Add(Edge(box.Right + 1, y, horizontal: false));
            }
        }

        HashSet<long> occupied = [];
        HashSet<long> crossable = [];
        foreach (ImmutableArray<GridPoint> route in others)
        {
            for (int i = 0; i + 1 < route.Length; i++)
            {
                AddEdges(route[i], route[i + 1], occupied, crossable);
            }
        }

        // The first and last steps: out of the port and into the port, or (the port is taken) along the edge of the element.
        List<(GridPoint Start, int Dir)> starts = [];
        if (startSide is { } side)
        {
            (int dx, int dy) = Vector(side);
            starts.Add((new GridPoint(start.X + (dx * Stub), start.Y + (dy * Stub)), DirectionOf(dx, dy)));
        }
        else
        {
            starts.Add((start, -1));
        }

        List<GridPoint> approaches = [];
        (int ex, int ey) = Vector(endSide);
        approaches.Add(new GridPoint(end.X + (ex * Stub), end.Y + (ey * Stub)));
        if (endSide is Side.Top or Side.Bottom)
        {
            approaches.Add(new GridPoint(end.X - 1 - (Stub - 1), end.Y));
            approaches.Add(new GridPoint(end.X + 1 + (Stub - 1), end.Y));
        }
        else
        {
            approaches.Add(new GridPoint(end.X, end.Y - 1 - (Stub - 1)));
            approaches.Add(new GridPoint(end.X, end.Y + 1 + (Stub - 1)));
        }

        ImmutableArray<GridPoint>? best = null;
        int bestCost = int.MaxValue;
        foreach ((GridPoint from, int dir) in starts)
        {
            if (startSide is not null && EdgeIsTaken(start, from, occupied))
            {
                continue;
            }

            foreach (GridPoint to in approaches)
            {
                if (EdgeIsTaken(to, end, occupied) || !area.Contains(from) || !area.Contains(to))
                {
                    continue;
                }

                (List<GridPoint>? path, int cost) = Search(from, dir, to, area, blocked, edgeCells, blockEdges, nearBlocks, occupied, crossable, allowCrossings);
                if (path is null)
                {
                    continue;
                }

                List<GridPoint> full = startSide is null ? path : [start, .. path];
                full.Add(end);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = RouteGeometry.Simplify(full);
                }
            }
        }

        return best;
    }

    private static (List<GridPoint>? Path, int Cost) Search(
        GridPoint from,
        int firstDirection,
        GridPoint to,
        Area area,
        HashSet<long> blocked,
        HashSet<long> edgeCells,
        HashSet<long> blockEdges,
        HashSet<long> nearBlocks,
        HashSet<long> occupied,
        HashSet<long> crossable,
        bool allowCrossings)
    {
        PriorityQueue<(int X, int Y, int Dir), (int Total, int Order)> open = new();
        Dictionary<(int, int, int), int> best = [];
        Dictionary<(int, int, int), (int, int, int)> parent = [];
        int order = 0;
        (int, int, int) startState = (from.X, from.Y, firstDirection);
        best[startState] = 0;
        open.Enqueue(startState, (Heuristic(from.X, from.Y, to), order++));
        while (open.TryDequeue(out (int X, int Y, int Dir) state, out _))
        {
            int cost = best[state];
            if (state.X == to.X && state.Y == to.Y)
            {
                List<GridPoint> path = [];
                (int, int, int) at = state;
                while (true)
                {
                    path.Add(new GridPoint(at.Item1, at.Item2));
                    if (!parent.TryGetValue(at, out at))
                    {
                        break;
                    }
                }

                path.Reverse();
                return (path, cost);
            }

            for (int d = 0; d < Directions.Length; d++)
            {
                if (state.Dir >= 0 && d == (state.Dir + 2) % 4)
                {
                    continue;
                }

                (int dx, int dy) = Directions[d];
                int nx = state.X + dx;
                int ny = state.Y + dy;
                if (!area.Contains(new GridPoint(nx, ny)))
                {
                    continue;
                }

                bool horizontal = dy == 0;
                long edge = Edge(Math.Min(state.X, nx), Math.Min(state.Y, ny), horizontal);
                if (!allowCrossings && (nx != to.X || ny != to.Y) && crossable.Contains(Point(nx, ny)))
                {
                    continue;
                }

                if (blocked.Contains(edge) || occupied.Contains(edge))
                {
                    continue;
                }

                int step = 1
                    + (state.Dir >= 0 && state.Dir != d ? BendCost : 0)
                    + (blockEdges.Contains(edge) ? BlockEdgeCost : edgeCells.Contains(edge) ? EdgeCost : 0)
                    + (nearBlocks.Contains(edge) ? NearBlockCost : 0)
                    + (crossable.Contains(Point(nx, ny)) ? CrossingCost : 0);
                (int, int, int) next = (nx, ny, d);
                int total = cost + step;
                if (!best.TryGetValue(next, out int known) || total < known)
                {
                    best[next] = total;
                    parent[next] = (state.X, state.Y, state.Dir);
                    open.Enqueue(next, (total + Heuristic(nx, ny, to), order++));
                }
            }
        }

        return (null, 0);
    }

    private static int Heuristic(int x, int y, GridPoint to) => Math.Abs(x - to.X) + Math.Abs(y - to.Y);

    private static bool EdgeIsTaken(GridPoint a, GridPoint b, HashSet<long> occupied)
    {
        int steps = Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        if (steps == 0)
        {
            return false;
        }

        int dx = Math.Sign(b.X - a.X);
        int dy = Math.Sign(b.Y - a.Y);
        for (int i = 0; i < steps; i++)
        {
            int x = a.X + (dx * i);
            int y = a.Y + (dy * i);
            if (occupied.Contains(Edge(Math.Min(x, x + dx), Math.Min(y, y + dy), dy == 0)))
            {
                return true;
            }
        }

        return false;
    }

    private static void AddEdges(GridPoint a, GridPoint b, HashSet<long> occupied, HashSet<long> crossable)
    {
        int dx = Math.Sign(b.X - a.X);
        int dy = Math.Sign(b.Y - a.Y);
        int steps = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y);
        for (int i = 0; i < steps; i++)
        {
            int x = a.X + (dx * i);
            int y = a.Y + (dy * i);
            occupied.Add(Edge(Math.Min(x, x + dx), Math.Min(y, y + dy), dy == 0));
            crossable.Add(Point(x, y));
        }

        crossable.Add(Point(b.X, b.Y));
    }

    private static (int Dx, int Dy) Vector(Side side) => side switch
    {
        Side.Left => (-1, 0),
        Side.Right => (1, 0),
        Side.Top => (0, -1),
        _ => (0, 1),
    };

    private static int DirectionOf(int dx, int dy) => Array.IndexOf(Directions, (dx, dy));

    private static long Edge(int x, int y, bool horizontal) => (((long)x + 100000) * 200001 + y + 100000) * 2 + (horizontal ? 1 : 0);

    private static long Point(int x, int y) => (((long)x + 100000) * 200001) + y + 100000;

    private readonly record struct Area(int Left, int Top, int Right, int Bottom)
    {
        public static Area Of(GridPoint start, GridPoint end, IReadOnlyList<GridRectangle> obstacles, IReadOnlyList<ImmutableArray<GridPoint>> others)
        {
            int left = Math.Min(start.X, end.X);
            int right = Math.Max(start.X, end.X);
            int top = Math.Min(start.Y, end.Y);
            int bottom = Math.Max(start.Y, end.Y);
            foreach (GridRectangle box in obstacles)
            {
                left = Math.Min(left, box.X);
                right = Math.Max(right, box.Right);
                top = Math.Min(top, box.Y);
                bottom = Math.Max(bottom, box.Bottom);
            }

            foreach (ImmutableArray<GridPoint> route in others)
            {
                foreach (GridPoint point in route)
                {
                    left = Math.Min(left, point.X);
                    right = Math.Max(right, point.X);
                    top = Math.Min(top, point.Y);
                    bottom = Math.Max(bottom, point.Y);
                }
            }

            return new Area(left - Margin, top - Margin, right + Margin, bottom + Margin);
        }

        public bool Contains(GridPoint point) => point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
    }
}
