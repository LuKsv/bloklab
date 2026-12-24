// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// The guides for dragging (EDI-031): when the centre of a dragged element comes within <see cref="Reach"/> grid units of
/// the centre of another element, horizontally or vertically, it is pulled into line and a guide line is shown.
/// Pure logic; the canvases only apply the adjustment and draw the lines.
/// </summary>
// Linie pomocnicze przy przeciąganiu: dociąga środki bloków do środków innych bloków.
public static class AlignmentGuides
{
    /// <summary>How close, in grid units, centres must come to be pulled into line.</summary>
    // Zasięg dociągania w kratkach.
    public const int Reach = 1;

    /// <summary>
    /// Looks for alignments of the <paramref name="moving"/> elements, imagined shifted by <paramref name="offset"/>
    /// from where they are in <paramref name="diagram"/>, with the elements that stay.
    /// </summary>
    /// <param name="diagram">The diagram with the dragged elements at the place where the drag started.</param>
    /// <param name="moving">Ids of the dragged elements.</param>
    /// <param name="offset">How far the pointer has taken them from there, in grid units.</param>
    // Szuka wyrównań dla przeciąganych elementów przesuniętych o offset.
    public static AlignmentResult Find(Diagram diagram, IReadOnlySet<string> moving, GridPoint offset)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Zbiór przeciąganych nie może być null.
        ArgumentNullException.ThrowIfNull(moving);
        // Prostokąty przeciąganych elementów (po przesunięciu).
        (string Id, GridRectangle Bounds)[] dragged = [.. Boxes(diagram, moving, include: true, offset)];
        // Prostokąty elementów, które stoją w miejscu.
        (string Id, GridRectangle Bounds)[] fixedBoxes = [.. Boxes(diagram, moving, include: false, default)];
        // Brak przeciąganych albo stojących…
        if (dragged.Length == 0 || fixedBoxes.Length == 0)
        {
            // …nie ma czego wyrównywać.
            return AlignmentResult.None;
        }

        // Najmniejsza poprawka w poziomie, która wyrównuje środki.
        int adjustX = Closest(dragged, fixedBoxes, horizontalCentres: true);
        // Najmniejsza poprawka w pionie.
        int adjustY = Closest(dragged, fixedBoxes, horizontalCentres: false);
        // Lista linii pomocniczych.
        List<AlignmentGuide> guides = [];
        // Dla każdego przeciąganego…
        foreach ((string _, GridRectangle box) in dragged)
        {
            // …prostokąt po poprawce…
            GridRectangle shifted = new(box.X + adjustX, box.Y + adjustY, box.Width, box.Height);
            // …porównujemy z każdym stojącym…
            foreach ((string _, GridRectangle other) in fixedBoxes)
            {
                // …te same środki w poziomie…
                if (Centre2(shifted.X, shifted.Width) == Centre2(other.X, other.Width))
                {
                    // …pionowa linia przez oba elementy.
                    guides.Add(new AlignmentGuide(true, Centre2(other.X, other.Width) / 2d, Math.Min(shifted.Y, other.Y), Math.Max(shifted.Bottom, other.Bottom)));
                }

                // Te same środki w pionie…
                if (Centre2(shifted.Y, shifted.Height) == Centre2(other.Y, other.Height))
                {
                    // …pozioma linia przez oba elementy.
                    guides.Add(new AlignmentGuide(false, Centre2(other.Y, other.Height) / 2d, Math.Min(shifted.X, other.X), Math.Max(shifted.Right, other.Right)));
                }
            }
        }

        // Poprawka i połączone linie.
        return new AlignmentResult(new GridPoint(adjustX, adjustY), Merge(guides));
    }

    // Twice the centre, so that boxes of odd size keep whole numbers.
    private static int Centre2(int start, int length) => checked((2 * start) + length);

    // Prostokąty elementów przeciąganych (include = true) albo stojących (include = false).
    private static IEnumerable<(string Id, GridRectangle Bounds)> Boxes(Diagram diagram, IReadOnlySet<string> moving, bool include, GridPoint offset)
    {
        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …rozgałęzienia i elementy z drugiej grupy pomijamy…
            if (element is BranchElement || moving.Contains(element.Id) != include)
            {
                // …następny.
                continue;
            }

            // Prostokąt elementu…
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            // …przesunięty o offset (checked: błąd przy przepełnieniu).
            yield return (element.Id, new GridRectangle(checked(bounds.X + offset.X), checked(bounds.Y + offset.Y), bounds.Width, bounds.Height));
        }
    }

    // The smallest shift (in whole grid units, at most Reach) that makes some dragged centre equal some fixed centre; 0 if none.
    private static int Closest(
        (string Id, GridRectangle Bounds)[] dragged,
        (string Id, GridRectangle Bounds)[] fixedBoxes,
        bool horizontalCentres)
    {
        // Najlepsza poprawka.
        int best = 0;
        // Czy coś znaleźliśmy.
        bool found = false;
        // Dla każdego przeciąganego…
        foreach ((string _, GridRectangle box) in dragged)
        {
            // …jego podwojony środek (podwojenie unika ułamków)…
            int mine = horizontalCentres ? Centre2(box.X, box.Width) : Centre2(box.Y, box.Height);
            // …dla każdego stojącego…
            foreach ((string _, GridRectangle other) in fixedBoxes)
            {
                // …jego podwojony środek…
                int theirs = horizontalCentres ? Centre2(other.X, other.Width) : Centre2(other.Y, other.Height);
                // …różnica…
                int twice = theirs - mine;
                // …nieparzysta albo za daleko…
                if (twice % 2 != 0 || Math.Abs(twice / 2) > Reach)
                {
                    // …pomijamy.
                    continue;
                }

                // Przesunięcie w kratkach.
                int shift = twice / 2;
                // Pierwsze albo mniejsze niż dotąd…
                if (!found || Math.Abs(shift) < Math.Abs(best))
                {
                    // …zapamiętujemy…
                    best = shift;
                    // …i notujemy, że jest.
                    found = true;
                }
            }
        }

        // Najlepsza poprawka (0, gdy brak).
        return best;
    }

    // One line per position and direction, covering everything that lines up there; in a stable order.
    private static ImmutableArray<AlignmentGuide> Merge(List<AlignmentGuide> guides) =>
    [
        .. guides
            .GroupBy(guide => (guide.Vertical, guide.Position))
            .Select(group => new AlignmentGuide(group.Key.Vertical, group.Key.Position, group.Min(guide => guide.Start), group.Max(guide => guide.End)))
            .OrderBy(guide => guide.Vertical ? 0 : 1)
            .ThenBy(guide => guide.Position),
    ];
}
