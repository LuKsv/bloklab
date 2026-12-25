// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Where the elements created by a transformation go (docs/ARCHITECTURE.md §6): the user keeps seeing their own diagram
/// changing step by step. Each rule only says where; <see cref="Tidy"/> then removes any overlapping.
/// </summary>
// Miejsca nowych elementów po przekształceniu; klasa statyczna.
public static class ResultPlacement
{
    /// <summary>The position of the first of the replaced elements, in the order given (a merged block takes its place).</summary>
    // Miejsce elementu zastępczego: tam, gdzie pierwszy zastąpiony.
    public static GridPoint ReplacementPosition(Diagram diagram, IReadOnlyList<string> replacedIds)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(replacedIds);
        // Pusta lista…
        if (replacedIds.Count == 0)
        {
            // …błąd programu.
            throw new ArgumentException("Nothing was replaced.", nameof(replacedIds));
        }

        // Położenie pierwszego.
        return Find(diagram, replacedIds[0]).Position;
    }

    /// <summary>The middle of the stretch between a pickoff node and the element its branch leads to (a compensating block goes there).</summary>
    // Miejsce bloku kompensującego: w połowie między rozgałęzieniem a celem.
    public static GridPoint CompensatorPosition(Diagram diagram, string branchId, string targetId)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Skąd.
        GridPoint from = Find(diagram, branchId).Position;
        // Dokąd.
        GridPoint to = Find(diagram, targetId).Position;
        // Środek.
        return new GridPoint(Middle(from.X, to.X), Middle(from.Y, to.Y));
    }

    /// <summary>The position of a summing junction moved next to a block: just before it, centred on its height.</summary>
    // Miejsce sumatora przed blokiem.
    public static GridPoint SumBeforeBlock(Diagram diagram, string blockId)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Prostokąt bloku.
        GridRectangle block = new ElementGeometry(Find(diagram, blockId)).Bounds;
        // Rozmiar sumatora.
        GridRectangle sum = new ElementGeometry(new SumElement("s", "s", default, System.Collections.Immutable.ImmutableArray<SumInput>.Empty, Orientation.Right)).Bounds;
        // Na lewo od bloku, na środku wysokości.
        return new GridPoint(block.X - sum.Width - Tidy.Gap, block.Y + ((block.Height - sum.Height) / 2));
    }

    /// <summary>The position of a summing junction moved next to a block: just after it, centred on its height.</summary>
    // Miejsce sumatora za blokiem.
    public static GridPoint SumAfterBlock(Diagram diagram, string blockId)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Prostokąt bloku.
        GridRectangle block = new ElementGeometry(Find(diagram, blockId)).Bounds;
        // Rozmiar sumatora.
        GridRectangle sum = new ElementGeometry(new SumElement("s", "s", default, System.Collections.Immutable.ImmutableArray<SumInput>.Empty, Orientation.Right)).Bounds;
        // Na prawo od bloku, na środku wysokości.
        return new GridPoint(block.Right + Tidy.Gap, block.Y + ((block.Height - sum.Height) / 2));
    }

    /// <summary>Puts the element at the position and removes any overlapping with <see cref="Tidy"/>.</summary>
    // Stawia element (nowy albo przesuwa istniejący) i rozsuwa nachodzące.
    public static Diagram Place(Diagram diagram, Element element, GridPoint position)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Element nie może być null.
        ArgumentNullException.ThrowIfNull(element);
        // Przesuwamy albo dodajemy.
        Diagram placed = diagram.Elements.Any(e => e.Id == element.Id)
            ? diagram.MoveElement(element.Id, position)
            : diagram.AddElement(element with { Position = position });
        // Z dala od rozgałęzień, potem rozsuwanie.
        return Tidy.Resolve(OffBranchPoints(placed, element.Id));
    }

    // A pickoff node is a point on a wire: a new element must not lie over one, so it is moved aside by the smaller push.
    private static Diagram OffBranchPoints(Diagram diagram, string id)
    {
        // Wynik.
        Diagram result = diagram;
        // Najwyżej 8 prób…
        for (int round = 0; round < 8; round++)
        {
            // …postawiony element…
            Element? placed = result.Elements.FirstOrDefault(e => e.Id == id) ?? result.Elements[^1];
            // …jego prostokąt…
            GridRectangle box = new ElementGeometry(placed).Bounds;
            // …rozgałęzienie pod nim…
            Element? branch = result.Elements.FirstOrDefault(e => e is BranchElement
                && e.Position.X >= box.X - Tidy.Gap + 1 && e.Position.X <= box.Right + Tidy.Gap - 1
                && e.Position.Y >= box.Y - Tidy.Gap + 1 && e.Position.Y <= box.Bottom + Tidy.Gap - 1);
            // …brak albo to samo rozgałęzienie…
            if (branch is null || placed is BranchElement)
            {
                // …koniec.
                break;
            }

            // …przesunięcie w lewo…
            int left = box.Right + Tidy.Gap - branch.Position.X;
            // …w prawo…
            int right = branch.Position.X + Tidy.Gap - box.X;
            // …mniejsze…
            int dx = left <= right ? -left : right;
            // …przesuwamy.
            result = result.MoveElement(placed.Id, new GridPoint(checked(placed.Position.X + dx), placed.Position.Y));
        }

        // Wynik.
        return result;
    }

    // Element o id albo błąd.
    private static Element Find(Diagram diagram, string id) =>
        diagram.Elements.FirstOrDefault(e => e.Id == id) ?? throw new ArgumentException($"No element {id}.", nameof(id));

    // Środek dwóch liczb (bez przepełnienia).
    private static int Middle(int a, int b) => (int)(((long)a + b) / 2);
}
