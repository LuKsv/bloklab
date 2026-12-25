// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Removes overlapping of elements after a change with the smallest possible moves, keeping the relative arrangement:
/// an element is pushed only as far as needed, away from the element it overlaps, along the axis with the smaller push,
/// and never past it (the left–right and up–down order of the two is kept). Pickoff nodes are points on wires and are
/// not moved. A diagram without overlapping is returned unchanged.
/// </summary>
// Rozsuwanie nachodzących elementów; klasa statyczna.
public static class Tidy
{
    /// <summary>The free space kept between two elements, in grid units.</summary>
    // Odstęp między elementami (w kratkach).
    public const int Gap = 1;

    /// <summary>Returns <paramref name="diagram"/> with the overlapping elements moved apart.</summary>
    // Rozsuwa elementy, aż żadne dwa nie nachodzą.
    public static Diagram Resolve(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wynik.
        Diagram result = diagram;
        // Limit prób.
        int limit = Math.Max(8, 4 * diagram.Elements.Length * diagram.Elements.Length);
        // Powtarzamy…
        for (int round = 0; round < limit; round++)
        {
            // …pierwsza para do rozsunięcia…
            (Element later, GridPoint to)? push = FirstPush(result);
            // …brak…
            if (push is null)
            {
                // …koniec…
                break;
            }

            // …przesuwamy późniejszy.
            result = result.MoveElement(push.Value.later.Id, push.Value.to);
        }

        // Gotowe albo zapasowe przesuwanie w prawo.
        return FirstPush(result) is null ? result : PushRight(result);
    }

    // Fallback when the minimal pushes keep bumping into each other: each element, in order, moves right past the earlier ones.
    // The earlier elements stay where they are, so it always ends.
    private static Diagram PushRight(Diagram diagram)
    {
        // Wynik.
        Diagram result = diagram;
        // Elementy poza rozgałęzieniami.
        Element[] solid = [.. diagram.Elements.Where(element => element is not BranchElement)];
        // Dla każdego od drugiego…
        for (int j = 1; j < solid.Length; j++)
        {
            // …przesunięty…
            bool moved = true;
            // …dopóki się przesuwa…
            while (moved)
            {
                // …jeszcze nie…
                moved = false;
                // …jego prostokąt…
                GridRectangle b = new ElementGeometry(result.Elements.Single(e => e.Id == solid[j].Id)).Bounds;
                // …dla każdego wcześniejszego…
                for (int i = 0; i < j && !moved; i++)
                {
                    // …jego prostokąt…
                    GridRectangle a = new ElementGeometry(result.Elements.Single(e => e.Id == solid[i].Id)).Bounds;
                    // …nachodzą…
                    if (Overlap(a, b))
                    {
                        // …element…
                        Element current = result.Elements.Single(e => e.Id == solid[j].Id);
                        // …w prawo za wcześniejszy…
                        result = result.MoveElement(current.Id, new GridPoint(checked(current.Position.X + a.Right + Gap - b.X), current.Position.Y));
                        // …przesunięty.
                        moved = true;
                    }
                }
            }
        }

        // Wynik.
        return result;
    }

    // The first overlapping pair in element order and where its later element has to go.
    private static (Element Later, GridPoint To)? FirstPush(Diagram diagram)
    {
        // Elementy poza rozgałęzieniami.
        Element[] solid = [.. diagram.Elements.Where(element => element is not BranchElement)];
        // Dla każdego…
        for (int i = 0; i < solid.Length; i++)
        {
            // …prostokąt…
            GridRectangle a = new ElementGeometry(solid[i]).Bounds;
            // …dla każdego późniejszego…
            for (int j = i + 1; j < solid.Length; j++)
            {
                // …prostokąt…
                GridRectangle b = new ElementGeometry(solid[j]).Bounds;
                // …nie nachodzą…
                if (!Overlap(a, b))
                {
                    // …dalej.
                    continue;
                }

                // …o ile w prawo…
                int toRight = a.Right + Gap - b.X;
                // …w lewo…
                int toLeft = b.Right + Gap - a.X;
                // …w dół…
                int toDown = a.Bottom + Gap - b.Y;
                // …w górę…
                int toUp = b.Bottom + Gap - a.Y;
                // Away from the other element: right/down unless B lies clearly left of / above A.
                (int dx, int distanceX) = CenterTwice(b).X < CenterTwice(a).X ? (-1, toLeft) : (1, toRight);
                // …kierunek i odległość w pionie…
                (int dy, int distanceY) = CenterTwice(b).Y < CenterTwice(a).Y ? (-1, toUp) : (1, toDown);
                // …obecne położenie…
                GridPoint at = solid[j].Position;
                // …krótsze przesunięcie…
                GridPoint to = distanceX <= distanceY
                    ? new GridPoint(checked(at.X + (dx * distanceX)), at.Y)
                    : new GridPoint(at.X, checked(at.Y + (dy * distanceY)));
                // …wynik.
                return (solid[j], to);
            }
        }

        // Brak par.
        return null;
    }

    // Czy prostokąty nachodzą (z odstępem).
    private static bool Overlap(GridRectangle a, GridRectangle b) =>
        a.X < b.Right + Gap && b.X < a.Right + Gap && a.Y < b.Bottom + Gap && b.Y < a.Bottom + Gap;

    // Podwojony środek (bez ułamków).
    private static (int X, int Y) CenterTwice(GridRectangle r) => (checked((2 * r.X) + r.Width), checked((2 * r.Y) + r.Height));
}
