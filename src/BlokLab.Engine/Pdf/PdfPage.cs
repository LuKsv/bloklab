using System.Globalization;
using System.Text;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// One page of a <see cref="PdfDocument"/> with drawing commands. The origin is the top-left corner and y grows downwards (like on a screen);
/// all sizes are in PDF points (1/72 inch).
/// </summary>
public sealed class PdfPage
{
    private readonly StringBuilder _content = new();
    private readonly HashSet<PdfFont> _fonts = [];

    internal PdfPage(double width, double height)
    {
        Width = width;
        Height = height;
        _content.Append("1 0 0 -1 0 ").Append(N(height)).Append(" cm\n");
    }

    /// <summary>The width of the page in points.</summary>
    public double Width { get; }

    /// <summary>The height of the page in points.</summary>
    public double Height { get; }

    internal IReadOnlyCollection<PdfFont> Fonts => _fonts;

    internal string Content => _content.ToString();

    /// <summary>Remembers the drawing state (colours, line width, clip) to bring it back with <see cref="Restore"/>.</summary>
    public PdfPage Save() => Op("q");

    /// <summary>Brings back the state remembered by <see cref="Save"/>.</summary>
    public PdfPage Restore() => Op("Q");

    /// <summary>The colour of fills and text.</summary>
    public PdfPage FillColor(PdfColor color) => Op($"{C(color.R)} {C(color.G)} {C(color.B)} rg");

    /// <summary>The colour of lines.</summary>
    public PdfPage StrokeColor(PdfColor color) => Op($"{C(color.R)} {C(color.G)} {C(color.B)} RG");

    /// <summary>The thickness of lines in points.</summary>
    public PdfPage LineWidth(double width) => Op($"{N(width)} w");

    /// <summary>Dashed lines: <paramref name="on"/> points drawn, <paramref name="off"/> points left out; (0, 0) means a solid line.</summary>
    public PdfPage Dash(double on, double off) => Op(on <= 0 ? "[] 0 d" : $"[{N(on)} {N(off)}] 0 d");

    /// <summary>Starts a new line at a point.</summary>
    public PdfPage MoveTo(double x, double y) => Op($"{N(x)} {N(y)} m");

    /// <summary>Continues the line to a point.</summary>
    public PdfPage LineTo(double x, double y) => Op($"{N(x)} {N(y)} l");

    /// <summary>Continues with a Bézier curve with two control points.</summary>
    public PdfPage CurveTo(double x1, double y1, double x2, double y2, double x3, double y3) => Op($"{N(x1)} {N(y1)} {N(x2)} {N(y2)} {N(x3)} {N(y3)} c");

    /// <summary>Adds a rectangle to the path.</summary>
    public PdfPage Rectangle(double x, double y, double width, double height) => Op($"{N(x)} {N(y)} {N(width)} {N(height)} re");

    /// <summary>Adds a circle (four curves) to the path.</summary>
    public PdfPage Circle(double centerX, double centerY, double radius)
    {
        const double Kappa = 0.5522847498;
        double c = radius * Kappa;
        MoveTo(centerX + radius, centerY);
        CurveTo(centerX + radius, centerY + c, centerX + c, centerY + radius, centerX, centerY + radius);
        CurveTo(centerX - c, centerY + radius, centerX - radius, centerY + c, centerX - radius, centerY);
        CurveTo(centerX - radius, centerY - c, centerX - c, centerY - radius, centerX, centerY - radius);
        CurveTo(centerX + c, centerY - radius, centerX + radius, centerY - c, centerX + radius, centerY);
        return Close();
    }

    /// <summary>Closes the current line back to its start.</summary>
    public PdfPage Close() => Op("h");

    /// <summary>Draws the path as a line.</summary>
    public PdfPage Stroke() => Op("S");

    /// <summary>Fills the path.</summary>
    public PdfPage Fill() => Op("f");

    /// <summary>Fills the path and draws its outline.</summary>
    public PdfPage FillAndStroke() => Op("B");

    /// <summary>A straight line between two points.</summary>
    public PdfPage Line(double x1, double y1, double x2, double y2) => MoveTo(x1, y1).LineTo(x2, y2).Stroke();

    /// <summary>
    /// Writes a text with its left end on the baseline at (<paramref name="x"/>, <paramref name="y"/>), in the current fill colour.
    /// The text stays real text in the file, so it can be selected and copied.
    /// </summary>
    public PdfPage Text(PdfFont font, double size, double x, double y, string text)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return this;
        }

        _fonts.Add(font);
        return Op($"BT /{font.ResourceName} {N(size)} Tf 1 0 0 -1 {N(x)} {N(y)} Tm {font.Encode(text)} Tj ET");
    }

    private PdfPage Op(string operation)
    {
        _content.Append(operation).Append('\n');
        return this;
    }

    private static string C(byte value) => N(value / 255d);

    internal static string N(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);
}
