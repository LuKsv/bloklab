// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Places the label of a wire (a signal name such as <c>E</c> or <c>X1</c>) on the longest horizontal segment of its
/// route: in the middle of the segment, above it, or below it when above is taken, or moved along the segment, so that
/// the text never covers an element (LAY-010).
/// </summary>
// Miejsce podpisu przewodu (bez nachodzenia na elementy); klasa statyczna.
public static class WireLabelPlacer
{
    /// <summary>The width of a label in grid units: one unit per character, at least two.</summary>
    // Szerokość podpisu.
    public static int LabelWidth(string label)
    {
        // Podpis nie może być null.
        ArgumentNullException.ThrowIfNull(label);
        // Co najmniej 2 kratki.
        return Math.Max(2, label.Length);
    }

    /// <summary>The place of the wire's label, or null when the wire has no label or no horizontal segment has room for it.</summary>
    /// <param name="diagram">The diagram the wire belongs to (its elements must not be covered).</param>
    /// <param name="wire">The wire with a <see cref="Wire.Label"/>.</param>
    /// <param name="route">The route of the wire (see <see cref="WireRouter.Route"/>).</param>
    // Szuka miejsca podpisu na trasie przewodu (null, gdy brak).
    public static WireLabelPlacement? Place(Diagram diagram, Wire wire, ImmutableArray<GridPoint> route)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Przewód nie może być null.
        ArgumentNullException.ThrowIfNull(wire);
        // Bez podpisu albo trasy…
        if (string.IsNullOrEmpty(wire.Label) || route.IsDefaultOrEmpty)
        {
            // …nic.
            return null;
        }

        // Szerokość.
        int width = LabelWidth(wire.Label);
        // Przeszkody: elementy poza rozgałęzieniami.
        GridRectangle[] obstacles =
        [
            .. diagram.Elements.Where(element => element is not BranchElement).Select(element => new ElementGeometry(element).Bounds),
        ];

        // Longest first; equal lengths keep the order along the wire.
        (GridPoint From, GridPoint To)[] segments =
        [
            .. route.Zip(route.Skip(1))
                .Where(segment => segment.First.Y == segment.Second.Y && segment.First.X != segment.Second.X)
                .Select(segment => (From: segment.First, To: segment.Second))
                .OrderByDescending(segment => Math.Abs(segment.To.X - segment.From.X)),
        ];
        // Dla każdego odcinka poziomego…
        foreach ((GridPoint from, GridPoint to) in segments)
        {
            // …lewy koniec…
            int left = Math.Min(from.X, to.X);
            // …prawy…
            int right = Math.Max(from.X, to.X);
            // …środek…
            int middle = left + ((right - left) / 2);
            // …coraz dalej od środka…
            for (int offset = 0; offset <= right - left; offset++)
            {
                // …w lewo i w prawo…
                foreach (int shift in offset == 0 ? [0] : (ReadOnlySpan<int>)[-offset, offset])
                {
                    // …środek podpisu…
                    int centerX = middle + shift;
                    // …lewa krawędź…
                    int boxLeft = centerX - (width / 2);
                    // …nie mieści się…
                    if (boxLeft < left || boxLeft + width > right)
                    {
                        // …dalej.
                        continue;
                    }

                    // …nad albo pod przewodem…
                    foreach (bool above in (ReadOnlySpan<bool>)[true, false])
                    {
                        // …prostokąt…
                        GridRectangle box = new(boxLeft, above ? from.Y - 1 : from.Y, width, 1);
                        // …bez przeszkód…
                        if (!obstacles.Any(obstacle => Overlaps(box, obstacle)))
                        {
                            // …znalezione.
                            return new WireLabelPlacement(box, above, new GridPoint(centerX, from.Y));
                        }
                    }
                }
            }
        }

        // Brak miejsca.
        return null;
    }

    // Czy prostokąty nachodzą na siebie.
    private static bool Overlaps(GridRectangle a, GridRectangle b) =>
        a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
}
