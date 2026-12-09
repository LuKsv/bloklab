namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Where the elements created by a transformation go (docs/ARCHITECTURE.md §6): the user keeps seeing their own diagram
/// changing step by step. Each rule only says where; <see cref="Tidy"/> then removes any overlapping.
/// </summary>
public static class ResultPlacement
{
    /// <summary>The position of the first of the replaced elements, in the order given (a merged block takes its place).</summary>
    public static GridPoint ReplacementPosition(Diagram diagram, IReadOnlyList<string> replacedIds)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(replacedIds);
        if (replacedIds.Count == 0)
        {
            throw new ArgumentException("Nothing was replaced.", nameof(replacedIds));
        }

        return Find(diagram, replacedIds[0]).Position;
    }

    /// <summary>The middle of the stretch between a pickoff node and the element its branch leads to (a compensating block goes there).</summary>
    public static GridPoint CompensatorPosition(Diagram diagram, string branchId, string targetId)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        GridPoint from = Find(diagram, branchId).Position;
        GridPoint to = Find(diagram, targetId).Position;
        return new GridPoint(Middle(from.X, to.X), Middle(from.Y, to.Y));
    }

    /// <summary>The position of a summing junction moved next to a block: just before it, centred on its height.</summary>
    public static GridPoint SumBeforeBlock(Diagram diagram, string blockId)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        GridRectangle block = new ElementGeometry(Find(diagram, blockId)).Bounds;
        GridRectangle sum = new ElementGeometry(new SumElement("s", "s", default, System.Collections.Immutable.ImmutableArray<SumInput>.Empty, Orientation.Right)).Bounds;
        return new GridPoint(block.X - sum.Width - Tidy.Gap, block.Y + ((block.Height - sum.Height) / 2));
    }

    /// <summary>The position of a summing junction moved next to a block: just after it, centred on its height.</summary>
    public static GridPoint SumAfterBlock(Diagram diagram, string blockId)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        GridRectangle block = new ElementGeometry(Find(diagram, blockId)).Bounds;
        GridRectangle sum = new ElementGeometry(new SumElement("s", "s", default, System.Collections.Immutable.ImmutableArray<SumInput>.Empty, Orientation.Right)).Bounds;
        return new GridPoint(block.Right + Tidy.Gap, block.Y + ((block.Height - sum.Height) / 2));
    }

    /// <summary>Puts the element at the position and removes any overlapping with <see cref="Tidy"/>.</summary>
    public static Diagram Place(Diagram diagram, Element element, GridPoint position)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(element);
        Diagram placed = diagram.Elements.Any(e => e.Id == element.Id)
            ? diagram.MoveElement(element.Id, position)
            : diagram.AddElement(element with { Position = position });
        return Tidy.Resolve(placed);
    }

    private static Element Find(Diagram diagram, string id) =>
        diagram.Elements.FirstOrDefault(e => e.Id == id) ?? throw new ArgumentException($"No element {id}.", nameof(id));

    private static int Middle(int a, int b) => (int)(((long)a + b) / 2);
}
