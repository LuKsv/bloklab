namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Removes overlapping of elements after a change with the smallest possible moves, keeping the relative arrangement:
/// an element is pushed only as far as needed, away from the element it overlaps, along the axis with the smaller push,
/// and never past it (the left–right and up–down order of the two is kept). Pickoff nodes are points on wires and are
/// not moved. A diagram without overlapping is returned unchanged.
/// </summary>
public static class Tidy
{
    /// <summary>The free space kept between two elements, in grid units.</summary>
    public const int Gap = 1;

    /// <summary>Returns <paramref name="diagram"/> with the overlapping elements moved apart.</summary>
    public static Diagram Resolve(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        Diagram result = diagram;
        int limit = Math.Max(8, 4 * diagram.Elements.Length * diagram.Elements.Length);
        for (int round = 0; round < limit; round++)
        {
            (Element later, GridPoint to)? push = FirstPush(result);
            if (push is null)
            {
                break;
            }

            result = result.MoveElement(push.Value.later.Id, push.Value.to);
        }

        return FirstPush(result) is null ? result : PushRight(result);
    }

    // Fallback when the minimal pushes keep bumping into each other: each element, in order, moves right past the earlier ones.
    // The earlier elements stay where they are, so it always ends.
    private static Diagram PushRight(Diagram diagram)
    {
        Diagram result = diagram;
        Element[] solid = [.. diagram.Elements.Where(element => element is not BranchElement)];
        for (int j = 1; j < solid.Length; j++)
        {
            bool moved = true;
            while (moved)
            {
                moved = false;
                GridRectangle b = new ElementGeometry(result.Elements.Single(e => e.Id == solid[j].Id)).Bounds;
                for (int i = 0; i < j && !moved; i++)
                {
                    GridRectangle a = new ElementGeometry(result.Elements.Single(e => e.Id == solid[i].Id)).Bounds;
                    if (Overlap(a, b))
                    {
                        Element current = result.Elements.Single(e => e.Id == solid[j].Id);
                        result = result.MoveElement(current.Id, new GridPoint(checked(current.Position.X + a.Right + Gap - b.X), current.Position.Y));
                        moved = true;
                    }
                }
            }
        }

        return result;
    }

    // The first overlapping pair in element order and where its later element has to go.
    private static (Element Later, GridPoint To)? FirstPush(Diagram diagram)
    {
        Element[] solid = [.. diagram.Elements.Where(element => element is not BranchElement)];
        for (int i = 0; i < solid.Length; i++)
        {
            GridRectangle a = new ElementGeometry(solid[i]).Bounds;
            for (int j = i + 1; j < solid.Length; j++)
            {
                GridRectangle b = new ElementGeometry(solid[j]).Bounds;
                if (!Overlap(a, b))
                {
                    continue;
                }

                int toRight = a.Right + Gap - b.X;
                int toLeft = b.Right + Gap - a.X;
                int toDown = a.Bottom + Gap - b.Y;
                int toUp = b.Bottom + Gap - a.Y;
                // Away from the other element: right/down unless B lies clearly left of / above A.
                (int dx, int distanceX) = CenterTwice(b).X < CenterTwice(a).X ? (-1, toLeft) : (1, toRight);
                (int dy, int distanceY) = CenterTwice(b).Y < CenterTwice(a).Y ? (-1, toUp) : (1, toDown);
                GridPoint at = solid[j].Position;
                GridPoint to = distanceX <= distanceY
                    ? new GridPoint(checked(at.X + (dx * distanceX)), at.Y)
                    : new GridPoint(at.X, checked(at.Y + (dy * distanceY)));
                return (solid[j], to);
            }
        }

        return null;
    }

    private static bool Overlap(GridRectangle a, GridRectangle b) =>
        a.X < b.Right + Gap && b.X < a.Right + Gap && a.Y < b.Bottom + Gap && b.Y < a.Bottom + Gap;

    private static (int X, int Y) CenterTwice(GridRectangle r) => (checked((2 * r.X) + r.Width), checked((2 * r.Y) + r.Height));
}
