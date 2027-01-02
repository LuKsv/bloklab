// Biblioteki: kolekcje niezmienne, algebra, wzory i model układu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Mechanical;

// Przestrzeń nazw rysunku układów mechanicznych.
namespace BlokLab.Editing.Mechanics;

/// <summary>
/// The drawing of a mechanical system (MEC-010): the points in a row from the left (the point of a motion input first), a mass as a
/// rectangle and a point without a mass as a thin plate, springs and dampers horizontal between the points (parallel ones one above
/// the other, a part over a point on a higher lane), the wall on the right of the last point and on the left of the first, the
/// floor under a point in the middle, arrows of the displacements and of the input force. No part lies on another one.
/// </summary>
// Rysunek układu mechanicznego.
public sealed class MechanicalLayout
{
    /// <summary>The distance of the columns of the points.</summary>
    // Odstęp kolumn punktów.
    public const int Gap = 170;

    /// <summary>The height of one lane of parts.</summary>
    // Wysokość pasa elementów.
    public const int LaneHeight = 56;

    /// <summary>The width of a mass.</summary>
    // Szerokość masy.
    public const int MassWidth = 64;

    /// <summary>The width of a plate (a point without a mass).</summary>
    // Szerokość płytki.
    public const int PlateWidth = 10;

    /// <summary>The margin of the drawing.</summary>
    // Margines.
    public const int Margin = 30;

    /// <summary>The length of a part to the floor.</summary>
    // Długość elementu do podłoża.
    public const int FloorLength = 90;

    /// <summary>The distance of parts to the floor standing side by side.</summary>
    // Odstęp elementów do podłoża obok siebie.
    public const int FloorSpacing = 24;

    // Konstruktor prywatny.
    private MechanicalLayout(ImmutableArray<MechanicalLink> links, ImmutableArray<MechanicalBox> boxes, ImmutableArray<MechanicalWall> walls, ImmutableArray<MechanicalArrow> arrows, int width, int height)
    {
        // Elementy.
        Links = links;
        // Punkty.
        Boxes = boxes;
        // Ściany.
        Walls = walls;
        // Strzałki.
        Arrows = arrows;
        // Szerokość.
        Width = width;
        // Wysokość.
        Height = height;
    }

    /// <summary>The springs and dampers.</summary>
    // Sprężyny i tłumiki.
    public ImmutableArray<MechanicalLink> Links { get; }

    /// <summary>The points: masses and plates.</summary>
    // Masy i płytki.
    public ImmutableArray<MechanicalBox> Boxes { get; }

    /// <summary>The walls and the floor.</summary>
    // Ściany i podłoże.
    public ImmutableArray<MechanicalWall> Walls { get; }

    /// <summary>The arrows of the displacements and of the input.</summary>
    // Strzałki.
    public ImmutableArray<MechanicalArrow> Arrows { get; }

    /// <summary>The width of the drawing.</summary>
    // Szerokość rysunku.
    public int Width { get; }

    /// <summary>The height of the drawing.</summary>
    // Wysokość rysunku.
    public int Height { get; }

    /// <summary>Lays out the system.</summary>
    // Układa rysunek.
    public static MechanicalLayout Of(MechanicalSystem system)
    {
        // Układ musi być podany.
        ArgumentNullException.ThrowIfNull(system);
        // Kolumny punktów: punkt wejścia ruchowego pierwszy.
        string[] columns = [.. system.Points.OrderBy(point => system.Input is { SetsMotion: true } input && input.Point == point ? 0 : 1)];
        // Brak punktów.
        if (columns.Length == 0)
        {
            // Pusty rysunek.
            return new MechanicalLayout([], [], [], [], 2 * Margin, 2 * Margin);
        }

        // Numer kolumny punktu.
        Dictionary<string, int> column = columns.Select((point, index) => (point, index)).ToDictionary(pair => pair.point, pair => pair.index, StringComparer.Ordinal);
        // Elementy dwupunktowe.
        TwoPointPart[] parts = [.. system.Parts.OfType<TwoPointPart>().Where(part => part.Left != part.Right)];
        // Rozpiętości elementów poziomych (kolumna −1 to lewa ściana, n prawa) i elementy do podłoża.
        List<(TwoPointPart Part, int From, int To)> spans = [];
        // Elementy do podłoża w punktach.
        List<(TwoPointPart Part, string Point)> floors = [];
        // Każdy element.
        foreach (TwoPointPart part in parts)
        {
            // Element między punktami.
            if (part.Left != MechanicalSystem.Wall && part.Right != MechanicalSystem.Wall)
            {
                // Kolumny końców.
                (int a, int b) = (column[part.Left], column[part.Right]);
                // Rozpiętość od lewej.
                spans.Add((part, Math.Min(a, b), Math.Max(a, b)));
                // Następny.
                continue;
            }

            // Punkt przy ścianie.
            string point = part.Left == MechanicalSystem.Wall ? part.Right : part.Left;
            // Kolumna punktu.
            int at = column[point];
            // Ostatni punkt: prawa ściana.
            if (at == columns.Length - 1)
            {
                // Do prawej ściany.
                spans.Add((part, at, columns.Length));
            }
            // Pierwszy punkt: lewa ściana.
            else if (at == 0)
            {
                // Do lewej ściany.
                spans.Add((part, -1, at));
            }
            // Punkt w środku: podłoże.
            else
            {
                // Do podłoża.
                floors.Add((part, point));
            }
        }

        // Pasy elementów (0 to poziom środka punktów, wyżej kolejne).
        Dictionary<TwoPointPart, int> lanes = Lanes(spans);
        // Najwyższy pas.
        int top = lanes.Values.DefaultIfEmpty(0).Max();
        // Poziom środka punktów.
        int baseY = Margin + 70 + (top * LaneHeight) + 30;
        // Położenie kolumny.
        int X(int index) => Margin + 40 + ((index + 1) * Gap);
        // Punkty na rysunku.
        List<MechanicalBox> boxes = [];
        // Każdy punkt.
        foreach (string point in columns)
        {
            // Masa w punkcie.
            MassPart? mass = system.MassAt(point);
            // Szerokość.
            int width = mass is null ? PlateWidth : MassWidth;
            // Najwyższy pas elementów przy punkcie.
            int own = spans.Where(span => span.From == column[point] || span.To == column[point]).Select(span => lanes[span.Part]).DefaultIfEmpty(0).Max();
            // Górna krawędź.
            int boxTop = baseY - 30 - (own * LaneHeight);
            // Prostokąt.
            boxes.Add(new MechanicalBox(point, mass?.Name, mass is null ? string.Empty : Caption(mass.Value), new LayoutPoint(X(column[point]) - (width / 2), boxTop), width, baseY + 30 - boxTop));
        }

        // Prostokąt punktu.
        MechanicalBox BoxOf(string point) => boxes[column[point]];
        // Elementy na rysunku.
        List<MechanicalLink> links = [];
        // Ściany.
        List<MechanicalWall> walls = [];
        // Lewa i prawa krawędź ściany.
        int leftWall = X(-1) + 40;
        // Prawa ściana.
        int rightWall = X(columns.Length) - 40;
        // Każdy element poziomy.
        foreach ((TwoPointPart part, int from, int to) in spans)
        {
            // Poziom pasa.
            int y = baseY - (lanes[part] * LaneHeight);
            // Początek: prawa krawędź lewego punktu albo lewa ściana.
            int start = from < 0 ? leftWall : boxes[from].Right;
            // Koniec: lewa krawędź prawego punktu albo prawa ściana.
            int end = to >= columns.Length ? rightWall : boxes[to].TopLeft.X;
            // Element.
            links.Add(new MechanicalLink(part.Name, part.Order == 1, Caption(part.Value), new LayoutPoint(start, y), new LayoutPoint(end, y)));
        }

        // Ściany boczne z pasami ich elementów.
        foreach ((int wallX, int side, bool used) in new[] { (leftWall, -1, spans.Any(span => span.From < 0)), (rightWall, 1, spans.Any(span => span.To >= columns.Length)) })
        {
            // Pomijamy nieużytą ścianę.
            if (!used)
            {
                // Następna.
                continue;
            }

            // Pasy przy ścianie.
            int[] wallLanes = [.. spans.Where(span => side < 0 ? span.From < 0 : span.To >= columns.Length).Select(span => lanes[span.Part])];
            // Ściana od najwyższego pasa do dołu punktów.
            walls.Add(new MechanicalWall(new LayoutPoint(wallX, baseY - (wallLanes.Max() * LaneHeight) - 30), new LayoutPoint(wallX, baseY + 30), side, 0));
        }

        // Podłoże: elementy pionowe pod punktami.
        foreach (IGrouping<string, (TwoPointPart Part, string Point)> group in floors.GroupBy(floor => floor.Point, StringComparer.Ordinal))
        {
            // Prostokąt punktu.
            MechanicalBox box = BoxOf(group.Key);
            // Środek punktu.
            int center = X(column[group.Key]);
            // Elementy obok siebie.
            (TwoPointPart Part, string Point)[] items = [.. group];
            // Każdy element.
            for (int index = 0; index < items.Length; index++)
            {
                // Położenie poziome.
                int x = center + (int)Math.Round((index - ((items.Length - 1) / 2.0)) * FloorSpacing);
                // Element pionowy.
                links.Add(new MechanicalLink(items[index].Part.Name, items[index].Part.Order == 1, Caption(items[index].Part.Value), new LayoutPoint(x, box.Bottom), new LayoutPoint(x, box.Bottom + FloorLength)));
            }

            // Podłoże pod punktem.
            walls.Add(new MechanicalWall(new LayoutPoint(center - 40, box.Bottom + FloorLength), new LayoutPoint(center + 40, box.Bottom + FloorLength), 0, 1));
        }

        // Strzałki.
        List<MechanicalArrow> arrows = [];
        // Każdy punkt: przemieszczenie nad prostokątem.
        foreach (MechanicalBox box in boxes)
        {
            // Środek.
            int center = box.TopLeft.X + (box.Width / 2);
            // Strzałka w prawo.
            arrows.Add(new MechanicalArrow(new LayoutPoint(center, box.TopLeft.Y - 16), new LayoutPoint(center + 34, box.TopLeft.Y - 16), UnicodeFormatter.Format(LabelOf(box.Point)), IsInput: system.Input is { SetsMotion: true } input && input.Point == box.Point));
        }

        // Siła wejścia nad strzałką przemieszczenia.
        if (system.Input is { Kind: MechanicalInputKind.Force } force && column.ContainsKey(force.Point))
        {
            // Prostokąt punktu siły.
            MechanicalBox box = BoxOf(force.Point);
            // Środek.
            int center = box.TopLeft.X + (box.Width / 2);
            // Strzałka siły.
            arrows.Add(new MechanicalArrow(new LayoutPoint(center, box.TopLeft.Y - 40), new LayoutPoint(center + 44, box.TopLeft.Y - 40), force.Name + "(t)", IsInput: true));
        }

        // Dolna krawędź rysunku.
        int bottom = walls.Select(wall => wall.End.Y).Concat(boxes.Select(box => box.Bottom)).Max() + Margin + 14;
        // Rysunek.
        return new MechanicalLayout([.. links], [.. boxes], [.. walls], [.. arrows], X(columns.Length) + Margin, bottom);
    }

    /// <summary>The name of the part under the point of the drawing (a spring, a damper or a mass), or null.</summary>
    // Element pod punktem rysunku albo null.
    public string? PartAt(LayoutPoint point)
    {
        // Najbliższy element dwupunktowy w promieniu 14.
        MechanicalLink? link = Links.Where(item => Distance(item, point) <= 14).OrderBy(item => Distance(item, point)).FirstOrDefault();
        // Element albo masa pod punktem.
        return link?.Name ?? Boxes.FirstOrDefault(box => box.IsMass && box.Contains(point))?.Mass;
    }

    // Odległość punktu od odcinka elementu (największa z różnic współrzędnych).
    private static long Distance(MechanicalLink link, LayoutPoint point)
    {
        // Odcinek poziomy albo pionowy: rzut na odcinek.
        int x = Math.Clamp(point.X, Math.Min(link.Start.X, link.End.X), Math.Max(link.Start.X, link.End.X));
        // Rzut w pionie.
        int y = Math.Clamp(point.Y, Math.Min(link.Start.Y, link.End.Y), Math.Max(link.Start.Y, link.End.Y));
        // Odległość (wystarczy maksimum współrzędnych).
        return Math.Max(Math.Abs(point.X - x), Math.Abs(point.Y - y));
    }

    // Pasy elementów: krótsze najpierw, najniższy wolny pas; element nad punktem wyżej niż elementy tego punktu.
    private static Dictionary<TwoPointPart, int> Lanes(List<(TwoPointPart Part, int From, int To)> spans)
    {
        // Przydział.
        Dictionary<TwoPointPart, int> lanes = [];
        // Zajęte odcinki pasów.
        List<(int Lane, int From, int To)> taken = [];
        // Od najkrótszych, w kolejności zapisu.
        foreach ((TwoPointPart part, int from, int to) in spans.Select((span, index) => (span, index)).OrderBy(pair => pair.span.To - pair.span.From).ThenBy(pair => pair.index).Select(pair => pair.span))
        {
            // Najniższy dozwolony pas: nad elementami punktów w środku.
            int lane = taken.Where(item => (item.From > from && item.From < to) || (item.To > from && item.To < to)).Select(item => item.Lane + 1).DefaultIfEmpty(0).Max();
            // Wolny pas bez nakładania.
            while (taken.Any(item => item.Lane == lane && item.From < to && from < item.To))
            {
                // Wyżej.
                lane++;
            }

            // Zapamiętujemy.
            lanes[part] = lane;
            // Zajęty odcinek.
            taken.Add((lane, from, to));
        }

        // Pasy.
        return lanes;
    }

    // Podpis wartości.
    private static string Caption(RationalFunction value) => UnicodeFormatter.Format(CircuitTransfer.Display(value));

    // Podpis punktu: h2 → h₂.
    private static MathNode LabelOf(string point) => Symbol.TryCreate(point, out Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(point);
}
