// Biblioteka schematów z silnika.
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// Puts a new element where it looks tidy at once: centred on the mouse, on the dots of the grid, in the row of a nearby
/// element (so the wire between them is straight), a regular distance after a loose output, and never on top of another element.
/// </summary>
// Porządne miejsce dla nowego elementu: na siatce, w wierszu sąsiada, za wolnym wyjściem.
public static class PlacementTidy
{
    /// <summary>Grid units between the dots; positions are multiples of it.</summary>
    // Krok siatki w kratkach.
    public const int Step = 2;

    /// <summary>How far, in grid units, a row of another element pulls the new element into line with it.</summary>
    // Zasięg dociągania do wiersza.
    public const int AlignReach = 3;

    /// <summary>The distance between a loose output and the element placed after it (their loose ends do not touch).</summary>
    // Odstęp za poprzednim elementem w łańcuchu.
    public const int ChainGap = 6;

    // A loose output this far to the left (and no further) is the one the new element continues.
    private const int ChainReach = 12;

    /// <summary>The tidy position of <paramref name="prototype"/> (an element of the kind to place) for the mouse at <paramref name="cursor"/>.</summary>
    /// <param name="diagram">The diagram the element is added to.</param>
    /// <param name="prototype">An element of the kind to place; only its kind and size count.</param>
    /// <param name="cursor">The grid point under the mouse.</param>
    // Miejsce dla nowego elementu przy kursorze.
    public static GridPoint Position(Diagram diagram, Element prototype, GridPoint cursor)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wzór elementu nie może być null.
        ArgumentNullException.ThrowIfNull(prototype);
        // Geometria elementu w punkcie (0, 0).
        ElementGeometry shape = new(prototype with { Position = default });
        // Szerokość.
        int width = shape.Bounds.Width;
        // Wysokość.
        int height = shape.Bounds.Height;
        // Czy to rozgałęzienie (punkt).
        bool isPoint = prototype is BranchElement;
        // Wysokość portów bocznych względem góry elementu.
        int rowOffset = shape.Ports.Where(port => port.Side is Side.Left or Side.Right).Select(port => shape.PortPosition(port.Reference).Y).DefaultIfEmpty(height / 2).First();
        // Czy ma wejście z lewej.
        bool takesInput = shape.Ports.Any(port => port.Reference.Direction == PortDirection.Input && port.Side == Side.Left);

        // Wiersz na siatce.
        int row = Snap(cursor.Y);
        // Lewa krawędź na siatce.
        int left = Snap(cursor.X - (width / 2));
        // Rozgałęzienie…
        if (isPoint)
        {
            // …po prostu na siatce pod kursorem.
            return new GridPoint(Snap(cursor.X), row);
        }

        // Wiersze portów innych elementów.
        List<(int Y, bool FreeOutput, GridPoint Position)> rows = [];
        // Dla każdego elementu (bez rozgałęzień)…
        foreach (Element element in diagram.Elements.Where(element => element is not BranchElement))
        {
            // …jego geometria…
            ElementGeometry geometry = new(element);
            // …dla każdego portu bocznego…
            foreach (ElementPort port in geometry.Ports.Where(port => port.Side is Side.Left or Side.Right))
            {
                // …położenie portu…
                GridPoint at = geometry.PortPosition(port.Reference);
                // …czy to wolne wyjście…
                bool freeOutput = port.Reference.Direction == PortDirection.Output && diagram.OutgoingWires(port.Reference).IsEmpty;
                // …zapamiętujemy wiersz.
                rows.Add((at.Y, freeOutput, at));
            }
        }

        // The row of the nearest port wins; a loose output wins a tie (the new element continues it).
        if (rows.Count > 0)
        {
            // Najbliższy wiersz.
            (int Y, bool FreeOutput, GridPoint Position) nearest = rows
                .OrderBy(candidate => Math.Abs(candidate.Y - row))
                .ThenByDescending(candidate => candidate.FreeOutput)
                .First();
            // Blisko…
            if (Math.Abs(nearest.Y - row) <= AlignReach)
            {
                // …dociągamy.
                row = nearest.Y;
            }
        }

        // Element z wejściem…
        if (takesInput)
        {
            // A loose output in this row, a little to the left: put the element a regular distance after it.
            GridPoint? chain = rows
                .Where(candidate => candidate.FreeOutput && candidate.Y == row && left - candidate.Position.X >= 0 && left - candidate.Position.X <= ChainReach)
                .OrderBy(candidate => left - candidate.Position.X)
                .Select(candidate => (GridPoint?)candidate.Position)
                .FirstOrDefault();
            // Wolne wyjście w tym wierszu…
            if (chain is GridPoint output)
            {
                // …stawiamy za nim.
                left = output.X + ChainGap;
            }
        }

        // Górna krawędź.
        int top = row - rowOffset;
        // Przesuwamy w prawo, dopóki nachodzi na inny element (najwyżej 200 razy)…
        for (int attempt = 0; attempt < 200 && Overlaps(diagram, new GridRectangle(left, top, width, height)); attempt++)
        {
            // …o krok siatki.
            left += Step;
        }

        // Wynik.
        return new GridPoint(left, top);
    }

    // Zaokrągla do siatki.
    private static int Snap(int value) => (int)Math.Round(value / (double)Step, MidpointRounding.AwayFromZero) * Step;

    // One grid unit of air around every element.
    private static bool Overlaps(Diagram diagram, GridRectangle area) => diagram.Elements
        .Where(element => element is not BranchElement)
        .Select(element => new ElementGeometry(element).Bounds)
        .Any(other => area.X < other.Right + 1 && other.X < area.Right + 1 && area.Y < other.Bottom + 1 && other.Y < area.Bottom + 1);
}
