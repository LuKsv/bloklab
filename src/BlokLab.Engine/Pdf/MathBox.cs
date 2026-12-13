namespace BlokLab.Engine.Pdf;

/// <summary>A laid-out piece of a formula: its size around the baseline and how to draw it on a PDF page.</summary>
public sealed class MathBox
{
    private readonly Action<PdfPage, double, double> _paint;

    internal MathBox(double width, double ascent, double descent, Action<PdfPage, double, double> paint)
    {
        Width = width;
        Ascent = ascent;
        Descent = descent;
        _paint = paint;
    }

    /// <summary>The width in points.</summary>
    public double Width { get; }

    /// <summary>The height above the baseline in points.</summary>
    public double Ascent { get; }

    /// <summary>The depth under the baseline in points.</summary>
    public double Descent { get; }

    /// <summary>The whole height in points.</summary>
    public double Height => Ascent + Descent;

    /// <summary>Draws the formula with its left end at <paramref name="x"/> and its baseline at <paramref name="baseline"/>, in <paramref name="color"/>.</summary>
    public void Draw(PdfPage page, double x, double baseline, PdfColor? color = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        PdfColor ink = color ?? PdfColor.Black;
        page.Save().FillColor(ink).StrokeColor(ink);
        _paint(page, x, baseline);
        page.Restore();
    }
}
