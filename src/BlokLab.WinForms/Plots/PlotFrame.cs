namespace BlokLab.WinForms.Plots;

/// <summary>
/// The conversion between the values of a plot and the pixels of the control (the twin of the website's <c>Px</c>/<c>Py</c>
/// in <c>LineChart.razor</c>): the plotting area inside the margins and the two axes. Pure, so it is tested without a window.
/// </summary>
public sealed record PlotFrame(RectangleF Area, PlotAxis X, PlotAxis Y)
{
    /// <summary>The horizontal pixel of the value <paramref name="x"/>.</summary>
    public float PixelX(double x) => (float)(Area.Left + (X.Fraction(x) * Area.Width));

    /// <summary>The vertical pixel of the value <paramref name="y"/> (larger values are higher, so smaller pixel rows).</summary>
    public float PixelY(double y) => (float)(Area.Bottom - (Y.Fraction(y) * Area.Height));

    /// <summary>The value of x at the horizontal pixel <paramref name="pixel"/>.</summary>
    public double ValueX(float pixel) => X.Min + (((pixel - Area.Left) / Area.Width) * (X.Max - X.Min));

    /// <summary>The value of y at the vertical pixel <paramref name="pixel"/>.</summary>
    public double ValueY(float pixel) => Y.Min + (((Area.Bottom - pixel) / Area.Height) * (Y.Max - Y.Min));

    /// <summary>Whether the pixel lies inside the plotting area.</summary>
    public bool Contains(PointF pixel) => Area.Contains(pixel);

    /// <summary>The plotting area for a control of <paramref name="size"/> with margins for the tick labels and axis names (in pixels).</summary>
    public static RectangleF AreaFor(Size size, float left, float top, float right, float bottom) =>
        new(left, top, Math.Max(1, size.Width - left - right), Math.Max(1, size.Height - top - bottom));
}
