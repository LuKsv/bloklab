using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Editing;

/// <summary>Pure view transform state for zooming, panning, and grid conversion on the editor canvas.</summary>
public sealed class CanvasViewState
{
    private const double MinimumZoom = 0.25;
    private const double MaximumZoom = 4;
    private const double ZoomStep = 1.1;

    private double _fitScale = 1;
    private (double Min, double Max)? _scaleLimits;

    /// <summary>The smallest zoom, as a fraction of the scale a diagram is given when it is fitted with a maximum scale.</summary>
    public const double MinimumOfMaximumScale = 0.3;

    /// <summary>The largest zoom, as a multiple of the scale a diagram is given when it is fitted with a maximum scale.</summary>
    public const double MaximumOfMaximumScale = 2.5;

    /// <summary>Current transform from diagram grid coordinates to viewport coordinates.</summary>
    public ViewportTransform Transform { get; private set; } = new(1, 0, 0);

    /// <summary>Current zoom relative to the fitted diagram size.</summary>
    public double Zoom => Transform.Scale / _fitScale;

    /// <summary>
    /// Fits <paramref name="diagram"/> to the given viewport and resets zoom and pan; a small diagram is not enlarged beyond
    /// <paramref name="maximumScale"/> viewport units per grid unit but centred at that scale (also an empty one).
    /// </summary>
    public void Fit(Diagram diagram, double width, double height, double padding = 12, double maximumScale = double.PositiveInfinity)
    {
        ViewportTransform fitted = ViewportTransform.Fit(diagram, width, height, padding);
        if (fitted.Scale > maximumScale || (diagram.Elements.IsEmpty && double.IsFinite(maximumScale)))
        {
            GridRectangle bounds = DiagramBounds.GetBounds(diagram);
            double centerX = bounds.X + (bounds.Width / 2d);
            double centerY = bounds.Y + (bounds.Height / 2d);
            fitted = new ViewportTransform(maximumScale, (width / 2) - (centerX * maximumScale), (height / 2) - (centerY * maximumScale));
        }

        Transform = fitted;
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
    public void ZoomAt(double deltaY, double anchorX, double anchorY)
    {
        if (!double.IsFinite(deltaY) || !double.IsFinite(anchorX) || !double.IsFinite(anchorY))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaY), "Przesunięcie kółka i punkt powiększenia muszą być skończone.");
        }

        double zoom = Math.Clamp(Zoom * Math.Pow(ZoomStep, -deltaY / 100), MinimumZoom, MaximumZoom);
        double scale = _fitScale * zoom;
        if (_scaleLimits is (double min, double max))
        {
            // A diagram that is fitted smaller (or larger) than the walls keeps its own fit as the wall on that side.
            scale = Math.Clamp(scale, Math.Min(min, _fitScale), Math.Max(max, _fitScale));
        }

        double gridX = (anchorX - Transform.OffsetX) / Transform.Scale;
        double gridY = (anchorY - Transform.OffsetY) / Transform.Scale;
        Transform = new ViewportTransform(scale, anchorX - (gridX * scale), anchorY - (gridY * scale));
    }

    /// <summary>Moves the diagram by a viewport-space pointer delta.</summary>
    public void PanBy(double deltaX, double deltaY)
    {
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaX), "Przesunięcie widoku musi być skończone.");
        }

        Transform = Transform with
        {
            OffsetX = Transform.OffsetX + deltaX,
            OffsetY = Transform.OffsetY + deltaY,
        };
    }

    /// <summary>Converts a viewport-space point into the nearest diagram grid point.</summary>
    public GridPoint ToGridPoint(double x, double y) => Transform.ToGridPoint(x, y);
}
