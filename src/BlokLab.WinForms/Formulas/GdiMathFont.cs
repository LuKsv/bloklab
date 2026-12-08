using System.Drawing.Text;

namespace BlokLab.WinForms.Formulas;

/// <summary>The formula font (Cambria Math, docs/UX.md §9.1) in GDI+: measures and draws text runs.</summary>
public sealed class GdiMathFont : IMathFont, IDisposable
{
    private readonly FontFamily _family;
    private readonly Dictionary<int, Font> _fonts = [];
    private readonly Bitmap _measureBitmap = new(1, 1);
    private readonly Graphics _measure;
    private readonly StringFormat _format;
    private readonly FontStyle _style;

    /// <summary>
    /// The font <paramref name="familyName"/>, by default <see cref="Theming.Theme.MathFontFamily"/>, in
    /// <paramref name="style"/> (prose next to formulas uses the interface font, bold for emphasis).
    /// </summary>
    public GdiMathFont(string familyName = Theming.Theme.MathFontFamily, FontStyle style = FontStyle.Regular)
    {
        _family = new FontFamily(familyName);
        _style = style;
        _measure = Graphics.FromImage(_measureBitmap);
        _measure.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        _format = (StringFormat)StringFormat.GenericTypographic.Clone();
        _format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
    }

    /// <summary>The name of the font family in use.</summary>
    public string FamilyName => _family.Name;

    /// <inheritdoc/>
    public float Width(string text, float size)
    {
        if (text.Length == 0)
        {
            return 0;
        }

        return _measure.MeasureString(text, FontOf(size), PointF.Empty, _format).Width;
    }

    /// <summary>Draws <paramref name="text"/> with its baseline starting at (<paramref name="x"/>, <paramref name="baseline"/>).</summary>
    public void Draw(Graphics g, string text, float size, float x, float baseline, Brush brush)
    {
        Font font = FontOf(size);
        // GDI+ places the top of the line cell at y; the baseline is the cell ascent below it.
        float cellAscent = size * _family.GetCellAscent(_style) / _family.GetEmHeight(_style);
        g.DrawString(text, font, brush, x, baseline - cellAscent, _format);
    }

    // Fonts cached per tenth of a pixel.
    private Font FontOf(float size)
    {
        int key = (int)MathF.Round(size * 10);
        if (!_fonts.TryGetValue(key, out Font? font))
        {
            font = new Font(_family, key / 10F, _style, GraphicsUnit.Pixel);
            _fonts.Add(key, font);
        }

        return font;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Font font in _fonts.Values)
        {
            font.Dispose();
        }

        _fonts.Clear();
        _format.Dispose();
        _measure.Dispose();
        _measureBitmap.Dispose();
        _family.Dispose();
    }
}
