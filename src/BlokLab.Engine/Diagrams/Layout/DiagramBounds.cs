namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Calculates the smallest grid rectangle containing a diagram and its routed wires.</summary>
public static class DiagramBounds
{
    /// <summary>Returns bounds around all elements and routed wire points.</summary>
    /// <param name="diagram">Diagram to measure.</param>
    /// <returns>Grid bounds, or an empty rectangle at the origin for an empty diagram.</returns>
    /// <exception cref="ArgumentNullException">The diagram is null.</exception>
    /// <exception cref="OverflowException">The bounds cannot be represented by grid coordinates.</exception>
    public static GridRectangle GetBounds(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        long minimumX = 0;
        long minimumY = 0;
        long maximumX = 0;
        long maximumY = 0;
        bool hasContent = false;

        foreach (Element element in diagram.Elements)
        {
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            Include(bounds.X, bounds.Y);
            Include(bounds.Right, bounds.Bottom);
        }

        foreach (Wire wire in diagram.Wires)
        {
            foreach (GridPoint point in WireRouter.Route(diagram, wire))
            {
                Include(point.X, point.Y);
            }
        }

        if (!hasContent)
        {
            return default;
        }

        return new GridRectangle(
            checked((int)minimumX),
            checked((int)minimumY),
            checked((int)(maximumX - minimumX)),
            checked((int)(maximumY - minimumY)));

        void Include(long x, long y)
        {
            if (!hasContent)
            {
                minimumX = maximumX = x;
                minimumY = maximumY = y;
                hasContent = true;
                return;
            }

            minimumX = Math.Min(minimumX, x);
            minimumY = Math.Min(minimumY, y);
            maximumX = Math.Max(maximumX, x);
            maximumY = Math.Max(maximumY, y);
        }
    }
}
