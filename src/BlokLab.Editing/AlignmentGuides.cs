using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Editing;

/// <summary>
/// The guides for dragging (EDI-031): when the centre of a dragged element comes within <see cref="Reach"/> grid units of
/// the centre of another element, horizontally or vertically, it is pulled into line and a guide line is shown.
/// Pure logic; the canvases only apply the adjustment and draw the lines.
/// </summary>
public static class AlignmentGuides
{
    /// <summary>How close, in grid units, centres must come to be pulled into line.</summary>
    public const int Reach = 1;

    /// <summary>
    /// Looks for alignments of the <paramref name="moving"/> elements, imagined shifted by <paramref name="offset"/>
    /// from where they are in <paramref name="diagram"/>, with the elements that stay.
    /// </summary>
    /// <param name="diagram">The diagram with the dragged elements at the place where the drag started.</param>
    /// <param name="moving">Ids of the dragged elements.</param>
    /// <param name="offset">How far the pointer has taken them from there, in grid units.</param>
    public static AlignmentResult Find(Diagram diagram, IReadOnlySet<string> moving, GridPoint offset)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(moving);
        (string Id, GridRectangle Bounds)[] dragged = [.. Boxes(diagram, moving, include: true, offset)];
        (string Id, GridRectangle Bounds)[] fixedBoxes = [.. Boxes(diagram, moving, include: false, default)];
        if (dragged.Length == 0 || fixedBoxes.Length == 0)
        {
            return AlignmentResult.None;
        }

        int adjustX = Closest(dragged, fixedBoxes, horizontalCentres: true);
        int adjustY = Closest(dragged, fixedBoxes, horizontalCentres: false);
        List<AlignmentGuide> guides = [];
        foreach ((string _, GridRectangle box) in dragged)
        {
            GridRectangle shifted = new(box.X + adjustX, box.Y + adjustY, box.Width, box.Height);
            foreach ((string _, GridRectangle other) in fixedBoxes)
            {
                if (Centre2(shifted.X, shifted.Width) == Centre2(other.X, other.Width))
                {
                    guides.Add(new AlignmentGuide(true, Centre2(other.X, other.Width) / 2d, Math.Min(shifted.Y, other.Y), Math.Max(shifted.Bottom, other.Bottom)));
                }

                if (Centre2(shifted.Y, shifted.Height) == Centre2(other.Y, other.Height))
                {
                    guides.Add(new AlignmentGuide(false, Centre2(other.Y, other.Height) / 2d, Math.Min(shifted.X, other.X), Math.Max(shifted.Right, other.Right)));
                }
            }
        }

        return new AlignmentResult(new GridPoint(adjustX, adjustY), Merge(guides));
    }

    // Twice the centre, so that boxes of odd size keep whole numbers.
    private static int Centre2(int start, int length) => checked((2 * start) + length);

    private static IEnumerable<(string Id, GridRectangle Bounds)> Boxes(Diagram diagram, IReadOnlySet<string> moving, bool include, GridPoint offset)
    {
        foreach (Element element in diagram.Elements)
        {
            if (element is BranchElement || moving.Contains(element.Id) != include)
            {
                continue;
            }

            GridRectangle bounds = new ElementGeometry(element).Bounds;
            yield return (element.Id, new GridRectangle(checked(bounds.X + offset.X), checked(bounds.Y + offset.Y), bounds.Width, bounds.Height));
        }
    }

    // The smallest shift (in whole grid units, at most Reach) that makes some dragged centre equal some fixed centre; 0 if none.
    private static int Closest(
        (string Id, GridRectangle Bounds)[] dragged,
        (string Id, GridRectangle Bounds)[] fixedBoxes,
        bool horizontalCentres)
    {
        int best = 0;
        bool found = false;
        foreach ((string _, GridRectangle box) in dragged)
        {
            int mine = horizontalCentres ? Centre2(box.X, box.Width) : Centre2(box.Y, box.Height);
            foreach ((string _, GridRectangle other) in fixedBoxes)
            {
                int theirs = horizontalCentres ? Centre2(other.X, other.Width) : Centre2(other.Y, other.Height);
                int twice = theirs - mine;
                if (twice % 2 != 0 || Math.Abs(twice / 2) > Reach)
                {
                    continue;
                }

                int shift = twice / 2;
                if (!found || Math.Abs(shift) < Math.Abs(best))
                {
                    best = shift;
                    found = true;
                }
            }
        }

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
