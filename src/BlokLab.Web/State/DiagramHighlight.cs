using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Web.State;

/// <summary>Elements and wires drawn with one highlight style.</summary>
/// <param name="ElementIds">Highlighted element ids.</param>
/// <param name="WireIds">Highlighted wire ids.</param>
/// <param name="Style">How they are drawn.</param>
public sealed record DiagramHighlight(ImmutableHashSet<string> ElementIds, ImmutableHashSet<string> WireIds, HighlightStyle Style)
{
    /// <summary>
    /// Highlights the elements of a solution reference and the wires between consecutive ones.
    /// References list a path or a loop in signal order; for a loop the wire from the last element back to the first is included too.
    /// </summary>
    /// <param name="diagram">Diagram the ids belong to.</param>
    /// <param name="elementIds">Referenced element ids in signal order.</param>
    /// <param name="style">Highlight style.</param>
    public static DiagramHighlight ForReference(Diagram diagram, IReadOnlyList<string> elementIds, HighlightStyle style = HighlightStyle.Path)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(elementIds);
        HashSet<(string From, string To)> links = [];
        for (int index = 0; index + 1 < elementIds.Count; index++)
        {
            links.Add((elementIds[index], elementIds[index + 1]));
        }

        if (elementIds.Count > 2)
        {
            links.Add((elementIds[^1], elementIds[0]));
        }

        ImmutableHashSet<string> wires = [.. diagram.Wires
            .Where(wire => links.Contains((wire.From.ElementId, wire.To.ElementId)))
            .Select(wire => wire.Id)];
        ImmutableHashSet<string> elements = [.. elementIds.Where(id => diagram.Elements.Any(element => element.Id == id))];
        return new DiagramHighlight(elements, wires, style);
    }

    /// <summary>CSS class of a highlight style, such as <c>hl-path</c>.</summary>
    public static string CssClass(HighlightStyle style) => style switch
    {
        HighlightStyle.New => "hl-new",
        HighlightStyle.Replaced => "hl-replaced",
        HighlightStyle.Affected => "hl-affected",
        _ => "hl-path",
    };
}
