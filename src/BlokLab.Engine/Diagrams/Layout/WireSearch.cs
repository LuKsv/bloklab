// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Finds an orthogonal route on the grid that avoids element interiors and never lies on another wire
/// (the main drawing rule: no line on another line). Crossing another wire at a right angle is allowed but costs extra.
/// </summary>
// Szukanie trasy przewodu na siatce (algorytm A*, koszty za załamania i skrzyżowania); klasa statyczna.
internal static class WireSearch
{
    // Długość wyjścia z portu.
    private const int Stub = 2;
    // Koszt załamania.
    private const int BendCost = 3;
    // Koszt skrzyżowania.
    private const int CrossingCost = 4;
    // Koszt biegu po krawędzi elementu.
    private const int EdgeCost = 3;
    // Koszt biegu po krawędzi bloku.
    private const int BlockEdgeCost = 40;
    // Koszt biegu tuż przy bloku.
    private const int NearBlockCost = 10;
    // Margines obszaru szukania.
    private const int Margin = 8;
    // Kierunki: prawo, dół, lewo, góra.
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
    // Szuka najtańszej trasy od portu do portu (null, gdy brak).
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
        // Obszar szukania.
        Area area = Area.Of(start, end, obstacles, others);
        // Jest prawa granica…
        if (rightLimit is { } limit)
        {
            // …zawężamy obszar.
            area = area with { Right = Math.Min(area.Right, Math.Max(limit, Math.Max(start.X, end.X) + Stub)) };
        }

        // Zakazane krawędzie siatki (wnętrza elementów).
        HashSet<long> blocked = [];
        // Krawędzie elementów.
        HashSet<long> edgeCells = [];
        // Krawędzie bloków.
        HashSet<long> blockEdges = [];
        // Pas tuż przy blokach.
        HashSet<long> nearBlocks = [];
        // Dla każdej przeszkody…
        foreach (GridRectangle box in obstacles)
        {
            // …dla każdej kolumny…
            for (int x = box.X; x <= box.Right; x++)
            {
                // …i wiersza…
                for (int y = box.Y; y <= box.Bottom; y++)
                {
                    // …wewnątrz w poziomie…
                    bool insideX = x > box.X && x < box.Right;
                    // …wewnątrz w pionie…
                    bool insideY = y > box.Y && y < box.Bottom;
                    // …krawędź pozioma we wnętrzu…
                    if (x < box.Right && insideY)
                    {
                        // …zakazana…
                        blocked.Add(Edge(x, y, horizontal: true));
                    }

                    // …krawędź pionowa we wnętrzu…
                    if (y < box.Bottom && insideX)
                    {
                        // …zakazana…
                        blocked.Add(Edge(x, y, horizontal: false));
                    }

                    // …na górnej lub dolnej krawędzi…
                    if (x < box.Right && (y == box.Y || y == box.Bottom))
                    {
                        // …krawędź elementu…
                        edgeCells.Add(Edge(x, y, horizontal: true));
                    }

                    // …na lewej lub prawej krawędzi…
                    if (y < box.Bottom && (x == box.X || x == box.Right))
                    {
                        // …krawędź elementu.
                        edgeCells.Add(Edge(x, y, horizontal: false));
                    }
                }
            }
        }

        // Dla każdego bloku…
        foreach (GridRectangle box in blocks ?? [])
        {
            // …kolumny…
            for (int x = box.X; x < box.Right; x++)
            {
                // …górna krawędź…
                blockEdges.Add(Edge(x, box.Y, horizontal: true));
                // …dolna krawędź…
                blockEdges.Add(Edge(x, box.Bottom, horizontal: true));
            }

            // …wiersze…
            for (int y = box.Y; y < box.Bottom; y++)
            {
                // …lewa krawędź…
                blockEdges.Add(Edge(box.X, y, horizontal: false));
                // …prawa krawędź.
                blockEdges.Add(Edge(box.Right, y, horizontal: false));
            }

            // Alongside the block, closer than a cell of the grid: allowed, but it looks squeezed.
            for (int x = box.X; x < box.Right; x++)
            {
                // Pas nad blokiem.
                nearBlocks.Add(Edge(x, box.Y - 1, horizontal: true));
                // Pas pod blokiem.
                nearBlocks.Add(Edge(x, box.Bottom + 1, horizontal: true));
            }

            // Wiersze.
            for (int y = box.Y; y < box.Bottom; y++)
            {
                // Pas z lewej.
                nearBlocks.Add(Edge(box.X - 1, y, horizontal: false));
                // Pas z prawej.
                nearBlocks.Add(Edge(box.Right + 1, y, horizontal: false));
            }
        }

        // Krawędzie zajęte przez inne przewody.
        HashSet<long> occupied = [];
        // Punkty innych przewodów (skrzyżowania).
        HashSet<long> crossable = [];
        // Dla każdej innej trasy…
        foreach (ImmutableArray<GridPoint> route in others)
        {
            // …dla każdego odcinka…
            for (int i = 0; i + 1 < route.Length; i++)
            {
                // …zaznaczamy.
                AddEdges(route[i], route[i + 1], occupied, crossable);
            }
        }

        // The first and last steps: out of the port and into the port, or (the port is taken) along the edge of the element.
        List<(GridPoint Start, int Dir)> starts = [];
        // Znana strona startu…
        if (startSide is { } side)
        {
            // …kierunek…
            (int dx, int dy) = Vector(side);
            // …start kawałek od portu.
            starts.Add((new GridPoint(start.X + (dx * Stub), start.Y + (dy * Stub)), DirectionOf(dx, dy)));
        }
        // Rozgałęzienie (punkt)…
        else
        {
            // …start w punkcie, dowolny kierunek.
            starts.Add((start, -1));
        }

        // Punkty dojścia do celu.
        List<GridPoint> approaches = [];
        // Kierunek strony celu.
        (int ex, int ey) = Vector(endSide);
        // Na wprost portu.
        approaches.Add(new GridPoint(end.X + (ex * Stub), end.Y + (ey * Stub)));
        // Wejście górne lub dolne…
        if (endSide is Side.Top or Side.Bottom)
        {
            // …z lewej…
            approaches.Add(new GridPoint(end.X - 1 - (Stub - 1), end.Y));
            // …z prawej.
            approaches.Add(new GridPoint(end.X + 1 + (Stub - 1), end.Y));
        }
        // Inaczej…
        else
        {
            // …z góry…
            approaches.Add(new GridPoint(end.X, end.Y - 1 - (Stub - 1)));
            // …z dołu.
            approaches.Add(new GridPoint(end.X, end.Y + 1 + (Stub - 1)));
        }

        // Najlepsza trasa.
        ImmutableArray<GridPoint>? best = null;
        // Jej koszt.
        int bestCost = int.MaxValue;
        // Dla każdego startu…
        foreach ((GridPoint from, int dir) in starts)
        {
            // …wyjście z portu zajęte…
            if (startSide is not null && EdgeIsTaken(start, from, occupied))
            {
                // …dalej.
                continue;
            }

            // …dla każdego dojścia…
            foreach (GridPoint to in approaches)
            {
                // …zajęte albo poza obszarem…
                if (EdgeIsTaken(to, end, occupied) || !area.Contains(from) || !area.Contains(to))
                {
                    // …dalej.
                    continue;
                }

                // …szukamy…
                (List<GridPoint>? path, int cost) = Search(from, dir, to, area, blocked, edgeCells, blockEdges, nearBlocks, occupied, crossable, allowCrossings);
                // …brak…
                if (path is null)
                {
                    // …dalej.
                    continue;
                }

                // …pełna trasa z portami…
                List<GridPoint> full = startSide is null ? path : [start, .. path];
                // …koniec…
                full.Add(end);
                // …taniej…
                if (cost < bestCost)
                {
                    // …koszt…
                    bestCost = cost;
                    // …trasa.
                    best = RouteGeometry.Simplify(full);
                }
            }
        }

        // Najlepsza.
        return best;
    }

    // Szukanie A* między dwoma punktami.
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
        // Kolejka priorytetowa (koszt, kolejność wstawienia dla determinizmu).
        PriorityQueue<(int X, int Y, int Dir), (int Total, int Order)> open = new();
        // Najlepsze znane koszty.
        Dictionary<(int, int, int), int> best = [];
        // Poprzednicy.
        Dictionary<(int, int, int), (int, int, int)> parent = [];
        // Licznik wstawień.
        int order = 0;
        // Stan startowy.
        (int, int, int) startState = (from.X, from.Y, firstDirection);
        // Koszt startu.
        best[startState] = 0;
        // Do kolejki.
        open.Enqueue(startState, (Heuristic(from.X, from.Y, to), order++));
        // Dopóki kolejka niepusta…
        while (open.TryDequeue(out (int X, int Y, int Dir) state, out _))
        {
            // …koszt stanu…
            int cost = best[state];
            // …cel…
            if (state.X == to.X && state.Y == to.Y)
            {
                // …trasa…
                List<GridPoint> path = [];
                // …od celu…
                (int, int, int) at = state;
                // …wstecz…
                while (true)
                {
                    // …punkt…
                    path.Add(new GridPoint(at.Item1, at.Item2));
                    // …brak poprzednika…
                    if (!parent.TryGetValue(at, out at))
                    {
                        // …koniec.
                        break;
                    }
                }

                // …od startu…
                path.Reverse();
                // …wynik.
                return (path, cost);
            }

            // Dla każdego kierunku…
            for (int d = 0; d < Directions.Length; d++)
            {
                // …zawracanie…
                if (state.Dir >= 0 && d == (state.Dir + 2) % 4)
                {
                    // …pomijamy.
                    continue;
                }

                // …krok…
                (int dx, int dy) = Directions[d];
                // …nowa kolumna…
                int nx = state.X + dx;
                // …nowy wiersz…
                int ny = state.Y + dy;
                // …poza obszarem…
                if (!area.Contains(new GridPoint(nx, ny)))
                {
                    // …pomijamy.
                    continue;
                }

                // …poziomo…
                bool horizontal = dy == 0;
                // …krawędź…
                long edge = Edge(Math.Min(state.X, nx), Math.Min(state.Y, ny), horizontal);
                // …bez skrzyżowań, a tu jest przewód…
                if (!allowCrossings && (nx != to.X || ny != to.Y) && crossable.Contains(Point(nx, ny)))
                {
                    // …pomijamy.
                    continue;
                }

                // …zakazana albo zajęta…
                if (blocked.Contains(edge) || occupied.Contains(edge))
                {
                    // …pomijamy.
                    continue;
                }

                // …koszt kroku: długość, załamanie, krawędzie, skrzyżowanie…
                int step = 1
                    + (state.Dir >= 0 && state.Dir != d ? BendCost : 0)
                    + (blockEdges.Contains(edge) ? BlockEdgeCost : edgeCells.Contains(edge) ? EdgeCost : 0)
                    + (nearBlocks.Contains(edge) ? NearBlockCost : 0)
                    + (crossable.Contains(Point(nx, ny)) ? CrossingCost : 0);
                // …nowy stan…
                (int, int, int) next = (nx, ny, d);
                // …koszt…
                int total = cost + step;
                // …lepszy…
                if (!best.TryGetValue(next, out int known) || total < known)
                {
                    // …koszt…
                    best[next] = total;
                    // …poprzednik…
                    parent[next] = (state.X, state.Y, state.Dir);
                    // …do kolejki.
                    open.Enqueue(next, (total + Heuristic(nx, ny, to), order++));
                }
            }
        }

        // Brak trasy.
        return (null, 0);
    }

    // Oszacowanie: odległość w kratkach.
    private static int Heuristic(int x, int y, GridPoint to) => Math.Abs(x - to.X) + Math.Abs(y - to.Y);

    // Czy odcinek przechodzi przez zajętą krawędź.
    private static bool EdgeIsTaken(GridPoint a, GridPoint b, HashSet<long> occupied)
    {
        // Liczba kroków.
        int steps = Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        // Brak…
        if (steps == 0)
        {
            // …nie.
            return false;
        }

        // Kierunek w poziomie.
        int dx = Math.Sign(b.X - a.X);
        // Kierunek w pionie.
        int dy = Math.Sign(b.Y - a.Y);
        // Dla każdego kroku…
        for (int i = 0; i < steps; i++)
        {
            // …kolumna…
            int x = a.X + (dx * i);
            // …wiersz…
            int y = a.Y + (dy * i);
            // …zajęta…
            if (occupied.Contains(Edge(Math.Min(x, x + dx), Math.Min(y, y + dy), dy == 0)))
            {
                // …tak.
                return true;
            }
        }

        // Nie.
        return false;
    }

    // Zaznacza krawędzie i punkty odcinka.
    private static void AddEdges(GridPoint a, GridPoint b, HashSet<long> occupied, HashSet<long> crossable)
    {
        // Kierunek w poziomie.
        int dx = Math.Sign(b.X - a.X);
        // Kierunek w pionie.
        int dy = Math.Sign(b.Y - a.Y);
        // Liczba kroków.
        int steps = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y);
        // Dla każdego kroku…
        for (int i = 0; i < steps; i++)
        {
            // …kolumna…
            int x = a.X + (dx * i);
            // …wiersz…
            int y = a.Y + (dy * i);
            // …krawędź zajęta…
            occupied.Add(Edge(Math.Min(x, x + dx), Math.Min(y, y + dy), dy == 0));
            // …punkt.
            crossable.Add(Point(x, y));
        }

        // Koniec odcinka.
        crossable.Add(Point(b.X, b.Y));
    }

    // Kierunek strony.
    private static (int Dx, int Dy) Vector(Side side) => side switch
    {
        // Lewa.
        Side.Left => (-1, 0),
        // Prawa.
        Side.Right => (1, 0),
        // Górna.
        Side.Top => (0, -1),
        // Dolna.
        _ => (0, 1),
    };

    // Numer kierunku.
    private static int DirectionOf(int dx, int dy) => Array.IndexOf(Directions, (dx, dy));

    // Klucz krawędzi siatki.
    private static long Edge(int x, int y, bool horizontal) => (((long)x + 100000) * 200001 + y + 100000) * 2 + (horizontal ? 1 : 0);

    // Klucz punktu siatki.
    private static long Point(int x, int y) => (((long)x + 100000) * 200001) + y + 100000;

    // Obszar szukania (prostokąt).
    private readonly record struct Area(int Left, int Top, int Right, int Bottom)
    {
        // Obszar: końce, przeszkody i trasy z marginesem.
        public static Area Of(GridPoint start, GridPoint end, IReadOnlyList<GridRectangle> obstacles, IReadOnlyList<ImmutableArray<GridPoint>> others)
        {
            // Lewo.
            int left = Math.Min(start.X, end.X);
            // Prawo.
            int right = Math.Max(start.X, end.X);
            // Góra.
            int top = Math.Min(start.Y, end.Y);
            // Dół.
            int bottom = Math.Max(start.Y, end.Y);
            // Dla każdej przeszkody…
            foreach (GridRectangle box in obstacles)
            {
                // …lewo…
                left = Math.Min(left, box.X);
                // …prawo…
                right = Math.Max(right, box.Right);
                // …góra…
                top = Math.Min(top, box.Y);
                // …dół.
                bottom = Math.Max(bottom, box.Bottom);
            }

            // Dla każdej trasy…
            foreach (ImmutableArray<GridPoint> route in others)
            {
                // …dla każdego punktu…
                foreach (GridPoint point in route)
                {
                    // …lewo…
                    left = Math.Min(left, point.X);
                    // …prawo…
                    right = Math.Max(right, point.X);
                    // …góra…
                    top = Math.Min(top, point.Y);
                    // …dół.
                    bottom = Math.Max(bottom, point.Y);
                }
            }

            // Z marginesem.
            return new Area(left - Margin, top - Margin, right + Margin, bottom + Margin);
        }

        // Czy punkt jest w obszarze.
        public bool Contains(GridPoint point) => point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
    }
}
