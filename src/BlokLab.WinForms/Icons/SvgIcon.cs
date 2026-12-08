using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Xml.Linq;

namespace BlokLab.WinForms.Icons;

/// <summary>
/// One of the website's icons (<c>src/BlokLab.Web/wwwroot/icons/*.svg</c>, linked into this assembly as resources, not
/// copied): simple strokes on a 24 × 24 grid, drawn in one colour like <c>currentColor</c> (docs/UX.md §9.2).
/// Understands what those files use: <c>rect</c>, <c>circle</c> (optionally filled) and <c>path</c> with M, L, H, V, Z.
/// </summary>
public sealed class SvgIcon
{
    /// <summary>The names of the icons, as the files are named.</summary>
    public static ImmutableArray<string> Names { get; } = ["block", "branch", "input", "output", "sum"];

    private const float ViewBox = 24F;

    private SvgIcon(string name, float strokeWidth, ImmutableArray<SvgShape> shapes)
    {
        Name = name;
        StrokeWidth = strokeWidth;
        Shapes = shapes;
    }

    /// <summary>The name of the icon file without the extension.</summary>
    public string Name { get; }

    /// <summary>The stroke width on the 24 × 24 grid.</summary>
    public float StrokeWidth { get; }

    /// <summary>What is drawn: strokes and filled shapes, in the order of the file.</summary>
    public ImmutableArray<SvgShape> Shapes { get; }

    /// <summary>The icon <paramref name="name"/> from the resources of this assembly.</summary>
    public static SvgIcon Load(string name)
    {
        using Stream stream = typeof(SvgIcon).Assembly.GetManifestResourceStream($"BlokLab.WinForms.icons.{name}.svg")
            ?? throw new ArgumentException($"There is no icon {name}.", nameof(name));
        return Parse(name, XDocument.Load(stream));
    }

    /// <summary>Reads an icon from its SVG document.</summary>
    public static SvgIcon Parse(string name, XDocument svg)
    {
        ArgumentNullException.ThrowIfNull(svg);
        XElement root = svg.Root ?? throw new ArgumentException("An empty SVG document.", nameof(svg));
        float strokeWidth = Number(root.Attribute("stroke-width")?.Value ?? "1");
        var shapes = ImmutableArray.CreateBuilder<SvgShape>();
        foreach (XElement e in root.Elements())
        {
            bool filled = e.Attribute("fill") is { Value: not "none" };
            switch (e.Name.LocalName)
            {
                case "rect":
                    shapes.Add(new SvgShape.Rectangle(
                        new RectangleF(Number(e, "x"), Number(e, "y"), Number(e, "width"), Number(e, "height")),
                        Number(e, "rx"),
                        filled));
                    break;
                case "circle":
                    shapes.Add(new SvgShape.Circle(new PointF(Number(e, "cx"), Number(e, "cy")), Number(e, "r"), filled));
                    break;
                case "path":
                    shapes.Add(new SvgShape.Lines(ParsePath(e.Attribute("d")?.Value ?? ""), filled));
                    break;
                default:
                    throw new NotSupportedException($"The icon {name} uses <{e.Name.LocalName}>, which is not supported.");
            }
        }

        return new SvgIcon(name, strokeWidth, shapes.ToImmutable());
    }

    /// <summary>Draws the icon into <paramref name="bounds"/> (kept square and centred) in <paramref name="color"/>.</summary>
    public void Draw(Graphics g, RectangleF bounds, Color color)
    {
        ArgumentNullException.ThrowIfNull(g);
        float size = Math.Min(bounds.Width, bounds.Height);
        float scale = size / ViewBox;
        float left = bounds.Left + ((bounds.Width - size) / 2);
        float top = bounds.Top + ((bounds.Height - size) / 2);
        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(left, top);
        g.ScaleTransform(scale, scale);
        using var pen = new Pen(color, StrokeWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(color);
        foreach (SvgShape shape in Shapes)
        {
            using GraphicsPath path = shape.ToPath();
            if (shape.Filled)
            {
                g.FillPath(brush, path);
            }

            g.DrawPath(pen, path);
        }

        g.Restore(state);
    }

    /// <summary>The polylines of a path: M/m starts a new one, L/l, H/h, V/v add points, Z/z closes it.</summary>
    internal static ImmutableArray<ImmutableArray<PointF>> ParsePath(string d)
    {
        var figures = ImmutableArray.CreateBuilder<ImmutableArray<PointF>>();
        List<PointF> current = [];
        PointF point = PointF.Empty;
        PointF start = PointF.Empty;
        char command = 'M';
        int i = 0;
        while (SkipSeparators(d, ref i))
        {
            if (char.IsLetter(d[i]))
            {
                command = d[i++];
                if (command is 'Z' or 'z')
                {
                    current.Add(start);
                    point = start;
                }

                continue;
            }

            bool relative = char.IsLower(command);
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    float mx = ReadNumber(d, ref i);
                    float my = ReadNumber(d, ref i);
                    point = relative ? new PointF(point.X + mx, point.Y + my) : new PointF(mx, my);
                    Flush();
                    current.Add(point);
                    start = point;
                    command = relative ? 'l' : 'L'; // pairs after a move are lines
                    break;
                case 'L':
                    float lx = ReadNumber(d, ref i);
                    float ly = ReadNumber(d, ref i);
                    point = relative ? new PointF(point.X + lx, point.Y + ly) : new PointF(lx, ly);
                    current.Add(point);
                    break;
                case 'H':
                    float hx = ReadNumber(d, ref i);
                    point = new PointF(relative ? point.X + hx : hx, point.Y);
                    current.Add(point);
                    break;
                case 'V':
                    float vy = ReadNumber(d, ref i);
                    point = new PointF(point.X, relative ? point.Y + vy : vy);
                    current.Add(point);
                    break;
                default:
                    throw new NotSupportedException($"Path command {command} is not supported.");
            }
        }

        Flush();
        return figures.ToImmutable();

        void Flush()
        {
            if (current.Count > 1)
            {
                figures.Add([.. current]);
            }

            current.Clear();
        }
    }

    private static bool SkipSeparators(string d, ref int i)
    {
        while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ','))
        {
            i++;
        }

        return i < d.Length;
    }

    private static float ReadNumber(string d, ref int i)
    {
        SkipSeparators(d, ref i);
        int begin = i;
        if (i < d.Length && d[i] is '-' or '+')
        {
            i++;
        }

        bool dot = false;
        while (i < d.Length && (char.IsDigit(d[i]) || (d[i] == '.' && !dot)))
        {
            dot |= d[i] == '.';
            i++;
        }

        return Number(d[begin..i]);
    }

    private static float Number(XElement e, string attribute) => Number(e.Attribute(attribute)?.Value ?? "0");

    private static float Number(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
