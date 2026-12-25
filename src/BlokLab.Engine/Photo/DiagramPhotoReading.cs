// Biblioteki: niezmienne tablice i BlokScript.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>Reading a block diagram from a photo: the answer is BlokScript (<see cref="DiagramPrompt"/>), the result a <see cref="RecognizedDiagram"/>.</summary>
// Odczyt schematu blokowego ze zdjęcia.
public sealed class DiagramPhotoReading : PhotoReading
{
    /// <summary>The only instance (the class has no state).</summary>
    // Jedyny egzemplarz.
    public static DiagramPhotoReading Instance { get; } = new();

    // Konstruktor prywatny: korzystamy z Instance.
    private DiagramPhotoReading()
    {
    }

    /// <inheritdoc/>
    // Polecenie schematów blokowych (domyślne).
    public override string? Prompt => null;

    /// <inheritdoc/>
    // Zapis schematu.
    public override string ScriptName => "BlokScript";

    /// <inheritdoc/>
    // Komunikat dla schematu.
    protected override string Failure(string problems) =>
        "Nie udało się odczytać schematu ze zdjęcia: " + problems + ". Spróbuj ze wyraźniejszym zdjęciem samego schematu albo wpisz schemat ręcznie.";

    /// <inheritdoc/>
    // Odczyt BlokScript.
    protected override RecognizedScript? TryRead(string script, bool corrected, out ImmutableArray<string> problems)
    {
        // Parser z diagnostyką.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(script);
        // Błędy z numerami wierszy.
        problems = [.. parsed.Errors.Select(error => $"wiersz {error.Line}: {error.Message}")];
        // Schemat albo null.
        return parsed.IsSuccess ? new RecognizedDiagram(script, parsed.Diagram!, PhotoRecognition.FindUncertain(script), corrected) : null;
    }
}
