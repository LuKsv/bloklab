// Biblioteki: kolekcje niezmienne, algebra, wzory i dział elektryczny.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;

// Przestrzeń nazw rysunku obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>
/// The drawing of a circuit as on the sheet of the classes (ELE-010), without Windows Forms: the nodes other than the ground
/// on the top rail from the left (the input source first), the ground rail at the bottom, a part to the ground drawn
/// vertically under its node, a part between neighbouring nodes horizontally on the rail, any other part on a lane above
/// (the longer its span, the higher). Wires are horizontal or vertical segments; <see cref="Problems"/> lists wires lying on
/// wires or running through parts (D20).
/// </summary>
// Rysunek obwodu: położenia elementów, przewody, węzły i strzałka wyjścia.
public sealed class CircuitLayout
{
    /// <summary>The length of a symbol along its wire.</summary>
    // Długość symbolu.
    public const int PartLength = 60;

    /// <summary>The thickness of a symbol.</summary>
    // Grubość symbolu.
    public const int PartThickness = 24;

    /// <summary>The distance between two vertical parts of one node.</summary>
    // Odstęp miejsc w węźle.
    public const int Slot = 140;

    /// <summary>The gap between two nodes for a horizontal part.</summary>
    // Odstęp węzłów z elementem poziomym.
    public const int Gap = 160;

    /// <summary>The gap between two nodes without a part between them.</summary>
    // Odstęp węzłów bez elementu.
    public const int SmallGap = 60;

    /// <summary>The distance between two lanes above the rail.</summary>
    // Odstęp torów nad szyną.
    public const int LaneHeight = 70;

    /// <summary>The distance between the top rail and the ground rail.</summary>
    // Wysokość części pionowych.
    public const int Height = 180;

    /// <summary>The margin around the drawing.</summary>
    // Margines.
    public const int Margin = 40;

    // Konstruktor prywatny: rysunek powstaje w Of.
    private CircuitLayout(ImmutableArray<PlacedPart> parts, ImmutableArray<CircuitWire> wires, ImmutableArray<LayoutPoint> junctions, LayoutPoint? ground, OutputMarker? output, int width, int height)
    {
        // Elementy.
        Parts = parts;
        // Przewody.
        Wires = wires;
        // Kropki węzłów.
        Junctions = junctions;
        // Symbol masy.
        GroundAt = ground;
        // Wszystkie masy (z automatu jedna).
        Grounds = ground is { } point ? [point] : [];
        // Strzałka wyjścia.
        Output = output;
        // Szerokość.
        Width = width;
        // Wysokość.
        DrawingHeight = height;
    }

    /// <summary>The placed parts, in the order of the circuit.</summary>
    // Elementy na rysunku.
    public ImmutableArray<PlacedPart> Parts { get; }

    /// <summary>The wires.</summary>
    // Przewody.
    public ImmutableArray<CircuitWire> Wires { get; }

    /// <summary>The points where three or more wires meet (drawn as dots).</summary>
    // Kropki węzłów.
    public ImmutableArray<LayoutPoint> Junctions { get; }

    /// <summary>The point of the ground symbol on the ground rail, or null without a ground rail.</summary>
    // Miejsce symbolu masy.
    public LayoutPoint? GroundAt { get; }

    /// <summary>All ground symbols (the automatic drawing has one; a sketch may have more).</summary>
    // Wszystkie symbole masy.
    public ImmutableArray<LayoutPoint> Grounds { get; private init; }

    /// <summary>The arrow of the output, or null when the circuit has no output.</summary>
    // Strzałka wyjścia.
    public OutputMarker? Output { get; }

    /// <summary>The width of the drawing.</summary>
    // Szerokość rysunku.
    public int Width { get; }

    /// <summary>The height of the drawing.</summary>
    // Wysokość rysunku.
    public int DrawingHeight { get; }

    /// <summary>
    /// The drawing of a sketch (ELE-017): the parts where the student put them, the wires as drawn, dots where three wire ends
    /// meet or a wire ends on another one, every ground and the output arrow.
    /// </summary>
    // Rysunek szkicu narysowanego przez studenta.
    public static CircuitLayout Of(CircuitSketch sketch)
    {
        // Szkic musi być podany.
        ArgumentNullException.ThrowIfNull(sketch);
        // Obwód szkicu (do numerów węzłów i wyjścia).
        Circuit circuit = sketch.ToCircuit();
        // Elementy jak na szkicu.
        ImmutableArray<PlacedPart> parts = [.. sketch.Parts.Select(part => Place(circuit.Find(part.Name) ?? part.Part, part.Center, part.IsHorizontal ? PartOrientation.Horizontal : PartOrientation.Vertical, part.Rotation is 0 or 1))];
        // Przewody z numerami węzłów.
        ImmutableArray<CircuitWire> wires = [.. sketch.Wires.Select(wire => new CircuitWire(wire.From, wire.To, sketch.NodeAt(wire.From) ?? -1))];
        // Końce przewodów i końcówki elementów.
        LayoutPoint[] ends = [.. wires.SelectMany(wire => wire.Ends).Concat(parts.SelectMany(part => new[] { part.First, part.Second }))];
        // Kropki: trzy końce w punkcie albo koniec w środku innego przewodu.
        LayoutPoint[] junctions = [.. ends.Distinct().Where(point => ends.Count(end => end == point) >= 3 || sketch.Wires.Any(wire => wire.Contains(point) && wire.From != point && wire.To != point)).OrderBy(point => point.X).ThenBy(point => point.Y)];
        // Masy.
        ImmutableArray<LayoutPoint> grounds = [.. sketch.Elements.OfType<SketchGround>().Select(ground => ground.Center)];
        // Wszystkie punkty rysunku (do rozmiaru).
        LayoutPoint[] points = [.. ends, .. grounds.Select(ground => new LayoutPoint(ground.X, ground.Y + SketchGround.Size + 10)), .. parts.Select(part => part.Center)];
        // Górna krawędź (do strzałki wyjścia między węzłami).
        int top = points.Select(point => point.Y).DefaultIfEmpty(Margin + 40).Min();
        // Rysunek.
        return new CircuitLayout(parts, wires, [.. junctions], grounds.IsEmpty ? null : grounds[0], Marker(circuit, parts, top), points.Select(point => point.X).DefaultIfEmpty(0).Max() + Margin + 100, points.Select(point => point.Y).DefaultIfEmpty(0).Max() + Margin + 40)
        {
            // Wszystkie masy.
            Grounds = grounds,
        };
    }

    /// <summary>
    /// The drawing of a circuit, plain or in the operator form (ELE-018): there the parts are captioned with their impedances
    /// (R, Ls, 1/(Cs)), the sources with their transforms (E(s), J(s)) and the output with its transform (U_C(s)).
    /// </summary>
    // Rysunek obwodu zwykły albo operatorowy.
    public static CircuitLayout Of(Circuit circuit, bool operatorForm)
    {
        // Rysunek zwykły.
        CircuitLayout plain = Of(circuit);
        // Zwykły zostaje.
        if (!operatorForm)
        {
            // Bez zmian.
            return plain;
        }

        // Podpisy operatorowe elementów.
        ImmutableArray<PlacedPart> parts = [.. plain.Parts.Select(part => part with { Label = OperatorCaption(part.Part) })];
        // Podpis operatorowy wyjścia: wielka litera i (s).
        OutputMarker? output = plain.Output is { } marker ? marker with { Label = char.ToUpperInvariant(marker.Label[0]) + marker.Label[1..].Replace("(t)", "(s)", StringComparison.Ordinal) } : null;
        // Ten sam rysunek z nowymi podpisami.
        return new CircuitLayout(parts, plain.Wires, plain.Junctions, plain.GroundAt, output, plain.Width, plain.DrawingHeight) { Grounds = plain.Grounds };
    }

    /// <summary>The caption of a part in the operator circuit: its impedance at zero conditions, or the transform of a source.</summary>
    // Podpis elementu w obwodzie operatorowym.
    public static string OperatorCaption(CircuitPart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Impedancja albo transformata.
        return part switch
        {
            // Element bierny: impedancja.
            PassivePart passive => UnicodeFormatter.Format(CircuitTransfer.Display(passive.Impedance)),
            // Źródło: wielka litera i (s).
            _ => char.ToUpperInvariant(part.Name[0]) + part.Name[1..] + "(s)",
        };
    }

    /// <summary>The drawing of a circuit (the circuit may be incomplete; parts with both ends in one node are left out).</summary>
    // Rysunek obwodu.
    public static CircuitLayout Of(Circuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Elementy z dwoma różnymi węzłami.
        CircuitPart[] parts = [.. circuit.Parts.Where(part => part.ConnectsTwoNodes)];
        // Kolejność węzłów na szynie.
        List<int> order = NodeOrder(circuit, parts);
        // Indeks węzła.
        int Index(int node) => order.IndexOf(node);
        // Elementy do masy (pionowe) dla każdego węzła.
        Dictionary<int, List<CircuitPart>> vertical = order.ToDictionary(node => node, _ => new List<CircuitPart>());
        // Elementy na szynie między sąsiadami.
        Dictionary<(int, int), CircuitPart> rail = [];
        // Elementy na torach: element, lewy węzeł, prawy węzeł, tor.
        List<(CircuitPart Part, int Left, int Right, int Lane)> lanes = [];
        // Elementy poziome poza szyną (do przydziału torów).
        List<(CircuitPart Part, int Left, int Right)> above = [];
        // Podział elementów.
        foreach (CircuitPart part in parts)
        {
            // Element do masy.
            if (part.Touches(Circuit.Ground))
            {
                // Pod węzłem.
                vertical[part.Plus == Circuit.Ground ? part.Minus : part.Plus].Add(part);
                // Dalej.
                continue;
            }

            // Lewy i prawy węzeł.
            (int left, int right) = Index(part.Plus) < Index(part.Minus) ? (part.Plus, part.Minus) : (part.Minus, part.Plus);
            // Sąsiedzi bez elementu na szynie: na szynę.
            if (Index(right) == Index(left) + 1 && !rail.ContainsKey((left, right)))
            {
                // Na szynę.
                rail[(left, right)] = part;
            }
            // Inaczej na tor.
            else
            {
                // Do przydziału.
                above.Add((part, left, right));
            }
        }

        // Tory: krótsze rozpiętości niżej, każdy tor bez nachodzenia przedziałów.
        foreach ((CircuitPart part, int left, int right) in above.OrderBy(item => Index(item.Right) - Index(item.Left)).ThenBy(item => Index(item.Left)))
        {
            // Najniższy wolny tor.
            int lane = 1;
            // Szukamy.
            while (lanes.Any(item => item.Lane == lane && Index(item.Left) < Index(right) && Index(left) < Index(item.Right)))
            {
                // Wyżej.
                lane++;
            }

            // Przydział.
            lanes.Add((part, left, right, lane));
        }

        // Liczba torów.
        int laneCount = lanes.Select(item => item.Lane).DefaultIfEmpty(0).Max();
        // Wysokość szyny górnej.
        int top = Margin + 40 + (laneCount * LaneHeight);
        // Szyna masy.
        int bottom = top + Height;
        // Miejsca przyłączeń w węzłach: rodzaj i element.
        Dictionary<int, List<(string Kind, CircuitPart? Part, int Lane)>> attachments = order.ToDictionary(node => node, _ => new List<(string, CircuitPart?, int)>());
        // Każdy węzeł.
        foreach (int node in order)
        {
            // Podnośniki torów, w których węzeł jest prawym końcem (niższe tory bliżej środka, czyli z lewej).
            attachments[node].AddRange(lanes.Where(item => item.Right == node).OrderBy(item => item.Lane).Select(item => ("right", (CircuitPart?)item.Part, item.Lane)));
            // Elementy pionowe w kolejności obwodu.
            attachments[node].AddRange(vertical[node].Select(part => ("vertical", (CircuitPart?)part, 0)));
            // Podnośniki torów, w których węzeł jest lewym końcem (wyższe tory dalej, czyli z lewej).
            attachments[node].AddRange(lanes.Where(item => item.Left == node).OrderByDescending(item => item.Lane).Select(item => ("left", (CircuitPart?)item.Part, item.Lane)));
            // Węzeł bez przyłączeń: sam punkt.
            if (attachments[node].Count == 0)
            {
                // Punkt.
                attachments[node].Add(("point", null, 0));
            }
        }

        // Położenia x przyłączeń.
        Dictionary<int, List<int>> xs = [];
        // Kursor.
        int cursor = Margin + 20;
        // Każdy węzeł po kolei.
        for (int i = 0; i < order.Count; i++)
        {
            // Węzeł.
            int node = order[i];
            // Odstęp od poprzedniego węzła.
            if (i > 0)
            {
                // Z elementem na szynie szeroko, bez niego wąsko.
                cursor += rail.ContainsKey((order[i - 1], node)) ? Gap : SmallGap;
            }

            // Położenia.
            List<int> positions = [];
            // Każde przyłączenie.
            for (int k = 0; k < attachments[node].Count; k++)
            {
                // Następne miejsce.
                if (k > 0)
                {
                    // Odstęp miejsca.
                    cursor += Slot;
                }

                // Zapisujemy.
                positions.Add(cursor);
            }

            // Węzeł.
            xs[node] = positions;
        }

        // Elementy na rysunku.
        Dictionary<string, PlacedPart> placed = new(StringComparer.Ordinal);
        // Przewody.
        List<CircuitWire> wires = [];
        // Szyna każdego węzła: odcinki między kolejnymi przyłączeniami.
        foreach (int node in order)
        {
            // Odcinki.
            for (int k = 1; k < xs[node].Count; k++)
            {
                // Przewód.
                wires.Add(new CircuitWire(new(xs[node][k - 1], top), new(xs[node][k], top), node));
            }
        }

        // Elementy pionowe i podnośniki.
        foreach (int node in order)
        {
            // Każde przyłączenie.
            for (int k = 0; k < attachments[node].Count; k++)
            {
                // Przyłączenie.
                (string kind, CircuitPart? part, int lane) = attachments[node][k];
                // Położenie.
                int x = xs[node][k];
                // Element pionowy.
                if (kind == "vertical")
                {
                    // Plus u góry, gdy plus jest w węźle.
                    PlacedPart item = Place(part!, new(x, (top + bottom) / 2), PartOrientation.Vertical, part!.Plus == node);
                    // Zapisujemy.
                    placed[part!.Name] = item;
                    // Przewód od szyny do elementu.
                    wires.Add(new CircuitWire(new(x, top), item.First, node));
                    // Przewód od elementu do masy.
                    wires.Add(new CircuitWire(item.Second, new(x, bottom), Circuit.Ground));
                }
                // Podnośnik do toru.
                else if (kind is "left" or "right")
                {
                    // Przewód pionowy.
                    wires.Add(new CircuitWire(new(x, top), new(x, top - (lane * LaneHeight)), node));
                }
            }
        }

        // Elementy na szynie.
        foreach (((int left, int right), CircuitPart part) in rail)
        {
            // Koniec szyny lewego węzła.
            int from = xs[left][^1];
            // Początek szyny prawego.
            int to = xs[right][0];
            // Element pośrodku.
            PlacedPart item = Place(part, new((from + to) / 2, top), PartOrientation.Horizontal, part.Plus == left);
            // Zapisujemy.
            placed[part.Name] = item;
            // Przewód z lewej.
            wires.Add(new CircuitWire(new(from, top), item.First, left));
            // Przewód z prawej.
            wires.Add(new CircuitWire(item.Second, new(to, top), right));
        }

        // Elementy na torach.
        foreach ((CircuitPart part, int left, int right, int lane) in lanes)
        {
            // Wysokość toru.
            int y = top - (lane * LaneHeight);
            // Podnośnik lewego węzła.
            int from = xs[left][attachments[left].FindIndex(item => item.Kind == "left" && item.Part == part)];
            // Podnośnik prawego.
            int to = xs[right][attachments[right].FindIndex(item => item.Kind == "right" && item.Part == part)];
            // Element pośrodku.
            PlacedPart item = Place(part, new((from + to) / 2, y), PartOrientation.Horizontal, part.Plus == left);
            // Zapisujemy.
            placed[part.Name] = item;
            // Przewód z lewej.
            wires.Add(new CircuitWire(new(from, y), item.First, left));
            // Przewód z prawej.
            wires.Add(new CircuitWire(item.Second, new(to, y), right));
        }

        // Szyna masy: od pierwszego do ostatniego elementu pionowego, odcinkami.
        int[] grounds = [.. order.SelectMany(node => attachments[node].Select((item, k) => (item, x: xs[node][k])).Where(pair => pair.item.Kind == "vertical").Select(pair => pair.x)).Order()];
        // Odcinki.
        for (int k = 1; k < grounds.Length; k++)
        {
            // Przewód masy.
            wires.Add(new CircuitWire(new(grounds[k - 1], bottom), new(grounds[k], bottom), Circuit.Ground));
        }

        // Kropki: punkty z co najmniej trzema końcami przewodów.
        LayoutPoint[] junctions = [.. wires.SelectMany(wire => wire.Ends).GroupBy(point => point).Where(group => group.Count() >= 3).Select(group => group.Key).OrderBy(point => point.X).ThenBy(point => point.Y)];
        // Masa pod pierwszym elementem pionowym.
        LayoutPoint? ground = grounds.Length > 0 ? new LayoutPoint(grounds[0], bottom) : null;
        // Elementy w kolejności obwodu.
        ImmutableArray<PlacedPart> ordered = [.. parts.Select(part => placed[part.Name])];
        // Szerokość rysunku.
        int width = Math.Max(cursor + Margin + 100, 200);
        // Wysokość.
        int height = (grounds.Length > 0 ? bottom + 40 : top + 60) + Margin;
        // Rysunek.
        return new CircuitLayout(ordered, [.. wires], [.. junctions], ground, Marker(circuit, ordered, top), width, height);
    }

    /// <summary>The problems of the drawing (D20): wires lying on other wires, wires running through parts, parts on parts; empty when the drawing is clean.</summary>
    // Problemy rysunku: przewód na przewodzie, przewód przez element, element na elemencie.
    public ImmutableArray<string> Problems()
    {
        // Lista.
        List<string> problems = [];
        // Pary przewodów.
        for (int i = 0; i < Wires.Length; i++)
        {
            // Druga.
            for (int j = i + 1; j < Wires.Length; j++)
            {
                // Odcinki współliniowe z częścią wspólną dłuższą niż punkt.
                if (Overlap(Wires[i], Wires[j]))
                {
                    // Opis.
                    problems.Add($"Przewody węzłów {Wires[i].Node} i {Wires[j].Node} leżą na sobie: {Wires[i].From}–{Wires[i].To} i {Wires[j].From}–{Wires[j].To}.");
                }
            }
        }

        // Przewody przez elementy.
        foreach (CircuitWire wire in Wires)
        {
            // Każdy element.
            foreach (PlacedPart part in Parts.Where(part => Crosses(wire, part)))
            {
                // Opis.
                problems.Add($"Przewód {wire.From}–{wire.To} biegnie przez element {part.Part.Name}.");
            }
        }

        // Elementy na elementach.
        for (int i = 0; i < Parts.Length; i++)
        {
            // Drugi.
            for (int j = i + 1; j < Parts.Length; j++)
            {
                // Prostokąty z marginesem.
                if (Touch(Parts[i].Body, Parts[j].Body))
                {
                    // Opis.
                    problems.Add($"Elementy {Parts[i].Part.Name} i {Parts[j].Part.Name} leżą na sobie.");
                }
            }
        }

        // Wynik.
        return [.. problems];
    }

    // Kolejność węzłów: od źródła wejściowego wszerz po elementach między węzłami (bez masy), potem reszta rosnąco.
    private static List<int> NodeOrder(Circuit circuit, CircuitPart[] parts)
    {
        // Źródło.
        CircuitPart? source = circuit.InputSource ?? circuit.Sources.FirstOrDefault();
        // Węzeł startowy: koniec źródła poza masą.
        int? start = source is null ? null : source.Plus != Circuit.Ground ? source.Plus : source.Minus;
        // Kolejność.
        List<int> order = [];
        // Węzły poza masą.
        int[] nodes = [.. parts.SelectMany(part => new[] { part.Plus, part.Minus }).Where(node => node != Circuit.Ground).Distinct().Order()];
        // Kolejka.
        Queue<int> queue = new();
        // Start.
        foreach (int first in (start is { } begin && nodes.Contains(begin) ? [begin] : Array.Empty<int>()).Concat(nodes))
        {
            // Już jest.
            if (order.Contains(first))
            {
                // Dalej.
                continue;
            }

            // Nowa składowa.
            order.Add(first);
            // Do kolejki.
            queue.Enqueue(first);
            // Wszerz.
            while (queue.Count > 0)
            {
                // Węzeł.
                int node = queue.Dequeue();
                // Sąsiedzi przez elementy bez masy.
                foreach (CircuitPart part in parts.Where(part => part.Touches(node) && !part.Touches(Circuit.Ground)))
                {
                    // Drugi koniec.
                    int other = part.Plus == node ? part.Minus : part.Plus;
                    // Nowy.
                    if (!order.Contains(other))
                    {
                        // Dopisujemy.
                        order.Add(other);
                        // Do kolejki.
                        queue.Enqueue(other);
                    }
                }
            }
        }

        // Kolejność.
        return order;
    }

    // Element z podpisem.
    private static PlacedPart Place(CircuitPart part, LayoutPoint center, PartOrientation orientation, bool plusFirst)
    {
        // Podpis.
        string label = Caption(part);
        // Miejsce podpisu: pionowy z prawej, poziomy nad.
        // Odstęp podpisu: źródła mają większe koło.
        int side = part is VoltageSourcePart or CurrentSourcePart ? 26 : 18;
        // Pionowy z prawej (za kołem źródła dalej), poziomy nad.
        LayoutPoint at = orientation == PartOrientation.Vertical ? new(center.X + side, center.Y - 10) : new(center.X - 20, center.Y - 36);
        // Element.
        return new PlacedPart(part, center, orientation, plusFirst, label, at);
    }

    /// <summary>The caption of a part: e(t) or j(t) for a source, the name or „name = value” for a passive part.</summary>
    // Podpis elementu.
    public static string Caption(CircuitPart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Według rodzaju.
        return part switch
        {
            // Bierny z wartością liczbową albo inną niż nazwa.
            PassivePart passive when !IsOwnSymbol(passive) => $"{part.Name} = {TextFormatter.Format(CircuitTransfer.Display(passive.Value))}",
            // Bierny z symbolem nazwy.
            PassivePart => part.Name,
            // Źródło.
            _ => part.Name + "(t)",
        };
    }

    // Czy wartość elementu to symbol jego nazwy.
    private static bool IsOwnSymbol(PassivePart part) => Symbol.TryCreate(part.Name, out Symbol? symbol, out _) && part.Value == RationalFunction.Of(symbol);

    // Strzałka wyjścia.
    private static OutputMarker? Marker(Circuit circuit, ImmutableArray<PlacedPart> parts, int top)
    {
        // Wyjście.
        if (circuit.Output is not { } output)
        {
            // Brak.
            return null;
        }

        // Napięcie między węzłami: tylko nazwa przy szynie.
        if (output.Kind == OutputKind.NodeVoltage || parts.FirstOrDefault(part => part.Part.Name == output.Part) is not { } part)
        {
            // Nazwa przy lewym marginesie nad szyną.
            return new OutputMarker(new(Margin, top - 30), new(Margin, top - 30), new(Margin, top - 50), $"u_{output.Plus}{output.Minus}(t)", Current: false);
        }

        // Nazwa wyjścia.
        string name = (output.Kind == OutputKind.PartCurrent ? "i_" : "u_") + part.Part.Name + "(t)";
        // Prąd: strzałka na przewodzie przed elementem, w kierunku od plusa do minusa.
        if (output.Kind == OutputKind.PartCurrent)
        {
            // Pionowy: nad elementem.
            if (part.Orientation == PartOrientation.Vertical)
            {
                // Grot w dół, gdy plus u góry.
                (int tail, int head) = part.PlusFirst ? (part.First.Y - 26, part.First.Y - 6) : (part.First.Y - 6, part.First.Y - 26);
                // Strzałka.
                return new OutputMarker(new(part.Center.X, tail), new(part.Center.X, head), new(part.Center.X - 52, part.First.Y - 30), name, Current: true);
            }

            // Poziomy: grot w prawo, gdy plus z lewej.
            (int from, int to) = part.PlusFirst ? (part.First.X - 30, part.First.X - 8) : (part.First.X - 8, part.First.X - 30);
            // Strzałka.
            return new OutputMarker(new(from, part.Center.Y), new(to, part.Center.Y), new(part.First.X - 40, part.Center.Y + 6), name, Current: true);
        }

        // Napięcie elementu pionowego: strzałka z prawej, za podpisem, grotem do plusa.
        if (part.Orientation == PartOrientation.Vertical)
        {
            // Położenie strzałki.
            int x = part.Center.X + 64;
            // Grot do plusa.
            (int tail, int head) = part.PlusFirst ? (part.Second.Y, part.First.Y) : (part.First.Y, part.Second.Y);
            // Strzałka.
            return new OutputMarker(new(x, tail), new(x, head), new(x + 6, part.Center.Y - 8), name, Current: false);
        }

        // Napięcie elementu poziomego: strzałka pod nim, grotem do plusa.
        int y = part.Center.Y + 24;
        // Kierunek.
        (int start, int end) = part.PlusFirst ? (part.Second.X, part.First.X) : (part.First.X, part.Second.X);
        // Strzałka.
        return new OutputMarker(new(start, y), new(end, y), new(part.Center.X - 24, y + 6), name, Current: false);
    }

    // Czy dwa odcinki leżą na sobie (współliniowe, wspólna część dłuższa niż punkt).
    private static bool Overlap(CircuitWire a, CircuitWire b)
    {
        // Oba poziome na tej samej wysokości.
        if (a.IsHorizontal && b.IsHorizontal && a.From.Y == b.From.Y)
        {
            // Przedziały x.
            return Shared(a.From.X, a.To.X, b.From.X, b.To.X);
        }

        // Oba pionowe na tym samym x.
        if (!a.IsHorizontal && !b.IsHorizontal && a.From.X == b.From.X)
        {
            // Przedziały y.
            return Shared(a.From.Y, a.To.Y, b.From.Y, b.To.Y);
        }

        // Inaczej najwyżej punkt wspólny.
        return false;
    }

    // Czy przedziały mają część wspólną dłuższą niż punkt.
    private static bool Shared(int a1, int a2, int b1, int b2) => Math.Min(Math.Max(a1, a2), Math.Max(b1, b2)) > Math.Max(Math.Min(a1, a2), Math.Min(b1, b2));

    // Czy przewód wchodzi do wnętrza symbolu (dotknięcie zacisku jest dozwolone).
    private static bool Crosses(CircuitWire wire, PlacedPart part)
    {
        // Prostokąt.
        (int left, int top, int width, int height) = part.Body;
        // Wnętrze bez brzegu.
        int right = left + width;
        // Dół.
        int bottom = top + height;
        // Poziomy przewód.
        if (wire.IsHorizontal)
        {
            // Wysokość wewnątrz i przedział x wchodzi do środka.
            return wire.From.Y > top && wire.From.Y < bottom && Shared(wire.From.X, wire.To.X, left, right);
        }

        // Pionowy: x wewnątrz i przedział y wchodzi do środka.
        return wire.From.X > left && wire.From.X < right && Shared(wire.From.Y, wire.To.Y, top, bottom);
    }

    // Czy prostokąty (z marginesem 4) na siebie zachodzą.
    private static bool Touch((int Left, int Top, int Width, int Height) a, (int Left, int Top, int Width, int Height) b) =>
        a.Left - 4 < b.Left + b.Width && b.Left - 4 < a.Left + a.Width && a.Top - 4 < b.Top + b.Height && b.Top - 4 < a.Top + a.Height;
}
