// Biblioteka schematów z silnika.
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Keeps the drawing and its BlokScript text in step (text view, EDI-023).</summary>
// Synchronizacja schematu z tekstem BlokScript.
public static class ScriptSync
{
    /// <summary>The text shown for a drawing: canonical BlokScript without position lines.</summary>
    // Schemat jako tekst.
    public static string ToText(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Pusty schemat bez tytułu to pusty tekst, inaczej zapis BlokScript.
        return diagram.Elements.IsEmpty && string.IsNullOrWhiteSpace(diagram.Title)
            ? ""
            : BlokScriptPrinter.Print(diagram, includePositions: false);
    }

    /// <summary>
    /// Reads the text into a diagram. Elements with the same name and kind as in <paramref name="current"/> keep their
    /// place, orientation and (with the same number of inputs) sum input sides; new elements are placed by the
    /// auto-layout, shifted to line up with the elements that stayed.
    /// </summary>
    // Tekst jako schemat; elementy o tych samych nazwach zostają w starych miejscach.
    public static ScriptSyncResult FromText(Diagram current, string text)
    {
        // Bieżący schemat nie może być null.
        ArgumentNullException.ThrowIfNull(current);
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Czytamy tekst.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(text);
        // Błędy…
        if (parsed.Diagram is not Diagram diagram)
        {
            // …wynik z błędami.
            return new ScriptSyncResult(null, parsed.Errors);
        }

        // Układ automatyczny.
        Diagram arranged = AutoLayout.Arrange(diagram);
        // Elementy, które już były.
        Dictionary<string, Element> kept = new(StringComparer.Ordinal);
        // Dla każdego elementu…
        foreach (Element element in arranged.Elements)
        {
            // …ten sam typ i nazwa w starym schemacie…
            if (current.FindByName(element.Name) is Element previous && previous.GetType() == element.GetType())
            {
                // …zapamiętujemy stary.
                kept[element.Name] = previous;
            }
        }

        // Nic nie zostało…
        if (kept.Count == 0)
        {
            // …nowy układ.
            return new ScriptSyncResult(arranged, []);
        }

        // Average shift between the auto-layout and the user's drawing, for the elements that stay.
        int shiftX = (int)Math.Round(kept.Values.Average(previous => previous.Position.X - arranged.FindByName(previous.Name)!.Position.X));
        // Średnie przesunięcie w pionie między starym a nowym układem.
        int shiftY = (int)Math.Round(kept.Values.Average(previous => previous.Position.Y - arranged.FindByName(previous.Name)!.Position.Y));
        // Zaczynamy od nowego układu.
        Diagram result = arranged;
        // Dla każdego elementu…
        foreach (Element element in arranged.Elements)
        {
            // …stary element zachowuje miejsce, nowy przesuwamy…
            Element placed = kept.TryGetValue(element.Name, out Element? previous)
                ? Keep(element, previous)
                : element with { Position = new GridPoint(element.Position.X + shiftX, element.Position.Y + shiftY) };
            // …podmieniamy.
            result = result.ReplaceElement(placed);
        }

        // Wynik.
        return new ScriptSyncResult(result, []);
    }

    // Nowy element ze starym położeniem i orientacją.
    private static Element Keep(Element element, Element previous) => (element, previous) switch
    {
        // Blok.
        (BlockElement block, BlockElement old) => block with { Position = old.Position, Orientation = old.Orientation },
        // Sumator…
        (SumElement sum, SumElement old) => sum with
        {
            // …położenie…
            Position = old.Position,
            // …orientacja…
            Orientation = old.Orientation,
            // …strony wejść, gdy liczba ta sama.
            Inputs = sum.Inputs.Length == old.Inputs.Length
                ? [.. sum.Inputs.Select((input, index) => input with { Side = old.Inputs[index].Side })]
                : sum.Inputs,
        },
        // Inne: tylko położenie.
        _ => element with { Position = previous.Position },
    };
}
