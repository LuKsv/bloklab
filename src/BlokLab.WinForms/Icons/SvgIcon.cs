// Biblioteki: kolekcje niezmienne, grafika, kultura, XML.
using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Xml.Linq;

// Przestrzeń nazw ikon.
namespace BlokLab.WinForms.Icons;

/// <summary>
/// One of the website's icons (<c>src/BlokLab.Web/wwwroot/icons/*.svg</c>, linked into this assembly as resources, not
/// copied): simple strokes on a 24 × 24 grid, drawn in one colour like <c>currentColor</c> (docs/UX.md §9.2).
/// Understands what those files use: <c>rect</c>, <c>circle</c> (optionally filled) and <c>path</c> with M, L, H, V, Z.
/// </summary>
// Ikona z pliku SVG (proste kształty).
public sealed class SvgIcon
{
    /// <summary>The names of the icons, as the files are named.</summary>
    // Nazwy ikon.
    public static ImmutableArray<string> Names { get; } = ["block", "branch", "input", "output", "sum"];

    // Rozmiar siatki SVG.
    private const float ViewBox = 24F;

    // Konstruktor (tylko z Load/Parse).
    private SvgIcon(string name, float strokeWidth, ImmutableArray<SvgShape> shapes)
    {
        // Nazwa.
        Name = name;
        // Grubość linii.
        StrokeWidth = strokeWidth;
        // Kształty.
        Shapes = shapes;
    }

    /// <summary>The name of the icon file without the extension.</summary>
    // Nazwa.
    public string Name { get; }

    /// <summary>The stroke width on the 24 × 24 grid.</summary>
    // Grubość linii.
    public float StrokeWidth { get; }

    /// <summary>What is drawn: strokes and filled shapes, in the order of the file.</summary>
    // Kształty.
    public ImmutableArray<SvgShape> Shapes { get; }

    /// <summary>The icon <paramref name="name"/> from the resources of this assembly.</summary>
    // Wczytuje ikonę z zasobów.
    public static SvgIcon Load(string name)
    {
        // Strumień zasobu (albo błąd).
        using Stream stream = typeof(SvgIcon).Assembly.GetManifestResourceStream($"BlokLab.WinForms.icons.{name}.svg")
            ?? throw new ArgumentException($"There is no icon {name}.", nameof(name));
        // Parsujemy.
        return Parse(name, XDocument.Load(stream));
    }

    /// <summary>Reads an icon from its SVG document.</summary>
    // Parsuje dokument SVG.
    public static SvgIcon Parse(string name, XDocument svg)
    {
        // Dokument nie może być null.
        ArgumentNullException.ThrowIfNull(svg);
        // Korzeń.
        XElement root = svg.Root ?? throw new ArgumentException("An empty SVG document.", nameof(svg));
        // Grubość linii.
        float strokeWidth = Number(root.Attribute("stroke-width")?.Value ?? "1");
        // Kształty.
        var shapes = ImmutableArray.CreateBuilder<SvgShape>();
        // Dla każdego elementu…
        foreach (XElement e in root.Elements())
        {
            // …wypełniony…
            bool filled = e.Attribute("fill") is { Value: not "none" };
            // …według rodzaju…
            switch (e.Name.LocalName)
            {
                // …prostokąt…
                case "rect":
                    // …dodajemy…
                    shapes.Add(new SvgShape.Rectangle(
                        new RectangleF(Number(e, "x"), Number(e, "y"), Number(e, "width"), Number(e, "height")),
                        Number(e, "rx"),
                        filled));
                    // …koniec…
                    break;
                // …koło…
                case "circle":
                    // …dodajemy…
                    shapes.Add(new SvgShape.Circle(new PointF(Number(e, "cx"), Number(e, "cy")), Number(e, "r"), filled));
                    // …koniec…
                    break;
                // …ścieżka…
                case "path":
                    // …dodajemy…
                    shapes.Add(new SvgShape.Lines(ParsePath(e.Attribute("d")?.Value ?? ""), filled));
                    // …koniec…
                    break;
                // …inne…
                default:
                    // …błąd programu.
                    throw new NotSupportedException($"The icon {name} uses <{e.Name.LocalName}>, which is not supported.");
            }
        }

        // Ikona.
        return new SvgIcon(name, strokeWidth, shapes.ToImmutable());
    }

    /// <summary>Draws the icon into <paramref name="bounds"/> (kept square and centred) in <paramref name="color"/>.</summary>
    // Rysuje ikonę.
    public void Draw(Graphics g, RectangleF bounds, Color color)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Rozmiar.
        float size = Math.Min(bounds.Width, bounds.Height);
        // Skala.
        float scale = size / ViewBox;
        // Lewa.
        float left = bounds.Left + ((bounds.Width - size) / 2);
        // Góra.
        float top = bounds.Top + ((bounds.Height - size) / 2);
        // Stan grafiki.
        GraphicsState state = g.Save();
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Jakość pikseli.
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        // Przesunięcie.
        g.TranslateTransform(left, top);
        // Skala.
        g.ScaleTransform(scale, scale);
        // Pióro.
        using var pen = new Pen(color, StrokeWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        // Pędzel.
        using var brush = new SolidBrush(color);
        // Dla każdego kształtu…
        foreach (SvgShape shape in Shapes)
        {
            // …ścieżka…
            using GraphicsPath path = shape.ToPath();
            // …wypełniony…
            if (shape.Filled)
            {
                // …wypełniamy…
                g.FillPath(brush, path);
            }

            // …obrys.
            g.DrawPath(pen, path);
        }

        // Przywracamy.
        g.Restore(state);
    }

    /// <summary>The polylines of a path: M/m starts a new one, L/l, H/h, V/v add points, Z/z closes it.</summary>
    // Parsuje ścieżkę (M, L, H, V, Z).
    internal static ImmutableArray<ImmutableArray<PointF>> ParsePath(string d)
    {
        // Figury.
        var figures = ImmutableArray.CreateBuilder<ImmutableArray<PointF>>();
        // Bieżąca figura.
        List<PointF> current = [];
        // Punkt.
        PointF point = PointF.Empty;
        // Początek figury.
        PointF start = PointF.Empty;
        // Polecenie.
        char command = 'M';
        // Indeks.
        int i = 0;
        // Póki jest tekst…
        while (SkipSeparators(d, ref i))
        {
            // …litera…
            if (char.IsLetter(d[i]))
            {
                // …polecenie…
                command = d[i++];
                // …zamknięcie…
                if (command is 'Z' or 'z')
                {
                    // …do początku…
                    current.Add(start);
                    // …punkt…
                    point = start;
                }

                // …dalej.
                continue;
            }

            // Względne.
            bool relative = char.IsLower(command);
            // Według polecenia…
            switch (char.ToUpperInvariant(command))
            {
                // …przesunięcie…
                case 'M':
                    // …x…
                    float mx = ReadNumber(d, ref i);
                    // …y…
                    float my = ReadNumber(d, ref i);
                    // …punkt…
                    point = relative ? new PointF(point.X + mx, point.Y + my) : new PointF(mx, my);
                    // …kończymy figurę…
                    Flush();
                    // …nowa…
                    current.Add(point);
                    // …początek…
                    start = point;
                    command = relative ? 'l' : 'L'; // pairs after a move are lines
                    // …koniec…
                    break;
                // …linia…
                case 'L':
                    // …x…
                    float lx = ReadNumber(d, ref i);
                    // …y…
                    float ly = ReadNumber(d, ref i);
                    // …punkt…
                    point = relative ? new PointF(point.X + lx, point.Y + ly) : new PointF(lx, ly);
                    // …dodajemy…
                    current.Add(point);
                    // …koniec…
                    break;
                // …poziomo…
                case 'H':
                    // …x…
                    float hx = ReadNumber(d, ref i);
                    // …punkt…
                    point = new PointF(relative ? point.X + hx : hx, point.Y);
                    // …dodajemy…
                    current.Add(point);
                    // …koniec…
                    break;
                // …pionowo…
                case 'V':
                    // …y…
                    float vy = ReadNumber(d, ref i);
                    // …punkt…
                    point = new PointF(point.X, relative ? point.Y + vy : vy);
                    // …dodajemy…
                    current.Add(point);
                    // …koniec…
                    break;
                // …inne…
                default:
                    // …błąd programu.
                    throw new NotSupportedException($"Path command {command} is not supported.");
            }
        }

        // Kończymy figurę.
        Flush();
        // Figury.
        return figures.ToImmutable();

        // Kończy figurę.
        void Flush()
        {
            // Co najmniej dwa punkty…
            if (current.Count > 1)
            {
                // …dodajemy.
                figures.Add([.. current]);
            }

            // Czyścimy.
            current.Clear();
        }
    }

    // Pomija odstępy i przecinki; zwraca, czy jest tekst.
    private static bool SkipSeparators(string d, ref int i)
    {
        // Póki odstęp…
        while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ','))
        {
            // …dalej.
            i++;
        }

        // Czy jest tekst.
        return i < d.Length;
    }

    // Czyta liczbę.
    private static float ReadNumber(string d, ref int i)
    {
        // Odstępy.
        SkipSeparators(d, ref i);
        // Początek.
        int begin = i;
        // Znak…
        if (i < d.Length && d[i] is '-' or '+')
        {
            // …dalej.
            i++;
        }

        // Bez kropki.
        bool dot = false;
        // Cyfry i jedna kropka…
        while (i < d.Length && (char.IsDigit(d[i]) || (d[i] == '.' && !dot)))
        {
            // …kropka…
            dot |= d[i] == '.';
            // …dalej.
            i++;
        }

        // Liczba.
        return Number(d[begin..i]);
    }

    // Liczba z atrybutu.
    private static float Number(XElement e, string attribute) => Number(e.Attribute(attribute)?.Value ?? "0");

    // Liczba z tekstu.
    private static float Number(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
