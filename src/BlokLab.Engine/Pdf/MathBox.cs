// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>A laid-out piece of a formula: its size around the baseline and how to draw it on a PDF page.</summary>
// Złożony wzór: wymiary i sposób narysowania.
public sealed class MathBox
{
    // Funkcja rysująca wzór w punkcie linii bazowej.
    private readonly Action<PdfPage, double, double> _paint;

    // Konstruktor z wymiarami i funkcją rysującą.
    internal MathBox(double width, double ascent, double descent, Action<PdfPage, double, double> paint)
    {
        // Zapamiętujemy szerokość.
        Width = width;
        // Zapamiętujemy wysokość nad linią bazową.
        Ascent = ascent;
        // Zapamiętujemy głębokość pod linią bazową.
        Descent = descent;
        // Zapamiętujemy funkcję rysującą.
        _paint = paint;
    }

    /// <summary>The width in points.</summary>
    // Szerokość wzoru.
    public double Width { get; }

    /// <summary>The height above the baseline in points.</summary>
    // Wysokość nad linią bazową.
    public double Ascent { get; }

    /// <summary>The depth under the baseline in points.</summary>
    // Głębokość pod linią bazową.
    public double Descent { get; }

    /// <summary>The whole height in points.</summary>
    // Cała wysokość.
    public double Height => Ascent + Descent;

    /// <summary>Draws the formula with its left end at <paramref name="x"/> and its baseline at <paramref name="baseline"/>, in <paramref name="color"/>.</summary>
    // Rysuje wzór w punkcie (x, linia bazowa) w kolorze.
    public void Draw(PdfPage page, double x, double baseline, PdfColor? color = null)
    {
        // Strona musi być podana.
        ArgumentNullException.ThrowIfNull(page);
        // Kolor: podany albo czarny.
        PdfColor ink = color ?? PdfColor.Black;
        // Ustawienia koloru.
        page.Save().FillColor(ink).StrokeColor(ink);
        // Rysujemy.
        _paint(page, x, baseline);
        // Przywracamy stan grafiki.
        page.Restore();
    }
}
