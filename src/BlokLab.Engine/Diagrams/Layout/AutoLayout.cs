// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Arranges a diagram the way it is drawn in class: the main path in one row from left to right, feedback paths in rows
/// below it (reversed blocks, sum inputs from below), parallel paths, disturbances and extra outputs in rows above it.
/// </summary>
// Samoczynne układanie schematu: tor główny w wierszu 0, pętle nad i pod nim; klasa statyczna.
public static class AutoLayout
{
    // Odstęp między elementami.
    private const int Gap = 3;
    // Odstęp wierszy.
    private const int RowSpacing = 7;
    // Margines zajętych przedziałów w wierszu.
    private const int IntervalMargin = 2;
    // Największe przesunięcie przy szukaniu miejsca.
    private const int MaximumShift = 40;

    /// <summary>Returns the diagram with new positions, orientations and sum input sides; the structure is unchanged.</summary>
    /// <param name="diagram">Diagram to arrange.</param>
    /// <returns>An arranged copy; the same input always gives the same layout.</returns>
    // Układa schemat bez wskazówek.
    public static Diagram Arrange(Diagram diagram) => Arrange(diagram, null, null);

    /// <summary>
    /// Like <see cref="Arrange(Diagram)"/>, but an element of the main path whose id is in <paramref name="mainColumns"/>
    /// stands at least at that column (its left edge), so that the main path of the next step of a reduction keeps the
    /// places of the previous one: the line stays where it was and only what the step changes moves.
    /// </summary>
    /// <param name="diagram">Diagram to arrange.</param>
    /// <param name="mainColumns">Wanted left columns of elements of the main path, by element id; null for none.</param>
    /// <param name="keptMain">
    /// Elements that were on the main path before the step: of the paths from the input to the output the one with most
    /// of them is the main path (then the one with most elements in <paramref name="mainColumns"/>, then the longest).
    /// </param>
    /// <param name="clearVerticals">
    /// When true, a side chain whose vertical wire to the main path would pass through a block of a nearer row goes to the
    /// other side of the main path if it fits there (interlocked loops: one below, one above, as drawn in class).
    /// </param>
    /// <param name="preferredSides">With <paramref name="clearVerticals"/>: the side (+1 below, −1 above) where an element stood before; a chain with such an element tries that side first.</param>
    // Układa schemat ze wskazówkami (kolumny toru głównego, zostające elementy, strony).
    public static Diagram Arrange(
        Diagram diagram,
        IReadOnlyDictionary<string, int>? mainColumns,
        IReadOnlySet<string>? keptMain = null,
        bool clearVerticals = false,
        IReadOnlyDictionary<string, int>? preferredSides = null)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Pusty…
        if (diagram.Elements.IsEmpty)
        {
            // …bez zmian.
            return diagram;
        }

        // A loop wider than the stretch of the main path between its ends widens that stretch, and everything is placed again.
        var widen = new Dictionary<string, int>(StringComparer.Ordinal);
        // Ułożenie.
        Arrangement arrangement;
        // Rundy poszerzania…
        for (int round = 0; ; round++)
        {
            // …nowe ułożenie…
            arrangement = new(diagram, mainColumns, keptMain, clearVerticals, preferredSides, widen);
            // …tor główny…
            arrangement.PlaceMainPath();
            // …łańcuchy boczne (pętle)…
            arrangement.PlaceSideChains();
            // …reszta…
            arrangement.PlaceLeftovers();
            // …nic do poszerzenia albo limit…
            if (arrangement.Widenings.Count == 0 || round >= MaximumWideningRounds)
            {
                // …koniec.
                break;
            }

            // …dla każdego poszerzenia…
            foreach ((string id, int extra) in arrangement.Widenings)
            {
                // …dodajemy kolumny.
                widen[id] = checked(widen.GetValueOrDefault(id) + extra);
            }
        }

        // Schemat z położeniami.
        return arrangement.Build();
    }

    // Limit rund poszerzania.
    private const int MaximumWideningRounds = 8;

    // Klasa wewnętrzna: jedno ułożenie schematu (stan i kroki układania).
    private sealed class Arrangement(
        Diagram diagram,
        IReadOnlyDictionary<string, int>? mainColumns,
        IReadOnlySet<string>? keptMain,
        bool clearVerticals,
        IReadOnlyDictionary<string, int>? preferredSides,
        IReadOnlyDictionary<string, int> widen)
    {
        // Elements of the main path that must move right (by the given columns) so that a loop fits between its ends.
        public Dictionary<string, int> Widenings { get; } = new(StringComparer.Ordinal);

        // The elements of the main path from the input to the output.
        private readonly List<string> _mainOrder = [];

        // Vertical wires from the main path down (side +1) or up (side −1) to the row of a placed chain.
        private readonly List<(int X, int Side, int Depth)> _verticals = [];
        // Elementy po id.
        private readonly Dictionary<string, Element> _elements = diagram.Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        // Kolejność elementów na liście.
        private readonly Dictionary<string, int> _order = diagram.Elements.Select((element, index) => (element.Id, index)).ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        // Postawione elementy.
        private readonly Dictionary<string, Placement> _placed = new(StringComparer.Ordinal);
        // Zajęte przedziały w wierszach.
        private readonly Dictionary<int, List<(int Left, int Right)>> _rowIntervals = [];
        // Przewody toru głównego.
        private readonly HashSet<string> _mainWires = new(StringComparer.Ordinal);
        // Sides (+1 below, -1 above) of a sum that a placed chain already enters; a second feedback goes to the other side.
        private readonly Dictionary<string, HashSet<int>> _sumClaims = new(StringComparer.Ordinal);

        // Stawia tor główny w wierszu 0, od lewej do prawej.
        public void PlaceMainPath()
        {
            // Najdłuższa ścieżka od wejścia do wyjścia.
            List<Wire> path = FindMainPath();
            // Elementy ścieżki (albo sam pierwszy element).
            List<string> ids = path.Count == 0
                ? [FirstInputOrElement().Id]
                : [path[0].From.ElementId, .. path.Select(wire => wire.To.ElementId)];
            // Dla każdego przewodu ścieżki…
            foreach (Wire wire in path)
            {
                // …zapamiętujemy.
                _mainWires.Add(wire.Id);
            }

            // Bieżąca kolumna.
            int cursor = 0;
            // Lewa krawędź toru.
            int left = 0;
            // Kolejność toru.
            _mainOrder.AddRange(ids);
            // Dla każdego elementu…
            foreach (string id in ids)
            {
                // …element…
                Element element = _elements[id];
                // …szerokość…
                (int width, _) = SizeOf(element, Orientation.Right);
                // …poszerzenie…
                cursor = checked(cursor + widen.GetValueOrDefault(id));
                // …kolumna: chciana, jeśli dalej, inaczej bieżąca…
                int place = mainColumns is not null && mainColumns.TryGetValue(id, out int wanted) && wanted > cursor ? wanted : cursor;
                // …pierwszy…
                if (id == ids[0])
                {
                    // …lewa krawędź…
                    left = place;
                }

                // …stawiamy…
                _placed[id] = new Placement(place, 0, Orientation.Right, width);
                // …następna kolumna.
                cursor = checked(place + width + Gap);
            }

            // Prawa krawędź.
            int right = cursor - Gap;
            // Wiersz 0 zajęty.
            _rowIntervals[0] = [(left, right)];
        }

        // Stawia łańcuchy boczne (pętle i gałęzie).
        public void PlaceSideChains()
        {
            // Rounds: each round places every chain whose anchors are already placed, shortest span first.
            while (true)
            {
                // …łańcuchy gotowe do postawienia…
                List<Chain> chains = FindChains();
                // …brak…
                if (chains.Count == 0)
                {
                    // …koniec.
                    return;
                }

                // …najkrótszy (potem w kolejności)…
                Chain chain = chains
                    .OrderBy(item => item.Span)
                    .ThenBy(item => item.Order)
                    .First();
                // …stawiamy.
                Place(chain);
            }
        }

        // Stawia pozostałe elementy w nowym wierszu.
        public void PlaceLeftovers()
        {
            // Niepostawione.
            List<Element> rest = [.. diagram.Elements.Where(element => !_placed.ContainsKey(element.Id))];
            // Brak…
            if (rest.Count == 0)
            {
                // …koniec.
                return;
            }

            // Wiersz pod wszystkimi.
            int row = _rowIntervals.Keys.DefaultIfEmpty(0).Max() + 1;
            // Kolumna.
            int cursor = 0;
            // Dla każdego…
            foreach (Element element in rest)
            {
                // …szerokość…
                (int width, _) = SizeOf(element, Orientation.Right);
                // …stawiamy…
                _placed[element.Id] = new Placement(cursor, row, Orientation.Right, width);
                // …następna kolumna.
                cursor = checked(cursor + width + Gap);
            }
        }

        // Buduje schemat z położeniami.
        public Diagram Build()
        {
            // Wynik.
            Diagram result = diagram;
            // Dla każdego elementu…
            foreach (Element element in diagram.Elements)
            {
                // …ułożenie…
                Placement placement = _placed[element.Id];
                // …wysokość…
                (_, int height) = SizeOf(element, placement.Orientation);
                // …położenie (środek w wierszu)…
                GridPoint position = new(placement.Left, checked((placement.Row * RowSpacing) - (height / 2)));
                // …element z położeniem i obrotem…
                Element arranged = element switch
                {
                    // …blok…
                    BlockElement block => block with { Position = position, Orientation = placement.Orientation },
                    // …sumator (także strony wejść)…
                    SumElement sum => sum with { Position = position, Orientation = placement.Orientation, Inputs = ArrangeInputs(sum, placement) },
                    // …inny…
                    _ => element with { Position = position },
                };
                // …podmieniamy.
                result = result.ReplaceElement(arranged);
            }

            // Wynik.
            return result;
        }

        // Longest input → output path in the graph without DFS back edges; ties prefer lower sum inputs, then wire order.
        // Between steps of a reduction the path through most of the former main path wins first (keptMain), then the one
        // through most anchored elements (mainColumns), so the line the steps are built on stays the same.
        private List<Wire> FindMainPath()
        {
            // Przewody wsteczne (sprzężenia).
            HashSet<string> backEdges = FindBackEdges();
            // Przewody w przód.
            Wire[] forward = [.. diagram.Wires.Where(wire => !backEdges.Contains(wire.Id))];
            // Najlepsze ścieżki od elementów.
            Dictionary<string, Route> best = new(StringComparer.Ordinal);
            // Kandydaci.
            List<Route> candidates = [];

            // Dla każdego wejścia…
            foreach (InputElement input in diagram.Elements.OfType<InputElement>())
            {
                // …najdłuższa ścieżka…
                Route result = Longest(input.Id);
                // …kończy się na wyjściu…
                if (result.Path.Count > 0 && _elements[result.Path[^1].To.ElementId] is OutputElement)
                {
                    // …kandydat z wagami.
                    candidates.Add(result with { Kept = result.Kept + Weight(keptMain, input.Id), Anchored = result.Anchored + Weight(mainColumns, input.Id) });
                }
            }

            // Najlepszy kandydat albo pusta ścieżka.
            return candidates.Count == 0
                ? []
                : candidates.OrderByDescending(item => item.Kept).ThenByDescending(item => item.Anchored).ThenByDescending(item => item.Length)
                    .ThenBy(item => item.Key, StringComparer.Ordinal).First().Path;

            // Funkcja lokalna: najlepsza ścieżka od elementu (z pamięcią).
            Route Longest(string id)
            {
                // Już znana…
                if (best.TryGetValue(id, out Route? known))
                {
                    // …zwracamy.
                    return known;
                }

                // Pusta ścieżka.
                Route choice = new(0, 0, 0, "", []);
                // Czy element to wyjście.
                bool reachesOutput = _elements[id] is OutputElement;
                // Dla każdego przewodu w przód z elementu…
                foreach (Wire wire in forward.Where(wire => wire.From.ElementId == id))
                {
                    // …cel…
                    string to = wire.To.ElementId;
                    // …ścieżka od celu…
                    Route next = Longest(to);
                    // …czy dochodzi do wyjścia…
                    bool nextReachesOutput = _elements[to] is OutputElement
                        || (next.Path.Count > 0 && _elements[next.Path[^1].To.ElementId] is OutputElement);
                    // …nie…
                    if (!nextReachesOutput)
                    {
                        // …dalej.
                        continue;
                    }

                    // …klucz rozstrzygający remisy…
                    string key = $"{wire.To.Index:D4}{_order[to]:D6}|{next.Key}";
                    // …kandydat…
                    Route candidate = new(next.Kept + Weight(keptMain, to), next.Anchored + Weight(mainColumns, to), next.Length + 1, key, [wire, .. next.Path]);
                    // …lepszy…
                    if (!reachesOutput || Better(candidate, choice))
                    {
                        // …wybieramy…
                        choice = candidate;
                        // …dochodzi.
                        reachesOutput = true;
                    }
                }

                // Zapamiętujemy.
                best[id] = choice;
                // Ścieżka.
                return choice;
            }

            // Funkcja lokalna: która ścieżka lepsza.
            static bool Better(Route a, Route b) =>
                a.Kept != b.Kept ? a.Kept > b.Kept
                : a.Anchored != b.Anchored ? a.Anchored > b.Anchored
                : a.Length != b.Length ? a.Length > b.Length
                : string.CompareOrdinal(a.Key, b.Key) < 0;
        }

        // Waga: 1, gdy id w zbiorze.
        private static int Weight(IReadOnlySet<string>? set, string id) => set is not null && set.Contains(id) ? 1 : 0;

        // Waga: 1, gdy id w słowniku.
        private static int Weight(IReadOnlyDictionary<string, int>? map, string id) => map is not null && map.ContainsKey(id) ? 1 : 0;

        // Przewody wsteczne (przeszukiwanie w głąb).
        private HashSet<string> FindBackEdges()
        {
            // Wynik.
            HashSet<string> backEdges = new(StringComparer.Ordinal);
            Dictionary<string, int> state = new(StringComparer.Ordinal); // 1 = on the stack, 2 = done
            // The input of the former main path first: its line decides which wires go forward.
            IEnumerable<Element> roots = diagram.Elements.OfType<InputElement>().OrderBy(input => Weight(keptMain, input.Id) == 1 ? 0 : 1)
                .Cast<Element>().Concat(diagram.Elements);
            // Dla każdego korzenia…
            foreach (Element root in roots)
            {
                // …odwiedzamy.
                Visit(root.Id);
            }

            // Przewody wsteczne.
            return backEdges;

            // Funkcja lokalna: odwiedza element.
            void Visit(string id)
            {
                // Już odwiedzony…
                if (state.ContainsKey(id))
                {
                    // …koniec.
                    return;
                }

                // Na stosie.
                state[id] = 1;
                // Dla każdego przewodu z elementu…
                foreach (Wire wire in diagram.Wires.Where(wire => wire.From.ElementId == id).OrderBy(wire => wire.To.Index))
                {
                    // …cel na stosie…
                    if (state.TryGetValue(wire.To.ElementId, out int targetState) && targetState == 1)
                    {
                        // …przewód wsteczny.
                        backEdges.Add(wire.Id);
                    }
                    // Inaczej…
                    else
                    {
                        // …odwiedzamy cel.
                        Visit(wire.To.ElementId);
                    }
                }

                // Gotowy.
                state[id] = 2;
            }
        }

        // Pierwsze wejście albo pierwszy element.
        private Element FirstInputOrElement() =>
            diagram.Elements.OfType<InputElement>().Cast<Element>().FirstOrDefault() ?? diagram.Elements[0];

        // A chain is a run of unplaced elements from a placed element (or an unplaced input) to a placed element (or a dead end).
        private List<Chain> FindChains()
        {
            // Łańcuchy.
            List<Chain> chains = [];
            // Zajęte elementy.
            HashSet<string> claimed = new(StringComparer.Ordinal);
            // Dla każdego przewodu…
            for (int index = 0; index < diagram.Wires.Length; index++)
            {
                // …przewód…
                Wire wire = diagram.Wires[index];
                // …z postawionego do niepostawionego, wolnego…
                if (!_placed.ContainsKey(wire.From.ElementId) || _placed.ContainsKey(wire.To.ElementId) || claimed.Contains(wire.To.ElementId))
                {
                    // …inaczej dalej.
                    continue;
                }

                // …elementy łańcucha…
                List<string> members = Follow(wire.To.ElementId, out string? endId);
                // …zajmujemy…
                claimed.UnionWith(members);
                // …łańcuch.
                chains.Add(MakeChain(wire.From.ElementId, members, endId, index));
            }

            // Dla każdego niepostawionego wejścia…
            foreach (InputElement input in diagram.Elements.OfType<InputElement>().Where(input => !_placed.ContainsKey(input.Id) && !claimed.Contains(input.Id)))
            {
                // …elementy łańcucha…
                List<string> members = Follow(input.Id, out string? endId);
                // …dochodzi do postawionego…
                if (endId is not null)
                {
                    // …zajmujemy…
                    claimed.UnionWith(members);
                    // …łańcuch.
                    chains.Add(MakeChain(null, members, endId, diagram.Wires.Length + _order[input.Id]));
                }
            }

            // Łańcuchy.
            return chains;
        }

        // Idzie po przewodach od elementu, aż dojdzie do postawionego (endId) albo końca.
        private List<string> Follow(string firstId, out string? endId)
        {
            // Elementy łańcucha.
            List<string> members = [firstId];
            // Bieżący.
            string current = firstId;
            // Koniec nieznany.
            endId = null;
            // Powtarzamy…
            while (true)
            {
                // …następny przewód…
                Wire? next = diagram.Wires.FirstOrDefault(wire => wire.From.ElementId == current);
                // …brak…
                if (next is null)
                {
                    // …koniec łańcucha.
                    return members;
                }

                // …cel postawiony…
                if (_placed.ContainsKey(next.To.ElementId))
                {
                    // …koniec w nim…
                    endId = next.To.ElementId;
                    // …łańcuch.
                    return members;
                }

                // …cykl…
                if (members.Contains(next.To.ElementId))
                {
                    // …koniec.
                    return members;
                }

                // …dalej…
                current = next.To.ElementId;
                // …dodajemy.
                members.Add(current);
            }
        }

        // Tworzy łańcuch: miejsce, strona, obrót.
        private Chain MakeChain(string? startId, List<string> members, string? endId, int order)
        {
            // Kolumna początku.
            int? startX = startId is null ? null : _placed[startId].CenterX;
            // Kolumna końca.
            int? endX = endId is null ? null : _placed[endId].CenterX;
            // Wiersz zaczepienia.
            int anchorRow = startId is not null ? _placed[startId].Row : endId is not null ? _placed[endId].Row : 0;
            // Czy łańcuch biegnie wstecz (sprzężenie).
            bool backward = startX is not null && endX is not null && endX <= startX;

            // Feedback goes below the main path, everything else above; a chain leaving a side row stays on that side.
            int side = anchorRow != 0 ? Math.Sign(anchorRow) : backward ? 1 : -1;
            // A side of the sum that another chain already enters is taken: the chain goes to the other side of the main path.
            if (anchorRow == 0 && endId is not null && _elements[endId] is SumElement
                && _sumClaims.TryGetValue(endId, out HashSet<int>? claimed) && claimed.Contains(side) && !claimed.Contains(-side))
            {
                // Druga strona.
                side = -side;
            }

            // Wstecz: bloki w lewo.
            Orientation orientation = backward ? Orientation.Left : Orientation.Right;
            // Szerokości.
            int[] widths = [.. members.Select(id => SizeOf(_elements[id], orientation).Width)];
            // Łączna szerokość.
            int total = widths.Sum() + (Gap * (members.Count - 1));

            // Lewa krawędź.
            int left;
            // Oba końce znane…
            if (startX is not null && endX is not null)
            {
                // …na środku między nimi.
                left = (int)Math.Floor(((startX.Value + endX.Value) / 2.0) - (total / 2.0));
            }
            // Tylko początek…
            else if (startX is not null)
            {
                // …za nim.
                left = checked(startX.Value + Gap);
            }
            // Tylko koniec…
            else
            {
                // …przed nim.
                left = checked(endX!.Value - Gap - total);
            }

            // Z dala od portów.
            left = ShiftClearOfPorts(members, widths, left, orientation, startId, endId);
            // Lewy zasięg.
            int spanLeft = Math.Min(left, Math.Min(startX ?? left, endX ?? left));
            // Prawy zasięg.
            int spanRight = Math.Max(left + total, Math.Max(startX ?? left + total, endX ?? left + total));
            // Pierwszy poziom.
            int startLevel = Math.Max(1, Math.Abs(anchorRow));
            // Łańcuch.
            return new Chain(members, widths, left, orientation, side, startLevel, spanLeft, spanRight, order, endId) { StartId = startId, StartX = startX, EndX = endX };
        }

        // Moves the chain sideways so that none of its blocks sits right under (or over) a port that one of its members
        // is wired to; otherwise that wire would have to pass through the block.
        private int ShiftClearOfPorts(List<string> members, int[] widths, int left, Orientation orientation, string? startId, string? endId)
        {
            // Id elementów łańcucha.
            HashSet<string> memberIds = new(members, StringComparer.Ordinal);
            // Kolumny obcych portów połączonych z łańcuchem.
            int[] foreignX = [.. diagram.Wires
                .Select(wire => memberIds.Contains(wire.From.ElementId) ? wire.To.ElementId : memberIds.Contains(wire.To.ElementId) ? wire.From.ElementId : null)
                .Where(id => id is not null && id != startId && id != endId && _placed.ContainsKey(id))
                .Select(id => _placed[id!].CenterX)
                .Distinct()];
            // Brak…
            if (foreignX.Length == 0)
            {
                // …bez zmian.
                return left;
            }

            // Coraz dalej…
            for (int distance = 0; distance <= MaximumShift; distance++)
            {
                // …w prawo i w lewo…
                foreach (int candidate in new[] { left + distance, left - distance })
                {
                    // …wolne…
                    if (BlocksClear(candidate))
                    {
                        // …zwracamy.
                        return candidate;
                    }
                }
            }

            // Bez zmian.
            return left;

            // Funkcja lokalna: czy żaden blok nie stoi nad obcym portem.
            bool BlocksClear(int candidateLeft)
            {
                // Kolumna.
                int cursor = candidateLeft;
                // Kolejność bloków.
                IEnumerable<int> order = orientation == Orientation.Left
                    ? Enumerable.Range(0, members.Count).Reverse()
                    : Enumerable.Range(0, members.Count);
                // Dla każdego…
                foreach (int index in order)
                {
                    // …lewa…
                    int blockLeft = cursor;
                    // …prawa…
                    int blockRight = cursor + widths[index];
                    // …nad portem…
                    if (widths[index] > 0 && foreignX.Any(x => x >= blockLeft && x <= blockRight))
                    {
                        // …nie.
                        return false;
                    }

                    // …następny.
                    cursor = checked(cursor + widths[index] + Gap);
                }

                // Tak.
                return true;
            }
        }

        // Stawia łańcuch w pierwszym wolnym wierszu po jego stronie.
        private void Place(Chain chain)
        {
            // Poszerzenie toru głównego.
            NoteWidening(chain);
            // Tryb kroków i udało się bez pionów…
            if (clearVerticals && TryPlaceClear(chain))
            {
                // …koniec.
                return;
            }

            // Poziom.
            int level = chain.StartLevel;
            // Powtarzamy…
            while (true)
            {
                // …wiersz…
                int row = chain.Side * level;
                // …zajęte przedziały…
                List<(int Left, int Right)> intervals = _rowIntervals.TryGetValue(row, out List<(int Left, int Right)>? existing) ? existing : [];
                // …czy wolne…
                bool free = intervals.All(interval =>
                    chain.SpanRight + IntervalMargin <= interval.Left || interval.Right + IntervalMargin <= chain.SpanLeft);
                // …wolne…
                if (free)
                {
                    // …zajmujemy…
                    intervals.Add((chain.SpanLeft, chain.SpanRight));
                    // …zapamiętujemy…
                    _rowIntervals[row] = intervals;
                    // …kończy się w sumatorze…
                    if (chain.EndId is not null && _elements[chain.EndId] is SumElement)
                    {
                        // …brak zbioru stron…
                        if (!_sumClaims.TryGetValue(chain.EndId, out HashSet<int>? claims))
                        {
                            // …nowy…
                            claims = [];
                            // …zapamiętujemy…
                            _sumClaims[chain.EndId] = claims;
                        }

                        // …strona zajęta…
                        claims.Add(chain.Side);
                    }

                    // …stawiamy elementy…
                    PlaceMembers(chain, row);
                    // …koniec.
                    return;
                }

                // …następny poziom.
                level++;
            }
        }

        // A loop with both ends on the main path needs the stretch between them to be as wide as its blocks and a gap on
        // each side; otherwise the element of the main path at its right end moves right by what is missing.
        private void NoteWidening(Chain chain)
        {
            // Początek nie na torze głównym…
            if (chain.StartId is not { } startId || _placed[startId].Row != 0)
            {
                // …nic.
                return;
            }

            // Szerokość łańcucha.
            int total = chain.Widths.Sum() + (Gap * (chain.Members.Count - 1));
            // Koniec nie na torze głównym…
            if (chain.EndId is not { } endId || _placed[endId].Row != 0)
            {
                // A branch forward that does not come back to the main path: the next element of the main path (towards
                // the output) stands beyond its end, so the output stays the rightmost element.
                int next = _mainOrder.IndexOf(startId) + 1;
                // …gałąź w przód…
                if (chain.Orientation == Orientation.Right && next > 0 && next < _mainOrder.Count)
                {
                    // …ile brakuje…
                    int lacking = checked(chain.Left + total + Gap - _placed[_mainOrder[next]].Left);
                    // …brakuje…
                    if (lacking > 0)
                    {
                        // …poszerzenie.
                        Widenings[_mainOrder[next]] = Math.Max(Widenings.GetValueOrDefault(_mainOrder[next]), lacking);
                    }
                }

                // …koniec.
                return;
            }

            // Pętla na jednym elemencie albo brak kolumn…
            if (startId == endId || chain.StartX is not int startX || chain.EndX is not int endX)
            {
                // …nic.
                return;
            }

            // Ile brakuje.
            int missing = checked(total + (2 * Gap) - Math.Abs(endX - startX));
            // Brakuje…
            if (missing > 0)
            {
                // …prawy koniec…
                string right = startX > endX ? startId : endId;
                // …poszerzenie.
                Widenings[right] = Math.Max(Widenings.GetValueOrDefault(right), missing);
            }
        }

        // The nearest row on either side (its own side first) where the chain fits and no vertical wire passes through a
        // block: neither the wires of this chain through the rows between it and the main path, nor earlier wires through it.
        private bool TryPlaceClear(Chain chain)
        {
            // Kolumny końców.
            int[] anchors = [.. new[] { chain.StartX, chain.EndX }.OfType<int>()];
            // Czy z toru głównego.
            bool fromMain = chain.StartLevel == 1;
            // Kolejne poziomy…
            for (int level = chain.StartLevel; level < chain.StartLevel + 4; level++)
            {
                // …strona preferowana…
                int first = chain.Members.Select(id => preferredSides is not null && preferredSides.TryGetValue(id, out int was) ? was : 0).FirstOrDefault(was => was != 0, chain.Side);
                // …dla obu stron…
                foreach (int side in fromMain ? new[] { first, -first } : [chain.Side])
                {
                    // …druga strona zajęta w sumatorze…
                    if (side != first && (chain.EndId is not null && _sumClaims.TryGetValue(chain.EndId, out HashSet<int>? claims) && claims.Contains(side)))
                    {
                        // …pomijamy.
                        continue;
                    }

                    // …wiersz…
                    int row = side * level;
                    // …przedziały…
                    List<(int Left, int Right)> intervals = _rowIntervals.TryGetValue(row, out List<(int Left, int Right)>? existing) ? existing : [];
                    // …czy wolne…
                    bool free = intervals.All(interval => chain.SpanRight + IntervalMargin <= interval.Left || interval.Right + IntervalMargin <= chain.SpanLeft);
                    // …zajęte albo piony kolidują…
                    if (!free || !fromMain || !VerticalsClear(chain, anchors, side, level))
                    {
                        // …dalej.
                        continue;
                    }

                    // …zajmujemy…
                    intervals.Add((chain.SpanLeft, chain.SpanRight));
                    // …zapamiętujemy…
                    _rowIntervals[row] = intervals;
                    // …kończy się w sumatorze…
                    if (chain.EndId is not null && _elements[chain.EndId] is SumElement)
                    {
                        // …brak zbioru stron…
                        if (!_sumClaims.TryGetValue(chain.EndId, out HashSet<int>? sides))
                        {
                            // …nowy…
                            sides = [];
                            // …zapamiętujemy…
                            _sumClaims[chain.EndId] = sides;
                        }

                        // …strona zajęta…
                        sides.Add(side);
                    }

                    // …dla każdego końca…
                    foreach (int x in anchors)
                    {
                        // …pion.
                        _verticals.Add((x, side, level));
                    }

                    // …stawiamy…
                    PlaceMembers(chain, row);
                    // …udało się.
                    return true;
                }
            }

            // Nie udało się.
            return false;
        }

        // Czy piony nie przechodzą przez bloki.
        private bool VerticalsClear(Chain chain, int[] anchors, int side, int level)
        {
            // This chain's wires down to its row pass the rows between.
            foreach (Placement placed in _placed.Values.Where(p => p.Row != 0 && Math.Sign(p.Row) == side && Math.Abs(p.Row) < level))
            {
                // Pion przez blok…
                if (anchors.Any(x => x >= placed.Left - 1 && x <= placed.Left + placed.Width + 1))
                {
                    // …nie.
                    return false;
                }
            }

            // Wires of chains further out pass this row: no block of this chain may stand on them.
            int cursor = chain.Left;
            // Dla każdego bloku łańcucha…
            foreach (int width in chain.Widths)
            {
                // …lewa…
                int left = cursor;
                // …pion dalszego łańcucha przez blok…
                if (_verticals.Any(v => v.Side == side && v.Depth > level && v.X >= left - 1 && v.X <= left + width + 1))
                {
                    // …nie.
                    return false;
                }

                // …następny.
                cursor = checked(cursor + width + Gap);
            }

            // Tak.
            return true;
        }

        // Stawia elementy łańcucha w wierszu.
        private void PlaceMembers(Chain chain, int row)
        {
            // Signal flows left to right in a forward chain and right to left in a feedback chain.
            int cursor = chain.Left;
            // Kolejność.
            IEnumerable<int> order = chain.Orientation == Orientation.Left
                ? Enumerable.Range(0, chain.Members.Count).Reverse()
                : Enumerable.Range(0, chain.Members.Count);
            // Dla każdego…
            foreach (int index in order)
            {
                // …id…
                string id = chain.Members[index];
                // …stawiamy…
                _placed[id] = new Placement(cursor, row, chain.Orientation, chain.Widths[index]);
                // …następna kolumna.
                cursor = checked(cursor + chain.Widths[index] + Gap);
            }
        }

        // Strony wejść sumatora zależne od położenia źródeł.
        private ImmutableArray<SumInput> ArrangeInputs(SumElement sum, Placement placement)
        {
            // Strona wejścia z toru.
            Side forwardSide = placement.Orientation == Orientation.Left ? Side.Right : Side.Left;
            // Strona wyjścia.
            Side outputSide = placement.Orientation == Orientation.Left ? Side.Left : Side.Right;
            // Chciane strony.
            Side?[] wanted = new Side?[sum.Inputs.Length];
            // Dla każdego przewodu do sumatora…
            foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
            {
                // …źródło…
                Placement source = _placed[wire.From.ElementId];
                // …czy przed sumatorem w kierunku sygnału…
                bool inFlow = placement.Orientation == Orientation.Left ? source.CenterX > placement.CenterX : source.CenterX < placement.CenterX;
                // …strona: dół, góra, przód albo od strony wiersza.
                wanted[wire.To.Index] = source.Row > placement.Row ? Side.Bottom
                    : source.Row < placement.Row ? Side.Top
                    : inFlow ? forwardSide
                    : placement.Row < 0 ? Side.Top : Side.Bottom;
            }

            // The main-path input claims its side first, then inputs from other rows (their side follows the geometry);
            // a direct wire within the row can use any free side, so it gives way.
            int[] indices = [.. Enumerable.Range(0, sum.Inputs.Length)
                .OrderBy(index => InputPriority(sum, index, placement))
                .ThenBy(index => index)];
            // Zajęte strony.
            HashSet<Side> used = [];
            // Wejścia.
            SumInput[] inputs = [.. sum.Inputs];
            // Bez miejsca.
            List<int> leftover = [];
            // Dla każdego wejścia według ważności…
            foreach (int index in indices)
            {
                // …strona…
                Side side = wanted[index] ?? sum.Inputs[index].Side;
                // …zajęta albo wyjście…
                if (used.Contains(side) || side == outputSide)
                {
                    // …na później…
                    leftover.Add(index);
                    // …dalej.
                    continue;
                }

                // …zajmujemy…
                used.Add(side);
                // …ustawiamy.
                inputs[index] = sum.Inputs[index] with { Side = side };
            }

            // An input whose side is taken moves to a free side; when none is left (a sum with more than three inputs)
            // it shares the side of its geometry, and the router brings its wire to the shared port along the edge.
            foreach (int index in leftover)
            {
                // Strona.
                Side side = wanted[index] ?? sum.Inputs[index].Side;
                // Możliwości.
                Side[] options = [side, Side.Bottom, Side.Top, forwardSide];
                // Pierwsza wolna.
                Side? free = options.Cast<Side?>().FirstOrDefault(option => option != outputSide && !used.Contains(option!.Value));
                // Jest…
                if (free is { } chosen)
                {
                    // …bierzemy.
                    side = chosen;
                }
                // Tylko wyjście…
                else if (side == outputSide)
                {
                    // …inna.
                    side = options.First(option => option != outputSide);
                }

                // Zajmujemy.
                used.Add(side);
                // Ustawiamy.
                inputs[index] = sum.Inputs[index] with { Side = side };
            }

            // Wejścia.
            return [.. inputs];
        }

        // Ważność wejścia: tor główny, inny wiersz, ten sam wiersz, brak.
        private int InputPriority(SumElement sum, int index, Placement placement)
        {
            // Przewód do wejścia.
            Wire? wire = diagram.Wires.FirstOrDefault(wire => wire.To.ElementId == sum.Id && wire.To.Index == index);
            // Brak…
            if (wire is null)
            {
                // …najmniej ważne.
                return 3;
            }

            // Ważność.
            return _mainWires.Contains(wire.Id) ? 0 : _placed[wire.From.ElementId].Row != placement.Row ? 1 : 2;
        }

        // Rozmiar elementu przy danym obrocie.
        private static (int Width, int Height) SizeOf(Element element, Orientation orientation)
        {
            // Element obrócony…
            Element oriented = element switch
            {
                // …blok…
                BlockElement block => block with { Orientation = orientation },
                // …sumator…
                SumElement sum => sum with { Orientation = orientation },
                // …inny.
                _ => element,
            };
            // Prostokąt.
            GridRectangle bounds = new ElementGeometry(oriented).Bounds;
            // Rozmiar.
            return (bounds.Width, bounds.Height);
        }
    }

    // Ścieżka: wagi, długość, klucz, przewody.
    private sealed record Route(int Kept, int Anchored, int Length, string Key, List<Wire> Path);

    // Ułożenie elementu: kolumna, wiersz, obrót, szerokość.
    private sealed record Placement(int Left, int Row, Orientation Orientation, int Width)
    {
        // Środek w poziomie.
        public int CenterX => Left + (Width / 2);
    }

    // Łańcuch elementów do postawienia.
    private sealed record Chain(
        List<string> Members,
        int[] Widths,
        int Left,
        Orientation Orientation,
        int Side,
        int StartLevel,
        int SpanLeft,
        int SpanRight,
        int Order,
        string? EndId)
    {
        // Zasięg.
        public int Span => SpanRight - SpanLeft;

        // Id początku.
        public string? StartId { get; init; }

        // Kolumna początku.
        public int? StartX { get; init; }

        // Kolumna końca.
        public int? EndX { get; init; }
    }
}
