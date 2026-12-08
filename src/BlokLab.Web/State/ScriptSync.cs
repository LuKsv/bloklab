using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Web.State;

/// <summary>Keeps the drawing and its BlokScript text in step (text view, EDI-023).</summary>
public static class ScriptSync
{
    /// <summary>The text shown for a drawing: canonical BlokScript without position lines.</summary>
    public static string ToText(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return diagram.Elements.IsEmpty && string.IsNullOrWhiteSpace(diagram.Title)
            ? ""
            : BlokScriptPrinter.Print(diagram, includePositions: false);
    }

    /// <summary>
    /// Reads the text into a diagram. Elements with the same name and kind as in <paramref name="current"/> keep their
    /// place, orientation and (with the same number of inputs) sum input sides; new elements are placed by the
    /// auto-layout, shifted to line up with the elements that stayed.
    /// </summary>
    public static ScriptSyncResult FromText(Diagram current, string text)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(text);
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(text);
        if (parsed.Diagram is not Diagram diagram)
        {
            return new ScriptSyncResult(null, parsed.Errors);
        }

        Diagram arranged = AutoLayout.Arrange(diagram);
        Dictionary<string, Element> kept = new(StringComparer.Ordinal);
        foreach (Element element in arranged.Elements)
        {
            if (current.FindByName(element.Name) is Element previous && previous.GetType() == element.GetType())
            {
                kept[element.Name] = previous;
            }
        }

        if (kept.Count == 0)
        {
            return new ScriptSyncResult(arranged, []);
        }

        // Average shift between the auto-layout and the user's drawing, for the elements that stay.
        int shiftX = (int)Math.Round(kept.Values.Average(previous => previous.Position.X - arranged.FindByName(previous.Name)!.Position.X));
        int shiftY = (int)Math.Round(kept.Values.Average(previous => previous.Position.Y - arranged.FindByName(previous.Name)!.Position.Y));
        Diagram result = arranged;
        foreach (Element element in arranged.Elements)
        {
            Element placed = kept.TryGetValue(element.Name, out Element? previous)
                ? Keep(element, previous)
                : element with { Position = new GridPoint(element.Position.X + shiftX, element.Position.Y + shiftY) };
            result = result.ReplaceElement(placed);
        }

        return new ScriptSyncResult(result, []);
    }

    private static Element Keep(Element element, Element previous) => (element, previous) switch
    {
        (BlockElement block, BlockElement old) => block with { Position = old.Position, Orientation = old.Orientation },
        (SumElement sum, SumElement old) => sum with
        {
            Position = old.Position,
            Orientation = old.Orientation,
            Inputs = sum.Inputs.Length == old.Inputs.Length
                ? [.. sum.Inputs.Select((input, index) => input with { Side = old.Inputs[index].Side })]
                : sum.Inputs,
        },
        _ => element with { Position = previous.Position },
    };
}
