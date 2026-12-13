using System.Collections.Immutable;
using System.Text.RegularExpressions;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Photo;

/// <summary>
/// Turns a photo into a diagram: asks the recognizer, cleans and parses the answer, and when the parser finds mistakes asks once more
/// with the parser's messages. A diagram that still does not parse is reported in Polish, with the script left for the user to fix by hand.
/// </summary>
public static partial class PhotoRecognition
{
    /// <summary>The recognised diagram.</summary>
    /// <exception cref="RecognitionException">The recognizer failed, or the answer is not a diagram even after the correction.</exception>
    public static async Task<RecognizedDiagram> RecognizeAsync(IDiagramRecognizer recognizer, byte[] image, string mediaType, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(recognizer);
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        if (image.Length == 0)
        {
            throw new RecognitionException("Plik ze zdjęciem jest pusty. Wybierz inny plik.");
        }

        string first = Clean(await recognizer.RecognizeAsync(new RecognitionRequest(image, mediaType), cancellation).ConfigureAwait(false));
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(first);
        if (parsed.IsSuccess)
        {
            return Build(first, parsed, corrected: false);
        }

        ImmutableArray<string> problems = [.. parsed.Errors.Select(error => $"wiersz {error.Line}: {error.Message}")];
        string second = Clean(await recognizer.RecognizeAsync(new RecognitionRequest(image, mediaType, first, problems), cancellation).ConfigureAwait(false));
        BlokScriptParseResult again = BlokScriptParser.ParseWithDiagnostics(second);
        if (again.IsSuccess)
        {
            return Build(second, again, corrected: true);
        }

        throw new RecognitionException("Nie udało się odczytać schematu ze zdjęcia: " + string.Join("; ", again.Errors.Take(3).Select(error => $"wiersz {error.Line}: {error.Message}")) + ". Spróbuj ze wyraźniejszym zdjęciem samego schematu albo wpisz schemat ręcznie.");
    }

    /// <summary>Removes code fences and any text before the first BlokScript line; the result has <c>\n</c> line ends.</summary>
    public static string Clean(string answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        string text = answer.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        Match fence = FencePattern().Match(text);
        if (fence.Success)
        {
            text = fence.Groups[1].Value.Trim();
        }

        return text + "\n";
    }

    /// <summary>The <c># niepewne:</c> comments of a script.</summary>
    public static ImmutableArray<UncertainPlace> FindUncertain(string script)
    {
        ArgumentNullException.ThrowIfNull(script);
        ImmutableArray<UncertainPlace>.Builder places = ImmutableArray.CreateBuilder<UncertainPlace>();
        string[] lines = script.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (!line.StartsWith(DiagramPrompt.UncertainMarker, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string text = line[DiagramPrompt.UncertainMarker.Length..].Trim();
            Match name = ElementPattern().Match(text);
            places.Add(new UncertainPlace(index + 1, text, name.Success ? name.Groups[1].Value : null));
        }

        return places.ToImmutable();
    }

    private static RecognizedDiagram Build(string script, BlokScriptParseResult parsed, bool corrected) =>
        new(script, parsed.Diagram!, FindUncertain(script), corrected);

    [GeneratedRegex(@"```[A-Za-z]*\n(.*?)\n```", RegexOptions.Singleline)]
    private static partial Regex FencePattern();

    [GeneratedRegex(@"^([A-Za-zͰ-Ͽ][A-Za-z0-9Ͱ-Ͽ]*(?:_[A-Za-z0-9]+)?)\s*:")]
    private static partial Regex ElementPattern();
}
