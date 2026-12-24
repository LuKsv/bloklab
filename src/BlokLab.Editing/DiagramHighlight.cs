// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Elements and wires drawn with one highlight style.</summary>
/// <param name="ElementIds">Highlighted element ids.</param>
/// <param name="WireIds">Highlighted wire ids.</param>
/// <param name="Style">How they are drawn.</param>
// Rekord: wyróżnienie na schemacie (elementy, przewody, styl).
public sealed record DiagramHighlight(ImmutableHashSet<string> ElementIds, ImmutableHashSet<string> WireIds, HighlightStyle Style)
{
    /// <summary>
    /// Highlights the elements of a solution reference and the wires between consecutive ones.
    /// References list a path or a loop in signal order; for a loop the wire from the last element back to the first is included too.
    /// </summary>
    /// <param name="diagram">Diagram the ids belong to.</param>
    /// <param name="elementIds">Referenced element ids in signal order.</param>
    /// <param name="style">Highlight style.</param>
    // Wyróżnienie ścieżki albo pętli z listy elementów.
    public static DiagramHighlight ForReference(Diagram diagram, IReadOnlyList<string> elementIds, HighlightStyle style = HighlightStyle.Path)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(elementIds);
        // Pary sąsiednich elementów.
        HashSet<(string From, string To)> links = [];
        // Dla każdej pary sąsiadów…
        for (int index = 0; index + 1 < elementIds.Count; index++)
        {
            // …dodajemy połączenie.
            links.Add((elementIds[index], elementIds[index + 1]));
        }

        // Więcej niż dwa elementy (pętla)…
        if (elementIds.Count > 2)
        {
            // …zamykamy pętlę: ostatni → pierwszy.
            links.Add((elementIds[^1], elementIds[0]));
        }

        // Przewody łączące te pary.
        ImmutableHashSet<string> wires = [.. diagram.Wires
            .Where(wire => links.Contains((wire.From.ElementId, wire.To.ElementId)))
            .Select(wire => wire.Id)];
        // Elementy, które są na schemacie.
        ImmutableHashSet<string> elements = [.. elementIds.Where(id => diagram.Elements.Any(element => element.Id == id))];
        // Wyróżnienie.
        return new DiagramHighlight(elements, wires, style);
    }

    /// <summary>CSS class of a highlight style, such as <c>hl-path</c>.</summary>
    // Klasa CSS dla stylu.
    public static string CssClass(HighlightStyle style) => style switch
    {
        // Nowe.
        HighlightStyle.New => "hl-new",
        // Zastąpione.
        HighlightStyle.Replaced => "hl-replaced",
        // Dotknięte zmianą.
        HighlightStyle.Affected => "hl-affected",
        // Ścieżka.
        _ => "hl-path",
    };
}
