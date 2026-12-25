// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Uniform scale and translation from grid coordinates into a viewport.</summary>
/// <param name="Scale">Positive number of viewport units per grid unit.</param>
/// <param name="OffsetX">Horizontal viewport offset.</param>
/// <param name="OffsetY">Vertical viewport offset.</param>
// Przekształcenie siatki na ekran: skala i przesunięcie (liczby przybliżone tylko do rysowania).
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
    // Dopasowuje schemat do widoku.
    public static ViewportTransform Fit(Diagram diagram, double viewportWidth, double viewportHeight, double padding = 0)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Zła szerokość…
        if (!double.IsFinite(viewportWidth) || viewportWidth <= 0)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(viewportWidth), "Szerokość widoku musi być dodatnia i skończona.");
        }

        // Zła wysokość…
        if (!double.IsFinite(viewportHeight) || viewportHeight <= 0)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(viewportHeight), "Wysokość widoku musi być dodatnia i skończona.");
        }

        // Zły odstęp…
        if (!double.IsFinite(padding) || padding < 0 || (padding * 2) >= viewportWidth || (padding * 2) >= viewportHeight)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(padding), "Odstęp musi być nieujemny i mniejszy niż połowa rozmiaru widoku.");
        }

        // Prostokąt schematu.
        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        // Dostępna szerokość.
        double availableWidth = viewportWidth - (padding * 2);
        // Dostępna wysokość.
        double availableHeight = viewportHeight - (padding * 2);
        // Skala w poziomie.
        double scaleX = bounds.Width == 0 ? double.PositiveInfinity : availableWidth / bounds.Width;
        // Skala w pionie.
        double scaleY = bounds.Height == 0 ? double.PositiveInfinity : availableHeight / bounds.Height;
        // Mniejsza.
        double scale = Math.Min(scaleX, scaleY);
        // Pusty schemat…
        if (double.IsPositiveInfinity(scale))
        {
            // …skala 1.
            scale = 1;
        }

        // Przesunięcie w poziomie (na środek).
        double offsetX = padding + ((availableWidth - (bounds.Width * scale)) / 2) - (bounds.X * scale);
        // Przesunięcie w pionie.
        double offsetY = padding + ((availableHeight - (bounds.Height * scale)) / 2) - (bounds.Y * scale);
        // Przekształcenie.
        return new ViewportTransform(scale, offsetX, offsetY);
    }

    /// <summary>Maps a grid point into viewport coordinates.</summary>
    /// <param name="point">Point in grid coordinates.</param>
    /// <returns>Transformed horizontal and vertical coordinates.</returns>
    // Punkt siatki na ekran.
    public (double X, double Y) Transform(GridPoint point) =>
        ((point.X * Scale) + OffsetX, (point.Y * Scale) + OffsetY);

    /// <summary>Maps viewport coordinates to the nearest grid point.</summary>
    /// <param name="x">Horizontal viewport coordinate.</param>
    /// <param name="y">Vertical viewport coordinate.</param>
    /// <returns>Grid point rounded to the nearest integer coordinate.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The transform or coordinates are invalid or outside grid range.</exception>
    // Punkt ekranu na siatkę (zaokrąglony).
    public GridPoint ToGridPoint(double x, double y)
    {
        // Złe przekształcenie…
        if (!double.IsFinite(Scale) || Scale <= 0 || !double.IsFinite(OffsetX) || !double.IsFinite(OffsetY))
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(Scale), "Skala i przesunięcie widoku muszą być skończone, a skala dodatnia.");
        }

        // Złe współrzędne…
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(x), "Współrzędne widoku muszą być skończone.");
        }

        // Kolumna.
        double gridX = Math.Round((x - OffsetX) / Scale, MidpointRounding.AwayFromZero);
        // Wiersz.
        double gridY = Math.Round((y - OffsetY) / Scale, MidpointRounding.AwayFromZero);
        // Poza zakresem…
        if (gridX < int.MinValue || gridX > int.MaxValue || gridY < int.MinValue || gridY > int.MaxValue)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(x), "Współrzędne wykraczają poza zakres siatki.");
        }

        // Punkt.
        return new GridPoint((int)gridX, (int)gridY);
    }
}
