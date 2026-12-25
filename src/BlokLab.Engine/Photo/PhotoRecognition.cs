// Biblioteki: niezmienne tablice, wyrażenia regularne i BlokScript.
using System.Collections.Immutable;
using System.Text.RegularExpressions;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// Turns a photo into a diagram: asks the recognizer, cleans and parses the answer, and when the parser finds mistakes asks once more
/// with the parser's messages. A diagram that still does not parse is reported in Polish, with the script left for the user to fix by hand.
/// </summary>
// Rozpoznanie zdjęcia: zapytanie, sprawdzenie zapisu i jedna poprawka, gdy są błędy.
public static partial class PhotoRecognition
{
    /// <summary>The recognised diagram.</summary>
    /// <exception cref="RecognitionException">The recognizer failed, or the answer is not a diagram even after the correction.</exception>
    // Rozpoznaje schemat; przy błędach prosi model o poprawkę.
    public static async Task<RecognizedDiagram> RecognizeAsync(IDiagramRecognizer recognizer, byte[] image, string mediaType, CancellationToken cancellation = default)
    {
        // Rozpoznawanie musi być podane.
        ArgumentNullException.ThrowIfNull(recognizer);
        // Zdjęcie musi być podane.
        ArgumentNullException.ThrowIfNull(image);
        // Typ pliku nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        // Pusty plik.
        if (image.Length == 0)
        {
            // Komunikat dla użytkownika.
            throw new RecognitionException("Plik ze zdjęciem jest pusty. Wybierz inny plik.");
        }

        // Pierwsza odpowiedź bez znaczników.
        string first = Clean(await recognizer.RecognizeAsync(new RecognitionRequest(image, mediaType), cancellation).ConfigureAwait(false));
        // Sprawdzamy zapis.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(first);
        // Poprawny.
        if (parsed.IsSuccess)
        {
            // Gotowy schemat.
            return Build(first, parsed, corrected: false);
        }

        // Lista błędów.
        ImmutableArray<string> problems = [.. parsed.Errors.Select(error => $"wiersz {error.Line}: {error.Message}")];
        // Druga odpowiedź z błędami w prośbie.
        string second = Clean(await recognizer.RecognizeAsync(new RecognitionRequest(image, mediaType, first, problems), cancellation).ConfigureAwait(false));
        // Sprawdzamy ponownie.
        BlokScriptParseResult again = BlokScriptParser.ParseWithDiagnostics(second);
        // Poprawny.
        if (again.IsSuccess)
        {
            // Gotowy schemat po poprawce.
            return Build(second, again, corrected: true);
        }

        // Dwa razy błędny: komunikat z błędami.
        throw new RecognitionException("Nie udało się odczytać schematu ze zdjęcia: " + string.Join("; ", again.Errors.Take(3).Select(error => $"wiersz {error.Line}: {error.Message}")) + ". Spróbuj ze wyraźniejszym zdjęciem samego schematu albo wpisz schemat ręcznie.");
    }

    /// <summary>Removes code fences and any text before the first BlokScript line; the result has <c>\n</c> line ends.</summary>
    // Usuwa znaczniki ``` z odpowiedzi.
    public static string Clean(string answer)
    {
        // Odpowiedź musi być podana.
        ArgumentNullException.ThrowIfNull(answer);
        // Jednolite końce linii.
        string text = answer.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        // Szukamy bloku kodu.
        Match fence = FencePattern().Match(text);
        // Jest blok kodu.
        if (fence.Success)
        {
            // Bierzemy jego treść.
            text = fence.Groups[1].Value.Trim();
        }

        // Tekst z nową linią na końcu.
        return text + "\n";
    }

    /// <summary>The <c># niepewne:</c> comments of a script.</summary>
    // Znajduje miejsca oznaczone jako niepewne.
    public static ImmutableArray<UncertainPlace> FindUncertain(string script)
    {
        // Zapis musi być podany.
        ArgumentNullException.ThrowIfNull(script);
        // Lista miejsc.
        ImmutableArray<UncertainPlace>.Builder places = ImmutableArray.CreateBuilder<UncertainPlace>();
        // Linie zapisu.
        string[] lines = script.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        // Każda linia.
        for (int index = 0; index < lines.Length; index++)
        {
            // Linia bez spacji.
            string line = lines[index].Trim();
            // Bez znacznika: pomijamy.
            if (!line.StartsWith(DiagramPrompt.UncertainMarker, StringComparison.OrdinalIgnoreCase))
            {
                // Dalej.
                continue;
            }

            // Tekst po znaczniku.
            string text = line[DiagramPrompt.UncertainMarker.Length..].Trim();
            // Nazwa elementu na początku.
            Match name = ElementPattern().Match(text);
            // Miejsce z numerem linii i nazwą.
            places.Add(new UncertainPlace(index + 1, text, name.Success ? name.Groups[1].Value : null));
        }

        // Miejsca.
        return places.ToImmutable();
    }

    // Wynik rozpoznania.
    private static RecognizedDiagram Build(string script, BlokScriptParseResult parsed, bool corrected) =>
        new(script, parsed.Diagram!, FindUncertain(script), corrected);

    // Wzorzec bloku kodu.
    [GeneratedRegex(@"```[A-Za-z]*\n(.*?)\n```", RegexOptions.Singleline)]
    private static partial Regex FencePattern();

    // Wzorzec nazwy elementu z dwukropkiem.
    [GeneratedRegex(@"^([A-Za-zͰ-Ͽ][A-Za-z0-9Ͱ-Ͽ]*(?:_[A-Za-z0-9]+)?)\s*:")]
    private static partial Regex ElementPattern();
}
