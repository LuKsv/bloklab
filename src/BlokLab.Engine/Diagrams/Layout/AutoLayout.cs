using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Arranges a diagram the way it is drawn in class: the main path in one row from left to right, feedback paths in rows
/// below it (reversed blocks, sum inputs from below), parallel paths, disturbances and extra outputs in rows above it.
/// </summary>
public static class AutoLayout
{
    private const int Gap = 3;
    private const int RowSpacing = 7;
    private const int IntervalMargin = 2;
    private const int MaximumShift = 40;

    /// <summary>Returns the diagram with new positions, orientations and sum input sides; the structure is unchanged.</summary>
    /// <param name="diagram">Diagram to arrange.</param>
    /// <returns>An arranged copy; the same input always gives the same layout.</returns>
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
    public static Diagram Arrange(
        Diagram diagram,
        IReadOnlyDictionary<string, int>? mainColumns,
        IReadOnlySet<string>? keptMain = null,
        bool clearVerticals = false,
        IReadOnlyDictionary<string, int>? preferredSides = null)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (diagram.Elements.IsEmpty)
        {
            return diagram;
        }

        // A loop wider than the stretch of the main path between its ends widens that stretch, and everything is placed again.
        var widen = new Dictionary<string, int>(StringComparer.Ordinal);
        Arrangement arrangement;
        for (int round = 0; ; round++)
        {
            arrangement = new(diagram, mainColumns, keptMain, clearVerticals, preferredSides, widen);
            arrangement.PlaceMainPath();
            arrangement.PlaceSideChains();
            arrangement.PlaceLeftovers();
            if (arrangement.Widenings.Count == 0 || round >= MaximumWideningRounds)
            {
                break;
            }

            foreach ((string id, int extra) in arrangement.Widenings)
            {
                widen[id] = checked(widen.GetValueOrDefault(id) + extra);
            }
        }

        return arrangement.Build();
    }

    private const int MaximumWideningRounds = 8;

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
        private readonly Dictionary<string, Element> _elements = diagram.Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        private readonly Dictionary<string, int> _order = diagram.Elements.Select((element, index) => (element.Id, index)).ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        private readonly Dictionary<string, Placement> _placed = new(StringComparer.Ordinal);
        private readonly Dictionary<int, List<(int Left, int Right)>> _rowIntervals = [];
        private readonly HashSet<string> _mainWires = new(StringComparer.Ordinal);
        // Sides (+1 below, -1 above) of a sum that a placed chain already enters; a second feedback goes to the other side.
        private readonly Dictionary<string, HashSet<int>> _sumClaims = new(StringComparer.Ordinal);

        public void PlaceMainPath()
        {
            List<Wire> path = FindMainPath();
            List<string> ids = path.Count == 0
                ? [FirstInputOrElement().Id]
                : [path[0].From.ElementId, .. path.Select(wire => wire.To.ElementId)];
            foreach (Wire wire in path)
            {
                _mainWires.Add(wire.Id);
            }

            int cursor = 0;
            int left = 0;
            _mainOrder.AddRange(ids);
            foreach (string id in ids)
            {
                Element element = _elements[id];
                (int width, _) = SizeOf(element, Orientation.Right);
                cursor = checked(cursor + widen.GetValueOrDefault(id));
                int place = mainColumns is not null && mainColumns.TryGetValue(id, out int wanted) && wanted > cursor ? wanted : cursor;
                if (id == ids[0])
                {
                    left = place;
                }

                _placed[id] = new Placement(place, 0, Orientation.Right, width);
                cursor = checked(place + width + Gap);
            }

            int right = cursor - Gap;
            _rowIntervals[0] = [(left, right)];
        }

        public void PlaceSideChains()
        {
            // Rounds: each round places every chain whose anchors are already placed, shortest span first.
            while (true)
            {
                List<Chain> chains = FindChains();
                if (chains.Count == 0)
                {
                    return;
                }

                Chain chain = chains
                    .OrderBy(item => item.Span)
                    .ThenBy(item => item.Order)
                    .First();
                Place(chain);
            }
        }

        public void PlaceLeftovers()
        {
            List<Element> rest = [.. diagram.Elements.Where(element => !_placed.ContainsKey(element.Id))];
            if (rest.Count == 0)
            {
                return;
            }

            int row = _rowIntervals.Keys.DefaultIfEmpty(0).Max() + 1;
            int cursor = 0;
            foreach (Element element in rest)
            {
                (int width, _) = SizeOf(element, Orientation.Right);
                _placed[element.Id] = new Placement(cursor, row, Orientation.Right, width);
                cursor = checked(cursor + width + Gap);
            }
        }

        public Diagram Build()
        {
            Diagram result = diagram;
            foreach (Element element in diagram.Elements)
            {
                Placement placement = _placed[element.Id];
                (_, int height) = SizeOf(element, placement.Orientation);
                GridPoint position = new(placement.Left, checked((placement.Row * RowSpacing) - (height / 2)));
                Element arranged = element switch
                {
                    BlockElement block => block with { Position = position, Orientation = placement.Orientation },
                    SumElement sum => sum with { Position = position, Orientation = placement.Orientation, Inputs = ArrangeInputs(sum, placement) },
                    _ => element with { Position = position },
                };
                result = result.ReplaceElement(arranged);
            }

            return result;
        }

        // Longest input → output path in the graph without DFS back edges; ties prefer lower sum inputs, then wire order.
        // Between steps of a reduction the path through most of the former main path wins first (keptMain), then the one
        // through most anchored elements (mainColumns), so the line the steps are built on stays the same.
        private List<Wire> FindMainPath()
        {
            HashSet<string> backEdges = FindBackEdges();
            Wire[] forward = [.. diagram.Wires.Where(wire => !backEdges.Contains(wire.Id))];
            Dictionary<string, Route> best = new(StringComparer.Ordinal);
            List<Route> candidates = [];

            foreach (InputElement input in diagram.Elements.OfType<InputElement>())
            {
                Route result = Longest(input.Id);
                if (result.Path.Count > 0 && _elements[result.Path[^1].To.ElementId] is OutputElement)
                {
                    candidates.Add(result with { Kept = result.Kept + Weight(keptMain, input.Id), Anchored = result.Anchored + Weight(mainColumns, input.Id) });
                }
            }

            return candidates.Count == 0
                ? []
                : candidates.OrderByDescending(item => item.Kept).ThenByDescending(item => item.Anchored).ThenByDescending(item => item.Length)
                    .ThenBy(item => item.Key, StringComparer.Ordinal).First().Path;

            Route Longest(string id)
            {
                if (best.TryGetValue(id, out Route? known))
                {
                    return known;
                }

                Route choice = new(0, 0, 0, "", []);
                bool reachesOutput = _elements[id] is OutputElement;
                foreach (Wire wire in forward.Where(wire => wire.From.ElementId == id))
                {
                    string to = wire.To.ElementId;
                    Route next = Longest(to);
                    bool nextReachesOutput = _elements[to] is OutputElement
                        || (next.Path.Count > 0 && _elements[next.Path[^1].To.ElementId] is OutputElement);
                    if (!nextReachesOutput)
                    {
                        continue;
                    }

                    string key = $"{wire.To.Index:D4}{_order[to]:D6}|{next.Key}";
                    Route candidate = new(next.Kept + Weight(keptMain, to), next.Anchored + Weight(mainColumns, to), next.Length + 1, key, [wire, .. next.Path]);
                    if (!reachesOutput || Better(candidate, choice))
                    {
                        choice = candidate;
                        reachesOutput = true;
                    }
                }

                best[id] = choice;
                return choice;
            }

            static bool Better(Route a, Route b) =>
                a.Kept != b.Kept ? a.Kept > b.Kept
                : a.Anchored != b.Anchored ? a.Anchored > b.Anchored
                : a.Length != b.Length ? a.Length > b.Length
                : string.CompareOrdinal(a.Key, b.Key) < 0;
        }

        private static int Weight(IReadOnlySet<string>? set, string id) => set is not null && set.Contains(id) ? 1 : 0;

        private static int Weight(IReadOnlyDictionary<string, int>? map, string id) => map is not null && map.ContainsKey(id) ? 1 : 0;

        private HashSet<string> FindBackEdges()
        {
            HashSet<string> backEdges = new(StringComparer.Ordinal);
            Dictionary<string, int> state = new(StringComparer.Ordinal); // 1 = on the stack, 2 = done
            // The input of the former main path first: its line decides which wires go forward.
            IEnumerable<Element> roots = diagram.Elements.OfType<InputElement>().OrderBy(input => Weight(keptMain, input.Id) == 1 ? 0 : 1)
                .Cast<Element>().Concat(diagram.Elements);
            foreach (Element root in roots)
            {
                Visit(root.Id);
            }

            return backEdges;

            void Visit(string id)
            {
                if (state.ContainsKey(id))
                {
                    return;
                }

                state[id] = 1;
                foreach (Wire wire in diagram.Wires.Where(wire => wire.From.ElementId == id).OrderBy(wire => wire.To.Index))
                {
                    if (state.TryGetValue(wire.To.ElementId, out int targetState) && targetState == 1)
                    {
                        backEdges.Add(wire.Id);
                    }
                    else
                    {
                        Visit(wire.To.ElementId);
                    }
                }

                state[id] = 2;
            }
        }

        private Element FirstInputOrElement() =>
            diagram.Elements.OfType<InputElement>().Cast<Element>().FirstOrDefault() ?? diagram.Elements[0];

        // A chain is a run of unplaced elements from a placed element (or an unplaced input) to a placed element (or a dead end).
        private List<Chain> FindChains()
        {
            List<Chain> chains = [];
            HashSet<string> claimed = new(StringComparer.Ordinal);
            for (int index = 0; index < diagram.Wires.Length; index++)
            {
                Wire wire = diagram.Wires[index];
                if (!_placed.ContainsKey(wire.From.ElementId) || _placed.ContainsKey(wire.To.ElementId) || claimed.Contains(wire.To.ElementId))
                {
                    continue;
                }

                List<string> members = Follow(wire.To.ElementId, out string? endId);
                claimed.UnionWith(members);
                chains.Add(MakeChain(wire.From.ElementId, members, endId, index));
            }

            foreach (InputElement input in diagram.Elements.OfType<InputElement>().Where(input => !_placed.ContainsKey(input.Id) && !claimed.Contains(input.Id)))
            {
                List<string> members = Follow(input.Id, out string? endId);
                if (endId is not null)
                {
                    claimed.UnionWith(members);
                    chains.Add(MakeChain(null, members, endId, diagram.Wires.Length + _order[input.Id]));
                }
            }

            return chains;
        }

        private List<string> Follow(string firstId, out string? endId)
        {
            List<string> members = [firstId];
            string current = firstId;
            endId = null;
            while (true)
            {
                Wire? next = diagram.Wires.FirstOrDefault(wire => wire.From.ElementId == current);
                if (next is null)
                {
                    return members;
                }

                if (_placed.ContainsKey(next.To.ElementId))
                {
                    endId = next.To.ElementId;
                    return members;
                }

                if (members.Contains(next.To.ElementId))
                {
                    return members;
                }

                current = next.To.ElementId;
                members.Add(current);
            }
        }

        private Chain MakeChain(string? startId, List<string> members, string? endId, int order)
        {
            int? startX = startId is null ? null : _placed[startId].CenterX;
            int? endX = endId is null ? null : _placed[endId].CenterX;
            int anchorRow = startId is not null ? _placed[startId].Row : endId is not null ? _placed[endId].Row : 0;
            bool backward = startX is not null && endX is not null && endX <= startX;

            // Feedback goes below the main path, everything else above; a chain leaving a side row stays on that side.
            int side = anchorRow != 0 ? Math.Sign(anchorRow) : backward ? 1 : -1;
            // A side of the sum that another chain already enters is taken: the chain goes to the other side of the main path.
            if (anchorRow == 0 && endId is not null && _elements[endId] is SumElement
                && _sumClaims.TryGetValue(endId, out HashSet<int>? claimed) && claimed.Contains(side) && !claimed.Contains(-side))
            {
                side = -side;
            }

            Orientation orientation = backward ? Orientation.Left : Orientation.Right;
            int[] widths = [.. members.Select(id => SizeOf(_elements[id], orientation).Width)];
            int total = widths.Sum() + (Gap * (members.Count - 1));

            int left;
            if (startX is not null && endX is not null)
            {
                left = (int)Math.Floor(((startX.Value + endX.Value) / 2.0) - (total / 2.0));
            }
            else if (startX is not null)
            {
                left = checked(startX.Value + Gap);
            }
            else
            {
                left = checked(endX!.Value - Gap - total);
            }

            left = ShiftClearOfPorts(members, widths, left, orientation, startId, endId);
            int spanLeft = Math.Min(left, Math.Min(startX ?? left, endX ?? left));
            int spanRight = Math.Max(left + total, Math.Max(startX ?? left + total, endX ?? left + total));
            int startLevel = Math.Max(1, Math.Abs(anchorRow));
            return new Chain(members, widths, left, orientation, side, startLevel, spanLeft, spanRight, order, endId) { StartId = startId, StartX = startX, EndX = endX };
        }

        // Moves the chain sideways so that none of its blocks sits right under (or over) a port that one of its members
        // is wired to; otherwise that wire would have to pass through the block.
        private int ShiftClearOfPorts(List<string> members, int[] widths, int left, Orientation orientation, string? startId, string? endId)
        {
            HashSet<string> memberIds = new(members, StringComparer.Ordinal);
            int[] foreignX = [.. diagram.Wires
                .Select(wire => memberIds.Contains(wire.From.ElementId) ? wire.To.ElementId : memberIds.Contains(wire.To.ElementId) ? wire.From.ElementId : null)
                .Where(id => id is not null && id != startId && id != endId && _placed.ContainsKey(id))
                .Select(id => _placed[id!].CenterX)
                .Distinct()];
            if (foreignX.Length == 0)
            {
                return left;
            }

            for (int distance = 0; distance <= MaximumShift; distance++)
            {
                foreach (int candidate in new[] { left + distance, left - distance })
                {
                    if (BlocksClear(candidate))
                    {
                        return candidate;
                    }
                }
            }

            return left;

            bool BlocksClear(int candidateLeft)
            {
                int cursor = candidateLeft;
                IEnumerable<int> order = orientation == Orientation.Left
                    ? Enumerable.Range(0, members.Count).Reverse()
                    : Enumerable.Range(0, members.Count);
                foreach (int index in order)
                {
                    int blockLeft = cursor;
                    int blockRight = cursor + widths[index];
                    if (widths[index] > 0 && foreignX.Any(x => x >= blockLeft && x <= blockRight))
                    {
                        return false;
                    }

                    cursor = checked(cursor + widths[index] + Gap);
                }

                return true;
            }
        }

        private void Place(Chain chain)
        {
            NoteWidening(chain);
            if (clearVerticals && TryPlaceClear(chain))
            {
                return;
            }

            int level = chain.StartLevel;
            while (true)
            {
                int row = chain.Side * level;
                List<(int Left, int Right)> intervals = _rowIntervals.TryGetValue(row, out List<(int Left, int Right)>? existing) ? existing : [];
                bool free = intervals.All(interval =>
                    chain.SpanRight + IntervalMargin <= interval.Left || interval.Right + IntervalMargin <= chain.SpanLeft);
                if (free)
                {
                    intervals.Add((chain.SpanLeft, chain.SpanRight));
                    _rowIntervals[row] = intervals;
                    if (chain.EndId is not null && _elements[chain.EndId] is SumElement)
                    {
                        if (!_sumClaims.TryGetValue(chain.EndId, out HashSet<int>? claims))
                        {
                            claims = [];
                            _sumClaims[chain.EndId] = claims;
                        }

                        claims.Add(chain.Side);
                    }

                    PlaceMembers(chain, row);
                    return;
                }

                level++;
            }
        }

        // A loop with both ends on the main path needs the stretch between them to be as wide as its blocks and a gap on
        // each side; otherwise the element of the main path at its right end moves right by what is missing.
        private void NoteWidening(Chain chain)
        {
            if (chain.StartId is not { } startId || _placed[startId].Row != 0)
            {
                return;
            }

            int total = chain.Widths.Sum() + (Gap * (chain.Members.Count - 1));
            if (chain.EndId is not { } endId || _placed[endId].Row != 0)
            {
                // A branch forward that does not come back to the main path: the next element of the main path (towards
                // the output) stands beyond its end, so the output stays the rightmost element.
                int next = _mainOrder.IndexOf(startId) + 1;
                if (chain.Orientation == Orientation.Right && next > 0 && next < _mainOrder.Count)
                {
                    int lacking = checked(chain.Left + total + Gap - _placed[_mainOrder[next]].Left);
                    if (lacking > 0)
                    {
                        Widenings[_mainOrder[next]] = Math.Max(Widenings.GetValueOrDefault(_mainOrder[next]), lacking);
                    }
                }

                return;
            }

            if (startId == endId || chain.StartX is not int startX || chain.EndX is not int endX)
            {
                return;
            }

            int missing = checked(total + (2 * Gap) - Math.Abs(endX - startX));
            if (missing > 0)
            {
                string right = startX > endX ? startId : endId;
                Widenings[right] = Math.Max(Widenings.GetValueOrDefault(right), missing);
            }
        }

        // The nearest row on either side (its own side first) where the chain fits and no vertical wire passes through a
        // block: neither the wires of this chain through the rows between it and the main path, nor earlier wires through it.
        private bool TryPlaceClear(Chain chain)
        {
            int[] anchors = [.. new[] { chain.StartX, chain.EndX }.OfType<int>()];
            bool fromMain = chain.StartLevel == 1;
            for (int level = chain.StartLevel; level < chain.StartLevel + 4; level++)
            {
                int first = chain.Members.Select(id => preferredSides is not null && preferredSides.TryGetValue(id, out int was) ? was : 0).FirstOrDefault(was => was != 0, chain.Side);
                foreach (int side in fromMain ? new[] { first, -first } : [chain.Side])
                {
                    if (side != first && (chain.EndId is not null && _sumClaims.TryGetValue(chain.EndId, out HashSet<int>? claims) && claims.Contains(side)))
                    {
                        continue;
                    }

                    int row = side * level;
                    List<(int Left, int Right)> intervals = _rowIntervals.TryGetValue(row, out List<(int Left, int Right)>? existing) ? existing : [];
                    bool free = intervals.All(interval => chain.SpanRight + IntervalMargin <= interval.Left || interval.Right + IntervalMargin <= chain.SpanLeft);
                    if (!free || !fromMain || !VerticalsClear(chain, anchors, side, level))
                    {
                        continue;
                    }

                    intervals.Add((chain.SpanLeft, chain.SpanRight));
                    _rowIntervals[row] = intervals;
                    if (chain.EndId is not null && _elements[chain.EndId] is SumElement)
                    {
                        if (!_sumClaims.TryGetValue(chain.EndId, out HashSet<int>? sides))
                        {
                            sides = [];
                            _sumClaims[chain.EndId] = sides;
                        }

                        sides.Add(side);
                    }

                    foreach (int x in anchors)
                    {
                        _verticals.Add((x, side, level));
                    }

                    PlaceMembers(chain, row);
                    return true;
                }
            }

            return false;
        }

        private bool VerticalsClear(Chain chain, int[] anchors, int side, int level)
        {
            // This chain's wires down to its row pass the rows between.
            foreach (Placement placed in _placed.Values.Where(p => p.Row != 0 && Math.Sign(p.Row) == side && Math.Abs(p.Row) < level))
            {
                if (anchors.Any(x => x >= placed.Left - 1 && x <= placed.Left + placed.Width + 1))
                {
                    return false;
                }
            }

            // Wires of chains further out pass this row: no block of this chain may stand on them.
            int cursor = chain.Left;
            foreach (int width in chain.Widths)
            {
                int left = cursor;
                if (_verticals.Any(v => v.Side == side && v.Depth > level && v.X >= left - 1 && v.X <= left + width + 1))
                {
                    return false;
                }

                cursor = checked(cursor + width + Gap);
            }

            return true;
        }

        private void PlaceMembers(Chain chain, int row)
        {
            // Signal flows left to right in a forward chain and right to left in a feedback chain.
            int cursor = chain.Left;
            IEnumerable<int> order = chain.Orientation == Orientation.Left
                ? Enumerable.Range(0, chain.Members.Count).Reverse()
                : Enumerable.Range(0, chain.Members.Count);
            foreach (int index in order)
            {
                string id = chain.Members[index];
                _placed[id] = new Placement(cursor, row, chain.Orientation, chain.Widths[index]);
                cursor = checked(cursor + chain.Widths[index] + Gap);
            }
        }

        private ImmutableArray<SumInput> ArrangeInputs(SumElement sum, Placement placement)
        {
            Side forwardSide = placement.Orientation == Orientation.Left ? Side.Right : Side.Left;
            Side outputSide = placement.Orientation == Orientation.Left ? Side.Left : Side.Right;
            Side?[] wanted = new Side?[sum.Inputs.Length];
            foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
            {
                Placement source = _placed[wire.From.ElementId];
                bool inFlow = placement.Orientation == Orientation.Left ? source.CenterX > placement.CenterX : source.CenterX < placement.CenterX;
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
            HashSet<Side> used = [];
            SumInput[] inputs = [.. sum.Inputs];
            List<int> leftover = [];
            foreach (int index in indices)
            {
                Side side = wanted[index] ?? sum.Inputs[index].Side;
                if (used.Contains(side) || side == outputSide)
                {
                    leftover.Add(index);
                    continue;
                }

                used.Add(side);
                inputs[index] = sum.Inputs[index] with { Side = side };
            }

            // An input whose side is taken moves to a free side; when none is left (a sum with more than three inputs)
            // it shares the side of its geometry, and the router brings its wire to the shared port along the edge.
            foreach (int index in leftover)
            {
                Side side = wanted[index] ?? sum.Inputs[index].Side;
                Side[] options = [side, Side.Bottom, Side.Top, forwardSide];
                Side? free = options.Cast<Side?>().FirstOrDefault(option => option != outputSide && !used.Contains(option!.Value));
                if (free is { } chosen)
                {
                    side = chosen;
                }
                else if (side == outputSide)
                {
                    side = options.First(option => option != outputSide);
                }

                used.Add(side);
                inputs[index] = sum.Inputs[index] with { Side = side };
            }

            return [.. inputs];
        }

        private int InputPriority(SumElement sum, int index, Placement placement)
        {
            Wire? wire = diagram.Wires.FirstOrDefault(wire => wire.To.ElementId == sum.Id && wire.To.Index == index);
            if (wire is null)
            {
                return 3;
            }

            return _mainWires.Contains(wire.Id) ? 0 : _placed[wire.From.ElementId].Row != placement.Row ? 1 : 2;
        }

        private static (int Width, int Height) SizeOf(Element element, Orientation orientation)
        {
            Element oriented = element switch
            {
                BlockElement block => block with { Orientation = orientation },
                SumElement sum => sum with { Orientation = orientation },
                _ => element,
            };
            GridRectangle bounds = new ElementGeometry(oriented).Bounds;
            return (bounds.Width, bounds.Height);
        }
    }

    private sealed record Route(int Kept, int Anchored, int Length, string Key, List<Wire> Path);

    private sealed record Placement(int Left, int Row, Orientation Orientation, int Width)
    {
        public int CenterX => Left + (Width / 2);
    }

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
        public int Span => SpanRight - SpanLeft;

        public string? StartId { get; init; }

        public int? StartX { get; init; }

        public int? EndX { get; init; }
    }
}
