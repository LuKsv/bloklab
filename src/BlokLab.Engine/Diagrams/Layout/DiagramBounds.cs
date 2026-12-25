// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Calculates the smallest grid rectangle containing a diagram and its routed wires.</summary>
// Prostokąt obejmujący cały schemat; klasa statyczna.
public static class DiagramBounds
{
    /// <summary>Returns bounds around all elements and routed wire points.</summary>
    /// <param name="diagram">Diagram to measure.</param>
    /// <returns>Grid bounds, or an empty rectangle at the origin for an empty diagram.</returns>
    /// <exception cref="ArgumentNullException">The diagram is null.</exception>
    /// <exception cref="OverflowException">The bounds cannot be represented by grid coordinates.</exception>
    // Prostokąt z elementami i przewodami.
    public static GridRectangle GetBounds(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Najmniejsza kolumna.
        long minimumX = 0;
        // Najmniejszy wiersz.
        long minimumY = 0;
        // Największa kolumna.
        long maximumX = 0;
        // Największy wiersz.
        long maximumY = 0;
        // Czy coś już dodano.
        bool hasContent = false;

        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …jego prostokąt…
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            // …lewy górny róg…
            Include(bounds.X, bounds.Y);
            // …prawy dolny.
            Include(bounds.Right, bounds.Bottom);
        }

        // Dla każdego przewodu…
        foreach (Wire wire in diagram.Wires)
        {
            // …dla każdego punktu trasy…
            foreach (GridPoint point in WireRouter.Route(diagram, wire))
            {
                // …dodajemy.
                Include(point.X, point.Y);
            }
        }

        // Pusty schemat…
        if (!hasContent)
        {
            // …pusty prostokąt.
            return default;
        }

        // Prostokąt.
        return new GridRectangle(
            checked((int)minimumX),
            checked((int)minimumY),
            checked((int)(maximumX - minimumX)),
            checked((int)(maximumY - minimumY)));

        // Funkcja lokalna: poszerza prostokąt o punkt.
        void Include(long x, long y)
        {
            // Pierwszy punkt…
            if (!hasContent)
            {
                // …kolumny…
                minimumX = maximumX = x;
                // …wiersze…
                minimumY = maximumY = y;
                // …już jest…
                hasContent = true;
                // …koniec.
                return;
            }

            // Mniejsza kolumna.
            minimumX = Math.Min(minimumX, x);
            // Mniejszy wiersz.
            minimumY = Math.Min(minimumY, y);
            // Większa kolumna.
            maximumX = Math.Max(maximumX, x);
            // Większy wiersz.
            maximumY = Math.Max(maximumY, y);
        }
    }
}
