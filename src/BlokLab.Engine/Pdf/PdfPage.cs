// Biblioteki: formatowanie liczb i budowanie tekstu.
using System.Globalization;
using System.Text;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// One page of a <see cref="PdfDocument"/> with drawing commands. The origin is the top-left corner and y grows downwards (like on a screen);
/// all sizes are in PDF points (1/72 inch).
/// </summary>
// Strona PDF: polecenia rysowania zapisywane jako tekst (metody zwracają stronę, żeby łączyć wywołania).
public sealed class PdfPage
{
    // Treść strony.
    private readonly StringBuilder _content = new();
    // Czcionki użyte na stronie.
    private readonly HashSet<PdfFont> _fonts = [];

    // Tworzy stronę o rozmiarze.
    internal PdfPage(double width, double height)
    {
        // Zapamiętujemy szerokość.
        Width = width;
        // Zapamiętujemy wysokość.
        Height = height;
        // Odwracamy oś Y, żeby y rosło w dół jak na ekranie.
        _content.Append("1 0 0 -1 0 ").Append(N(height)).Append(" cm\n");
    }

    /// <summary>The width of the page in points.</summary>
    // Szerokość w punktach.
    public double Width { get; }

    /// <summary>The height of the page in points.</summary>
    // Wysokość w punktach.
    public double Height { get; }

    // Czcionki użyte na stronie.
    internal IReadOnlyCollection<PdfFont> Fonts => _fonts;

    // Treść strony jako tekst.
    internal string Content => _content.ToString();

    /// <summary>Remembers the drawing state (colours, line width, clip) to bring it back with <see cref="Restore"/>.</summary>
    // Zapamiętuje stan grafiki.
    public PdfPage Save() => Op("q");

    /// <summary>Brings back the state remembered by <see cref="Save"/>.</summary>
    // Przywraca stan grafiki.
    public PdfPage Restore() => Op("Q");

    /// <summary>The colour of fills and text.</summary>
    // Kolor wypełnienia.
    public PdfPage FillColor(PdfColor color) => Op($"{C(color.R)} {C(color.G)} {C(color.B)} rg");

    /// <summary>The colour of lines.</summary>
    // Kolor linii.
    public PdfPage StrokeColor(PdfColor color) => Op($"{C(color.R)} {C(color.G)} {C(color.B)} RG");

    /// <summary>The thickness of lines in points.</summary>
    // Grubość linii.
    public PdfPage LineWidth(double width) => Op($"{N(width)} w");

    /// <summary>Dashed lines: <paramref name="on"/> points drawn, <paramref name="off"/> points left out; (0, 0) means a solid line.</summary>
    // Linia przerywana (albo ciągła).
    public PdfPage Dash(double on, double off) => Op(on <= 0 ? "[] 0 d" : $"[{N(on)} {N(off)}] 0 d");

    /// <summary>Starts a new line at a point.</summary>
    // Przesuwa pióro.
    public PdfPage MoveTo(double x, double y) => Op($"{N(x)} {N(y)} m");

    /// <summary>Continues the line to a point.</summary>
    // Odcinek.
    public PdfPage LineTo(double x, double y) => Op($"{N(x)} {N(y)} l");

    /// <summary>Continues with a Bézier curve with two control points.</summary>
    // Krzywa Béziera.
    public PdfPage CurveTo(double x1, double y1, double x2, double y2, double x3, double y3) => Op($"{N(x1)} {N(y1)} {N(x2)} {N(y2)} {N(x3)} {N(y3)} c");

    /// <summary>Adds a rectangle to the path.</summary>
    // Prostokąt.
    public PdfPage Rectangle(double x, double y, double width, double height) => Op($"{N(x)} {N(y)} {N(width)} {N(height)} re");

    /// <summary>Adds a circle (four curves) to the path.</summary>
    // Koło z czterech krzywych Béziera.
    public PdfPage Circle(double centerX, double centerY, double radius)
    {
        // Stała przybliżenia ćwiartki koła.
        const double Kappa = 0.5522847498;
        // Odległość punktów kontrolnych.
        double c = radius * Kappa;
        // Start z prawej.
        MoveTo(centerX + radius, centerY);
        // Ćwiartka dolna prawa.
        CurveTo(centerX + radius, centerY + c, centerX + c, centerY + radius, centerX, centerY + radius);
        // Ćwiartka dolna lewa.
        CurveTo(centerX - c, centerY + radius, centerX - radius, centerY + c, centerX - radius, centerY);
        // Ćwiartka górna lewa.
        CurveTo(centerX - radius, centerY - c, centerX - c, centerY - radius, centerX, centerY - radius);
        // Ćwiartka górna prawa.
        CurveTo(centerX + c, centerY - radius, centerX + radius, centerY - c, centerX + radius, centerY);
        // Domykamy.
        return Close();
    }

    /// <summary>Closes the current line back to its start.</summary>
    // Domyka ścieżkę.
    public PdfPage Close() => Op("h");

    /// <summary>Draws the path as a line.</summary>
    // Obrysowuje ścieżkę.
    public PdfPage Stroke() => Op("S");

    /// <summary>Fills the path.</summary>
    // Wypełnia ścieżkę.
    public PdfPage Fill() => Op("f");

    /// <summary>Fills the path and draws its outline.</summary>
    // Wypełnia i obrysowuje.
    public PdfPage FillAndStroke() => Op("B");

    /// <summary>A straight line between two points.</summary>
    // Odcinek od razu obrysowany.
    public PdfPage Line(double x1, double y1, double x2, double y2) => MoveTo(x1, y1).LineTo(x2, y2).Stroke();

    /// <summary>
    /// Writes a text with its left end on the baseline at (<paramref name="x"/>, <paramref name="y"/>), in the current fill colour.
    /// The text stays real text in the file, so it can be selected and copied.
    /// </summary>
    // Tekst w punkcie (x, linia bazowa).
    public PdfPage Text(PdfFont font, double size, double x, double y, string text)
    {
        // Czcionka musi być podana.
        ArgumentNullException.ThrowIfNull(font);
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Pusty tekst pomijamy.
        if (text.Length == 0)
        {
            // Bez zmian.
            return this;
        }

        // Zapamiętujemy czcionkę.
        _fonts.Add(font);
        // Polecenie tekstu (odwrócone z powrotem, żeby litery nie były do góry nogami).
        return Op($"BT /{font.ResourceName} {N(size)} Tf 1 0 0 -1 {N(x)} {N(y)} Tm {font.Encode(text)} Tj ET");
    }

    // Dopisuje polecenie do treści.
    private PdfPage Op(string operation)
    {
        // Dopisujemy z nową linią.
        _content.Append(operation).Append('\n');
        // Strona do łączenia wywołań.
        return this;
    }

    // Składowa koloru 0–255 na 0–1.
    private static string C(byte value) => N(value / 255d);

    // Liczba z najwyżej trzema miejscami po kropce.
    internal static string N(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);
}
