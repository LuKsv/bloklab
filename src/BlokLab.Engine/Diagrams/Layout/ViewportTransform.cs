namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Uniform scale and translation from grid coordinates into a viewport.</summary>
/// <param name="Scale">Positive number of viewport units per grid unit.</param>
/// <param name="OffsetX">Horizontal viewport offset.</param>
/// <param name="OffsetY">Vertical viewport offset.</param>
public readonly record struct ViewportTransform(double Scale, double OffsetX, double OffsetY)
{
    /// <summary>Fits a diagram into a viewport while preserving aspect ratio and centering its bounds.</summary>
    /// <param name="diagram">Diagram whose bounds are fitted.</param>
    /// <param name="viewportWidth">Viewport width in display units.</param>
    /// <param name="viewportHeight">Viewport height in display units.</param>
    /// <param name="padding">Minimum padding around diagram bounds, in display units.</param>
    /// <returns>A transform that maps the diagram bounds into the viewport.</returns>
    /// <exception cref="ArgumentNullException">The diagram is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A viewport dimension is invalid or padding leaves no drawing area.</exception>
    public static ViewportTransform Fit(Diagram diagram, double viewportWidth, double viewportHeight, double padding = 0)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (!double.IsFinite(viewportWidth) || viewportWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(viewportWidth), "Szerokość widoku musi być dodatnia i skończona.");
        }

        if (!double.IsFinite(viewportHeight) || viewportHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(viewportHeight), "Wysokość widoku musi być dodatnia i skończona.");
        }

        if (!double.IsFinite(padding) || padding < 0 || (padding * 2) >= viewportWidth || (padding * 2) >= viewportHeight)
        {
            throw new ArgumentOutOfRangeException(nameof(padding), "Odstęp musi być nieujemny i mniejszy niż połowa rozmiaru widoku.");
        }

        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        double availableWidth = viewportWidth - (padding * 2);
        double availableHeight = viewportHeight - (padding * 2);
        double scaleX = bounds.Width == 0 ? double.PositiveInfinity : availableWidth / bounds.Width;
        double scaleY = bounds.Height == 0 ? double.PositiveInfinity : availableHeight / bounds.Height;
        double scale = Math.Min(scaleX, scaleY);
        if (double.IsPositiveInfinity(scale))
        {
            scale = 1;
        }

        double offsetX = padding + ((availableWidth - (bounds.Width * scale)) / 2) - (bounds.X * scale);
        double offsetY = padding + ((availableHeight - (bounds.Height * scale)) / 2) - (bounds.Y * scale);
        return new ViewportTransform(scale, offsetX, offsetY);
    }

    /// <summary>Maps a grid point into viewport coordinates.</summary>
    /// <param name="point">Point in grid coordinates.</param>
    /// <returns>Transformed horizontal and vertical coordinates.</returns>
    public (double X, double Y) Transform(GridPoint point) =>
        ((point.X * Scale) + OffsetX, (point.Y * Scale) + OffsetY);

    /// <summary>Maps viewport coordinates to the nearest grid point.</summary>
    /// <param name="x">Horizontal viewport coordinate.</param>
    /// <param name="y">Vertical viewport coordinate.</param>
    /// <returns>Grid point rounded to the nearest integer coordinate.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The transform or coordinates are invalid or outside grid range.</exception>
    public GridPoint ToGridPoint(double x, double y)
    {
        if (!double.IsFinite(Scale) || Scale <= 0 || !double.IsFinite(OffsetX) || !double.IsFinite(OffsetY))
        {
            throw new ArgumentOutOfRangeException(nameof(Scale), "Skala i przesunięcie widoku muszą być skończone, a skala dodatnia.");
        }

        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            throw new ArgumentOutOfRangeException(nameof(x), "Współrzędne widoku muszą być skończone.");
        }

        double gridX = Math.Round((x - OffsetX) / Scale, MidpointRounding.AwayFromZero);
        double gridY = Math.Round((y - OffsetY) / Scale, MidpointRounding.AwayFromZero);
        if (gridX < int.MinValue || gridX > int.MaxValue || gridY < int.MinValue || gridY > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(x), "Współrzędne wykraczają poza zakres siatki.");
        }

        return new GridPoint((int)gridX, (int)gridY);
    }
}
