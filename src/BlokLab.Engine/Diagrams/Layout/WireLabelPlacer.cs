using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Places the label of a wire (a signal name such as <c>E</c> or <c>X1</c>) on the longest horizontal segment of its
/// route: in the middle of the segment, above it, or below it when above is taken, or moved along the segment, so that
/// the text never covers an element (LAY-010).
/// </summary>
public static class WireLabelPlacer
{
    /// <summary>The width of a label in grid units: one unit per character, at least two.</summary>
    public static int LabelWidth(string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        return Math.Max(2, label.Length);
    }

    /// <summary>The place of the wire's label, or null when the wire has no label or no horizontal segment has room for it.</summary>
    /// <param name="diagram">The diagram the wire belongs to (its elements must not be covered).</param>
    /// <param name="wire">The wire with a <see cref="Wire.Label"/>.</param>
    /// <param name="route">The route of the wire (see <see cref="WireRouter.Route"/>).</param>
    public static WireLabelPlacement? Place(Diagram diagram, Wire wire, ImmutableArray<GridPoint> route)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(wire);
        if (string.IsNullOrEmpty(wire.Label) || route.IsDefaultOrEmpty)
        {
            return null;
        }

        int width = LabelWidth(wire.Label);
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
        foreach ((GridPoint from, GridPoint to) in segments)
        {
            int left = Math.Min(from.X, to.X);
            int right = Math.Max(from.X, to.X);
            int middle = left + ((right - left) / 2);
            for (int offset = 0; offset <= right - left; offset++)
            {
                foreach (int shift in offset == 0 ? [0] : (ReadOnlySpan<int>)[-offset, offset])
                {
                    int centerX = middle + shift;
                    int boxLeft = centerX - (width / 2);
                    if (boxLeft < left || boxLeft + width > right)
                    {
                        continue;
                    }

                    foreach (bool above in (ReadOnlySpan<bool>)[true, false])
                    {
                        GridRectangle box = new(boxLeft, above ? from.Y - 1 : from.Y, width, 1);
                        if (!obstacles.Any(obstacle => Overlaps(box, obstacle)))
                        {
                            return new WireLabelPlacement(box, above, new GridPoint(centerX, from.Y));
                        }
                    }
                }
            }
        }

        return null;
    }

    private static bool Overlaps(GridRectangle a, GridRectangle b) =>
        a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
}
