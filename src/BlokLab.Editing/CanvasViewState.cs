// Biblioteka schematów z silnika.
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Pure view transform state for zooming, panning, and grid conversion on the editor canvas.</summary>
// Stan widoku płótna: powiększenie i przesunięcie (enkapsulacja: zmiana tylko przez metody).
public sealed class CanvasViewState
{
    // Najmniejsze powiększenie.
    private const double MinimumZoom = 0.25;
    // Największe powiększenie.
    private const double MaximumZoom = 4;
    // Krok powiększenia na jedno kliknięcie kółka.
    private const double ZoomStep = 1.1;

    // Skala po dopasowaniu (powiększenie 1).
    private double _fitScale = 1;
    // Granice skali albo brak.
    private (double Min, double Max)? _scaleLimits;

    /// <summary>The smallest zoom, as a fraction of the scale a diagram is given when it is fitted with a maximum scale.</summary>
    // Dolna granica największej skali.
    public const double MinimumOfMaximumScale = 0.3;

    /// <summary>The largest zoom, as a multiple of the scale a diagram is given when it is fitted with a maximum scale.</summary>
    // Górna granica największej skali.
    public const double MaximumOfMaximumScale = 2.5;

    /// <summary>Current transform from diagram grid coordinates to viewport coordinates.</summary>
    // Bieżące przekształcenie: skala i przesunięcie (zapis tylko wewnątrz klasy).
    public ViewportTransform Transform { get; private set; } = new(1, 0, 0);

    /// <summary>Current zoom relative to the fitted diagram size.</summary>
    // Powiększenie względem dopasowania.
    public double Zoom => Transform.Scale / _fitScale;

    /// <summary>
    /// Fits <paramref name="diagram"/> to the given viewport and resets zoom and pan; a small diagram is not enlarged beyond
    /// <paramref name="maximumScale"/> viewport units per grid unit but centred at that scale (also an empty one). A diagram
    /// too large for the viewport is not shrunk below <paramref name="minimumScale"/>: it starts at its input (the left edge,
    /// centred vertically when it fits) and the rest is reached by moving the view.
    /// </summary>
    // Dopasowuje schemat do okna.
    public void Fit(Diagram diagram, double width, double height, double padding = 12, double maximumScale = double.PositiveInfinity, double minimumScale = 0)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Przekształcenie, które mieści cały schemat.
        ViewportTransform fitted = ViewportTransform.Fit(diagram, width, height, padding);
        // Prostokąt schematu.
        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        // Za duża skala (albo pusty schemat)…
        if (fitted.Scale > maximumScale || (diagram.Elements.IsEmpty && double.IsFinite(maximumScale)))
        {
            // …środek w poziomie…
            double centerX = bounds.X + (bounds.Width / 2d);
            // …środek w pionie…
            double centerY = bounds.Y + (bounds.Height / 2d);
            // …największa skala, schemat na środku okna.
            fitted = new ViewportTransform(maximumScale, (width / 2) - (centerX * maximumScale), (height / 2) - (centerY * maximumScale));
        }
        // Za mała skala…
        else if (fitted.Scale < minimumScale && !diagram.Elements.IsEmpty)
        {
            // …najmniejsza dozwolona…
            double scale = Math.Min(minimumScale, maximumScale);
            // …przesunięcie w poziomie od lewego marginesu…
            double offsetX = padding - (bounds.X * scale);
            // …w pionie: na środku, gdy się mieści, inaczej od górnego marginesu.
            double offsetY = bounds.Height * scale <= height - (2 * padding)
                ? (height / 2) - ((bounds.Y + (bounds.Height / 2d)) * scale)
                : padding - (bounds.Y * scale);
            // Nowe przekształcenie.
            fitted = new ViewportTransform(scale, offsetX, offsetY);
        }

        // Zapamiętujemy przekształcenie.
        Transform = fitted;
        // To jest nowa skala odniesienia.
        _fitScale = Transform.Scale;

        // With a maximum scale (the size an element has from the start) zooming has fixed walls around it:
        // never much smaller or much larger than that, whatever the diagram.
        _scaleLimits = double.IsFinite(maximumScale)
            ? (maximumScale * MinimumOfMaximumScale, maximumScale * MaximumOfMaximumScale)
            : null;
    }

    /// <summary>Zooms around a viewport point, retaining that point's grid position.</summary>
    /// <param name="deltaY">Wheel delta; negative values zoom in.</param>
    /// <param name="anchorX">Horizontal zoom anchor in viewport coordinates.</param>
    /// <param name="anchorY">Vertical zoom anchor in viewport coordinates.</param>
    // Powiększa kółkiem myszy wokół punktu kursora.
    public void ZoomAt(double deltaY, double anchorX, double anchorY)
    {
        // Liczby muszą być skończone…
        if (!double.IsFinite(deltaY) || !double.IsFinite(anchorX) || !double.IsFinite(anchorY))
        {
            // …inaczej błąd.
            throw new ArgumentOutOfRangeException(nameof(deltaY), "Przesunięcie kółka i punkt powiększenia muszą być skończone.");
        }

        // Nowe powiększenie w granicach.
        double zoom = Math.Clamp(Zoom * Math.Pow(ZoomStep, -deltaY / 100), MinimumZoom, MaximumZoom);
        // Skala.
        double scale = _fitScale * zoom;
        // Są granice skali…
        if (_scaleLimits is (double min, double max))
        {
            // A diagram that is fitted smaller (or larger) than the walls keeps its own fit as the wall on that side.
            scale = Math.Clamp(scale, Math.Min(min, _fitScale), Math.Max(max, _fitScale));
        }

        // Punkt kratki pod kursorem.
        double gridX = (anchorX - Transform.OffsetX) / Transform.Scale;
        // Druga współrzędna.
        double gridY = (anchorY - Transform.OffsetY) / Transform.Scale;
        // Nowe przekształcenie: ten punkt zostaje pod kursorem.
        Transform = new ViewportTransform(scale, anchorX - (gridX * scale), anchorY - (gridY * scale));
    }

    /// <summary>Moves the diagram by a viewport-space pointer delta.</summary>
    // Przesuwa widok.
    public void PanBy(double deltaX, double deltaY)
    {
        // Liczby muszą być skończone…
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY))
        {
            // …inaczej błąd.
            throw new ArgumentOutOfRangeException(nameof(deltaX), "Przesunięcie widoku musi być skończone.");
        }

        // Kopia przekształcenia z nowym przesunięciem.
        Transform = Transform with
        {
            // Przesunięcie w poziomie.
            OffsetX = Transform.OffsetX + deltaX,
            // Przesunięcie w pionie.
            OffsetY = Transform.OffsetY + deltaY,
        };
    }

    /// <summary>Converts a viewport-space point into the nearest diagram grid point.</summary>
    // Punkt ekranu → punkt kratki.
    public GridPoint ToGridPoint(double x, double y) => Transform.ToGridPoint(x, y);
}
