// Biblioteka do rysowania tekstu.
using System.Drawing.Text;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>The formula font (Cambria Math, docs/UX.md §9.1) in GDI+: measures and draws text runs.</summary>
// Czcionka wzorów oparta na GDI+; realizuje interfejsy IMathFont i IDisposable.
public sealed class GdiMathFont : IMathFont, IDisposable
{
    // Rodzina czcionek.
    private readonly FontFamily _family;
    // Czcionki według rozmiaru.
    private readonly Dictionary<int, Font> _fonts = [];
    // Bitmapa do mierzenia.
    private readonly Bitmap _measureBitmap = new(1, 1);
    // Grafika do mierzenia.
    private readonly Graphics _measure;
    // Ustawienia tekstu.
    private readonly StringFormat _format;
    // Styl.
    private readonly FontStyle _style;

    /// <summary>
    /// The font <paramref name="familyName"/>, by default <see cref="Theming.Theme.MathFontFamily"/>, in
    /// <paramref name="style"/> (prose next to formulas uses the interface font, bold for emphasis).
    /// </summary>
    // Konstruktor.
    public GdiMathFont(string familyName = Theming.Theme.MathFontFamily, FontStyle style = FontStyle.Regular)
    {
        // Rodzina.
        _family = new FontFamily(familyName);
        // Styl.
        _style = style;
        // Grafika do mierzenia.
        _measure = Graphics.FromImage(_measureBitmap);
        // Wygładzanie.
        _measure.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        // Ustawienia typograficzne.
        _format = (StringFormat)StringFormat.GenericTypographic.Clone();
        // Mierzymy też spacje na końcu, bez zawijania.
        _format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
    }

    /// <summary>The name of the font family in use.</summary>
    // Nazwa rodziny.
    public string FamilyName => _family.Name;

    /// <inheritdoc/>
    // Szerokość tekstu.
    public float Width(string text, float size)
    {
        // Pusty…
        if (text.Length == 0)
        {
            // …zero.
            return 0;
        }

        // Szerokość zmierzona.
        return _measure.MeasureString(text, FontOf(size), PointF.Empty, _format).Width;
    }

    /// <summary>Draws <paramref name="text"/> with its baseline starting at (<paramref name="x"/>, <paramref name="baseline"/>).</summary>
    // Rysuje tekst na linii bazowej.
    public void Draw(Graphics g, string text, float size, float x, float baseline, Brush brush)
    {
        // Czcionka.
        Font font = FontOf(size);
        // GDI+ places the top of the line cell at y; the baseline is the cell ascent below it.
        float cellAscent = size * _family.GetCellAscent(_style) / _family.GetEmHeight(_style);
        // Rysujemy.
        g.DrawString(text, font, brush, x, baseline - cellAscent, _format);
    }

    // Fonts cached per tenth of a pixel.
    private Font FontOf(float size)
    {
        // Klucz: dziesiąte części piksela.
        int key = (int)MathF.Round(size * 10);
        // Brak w pamięci…
        if (!_fonts.TryGetValue(key, out Font? font))
        {
            // …nowa czcionka…
            font = new Font(_family, key / 10F, _style, GraphicsUnit.Pixel);
            // …zapamiętujemy.
            _fonts.Add(key, font);
        }

        // Czcionka.
        return font;
    }

    /// <inheritdoc/>
    // Zwalnianie zasobów.
    public void Dispose()
    {
        // Dla każdej czcionki…
        foreach (Font font in _fonts.Values)
        {
            // …zwalniamy.
            font.Dispose();
        }

        // Czyścimy.
        _fonts.Clear();
        // Ustawienia.
        _format.Dispose();
        // Grafika.
        _measure.Dispose();
        // Bitmapa.
        _measureBitmap.Dispose();
        // Rodzina.
        _family.Dispose();
    }
}
