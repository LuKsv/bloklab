// Biblioteki: niezmienne tablice i obwody.
using System.Collections.Immutable;
using BlokLab.Engine.Electrical;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// Reading an electrical circuit from a photo (ELE-015): the model answers with the text of a circuit task (<see cref="CircuitPrompt"/>),
/// the result is a <see cref="RecognizedCircuit"/> that the user checks on the canvas before solving.
/// </summary>
// Odczyt obwodu elektrycznego ze zdjęcia.
public sealed class CircuitPhotoReading : PhotoReading
{
    /// <summary>The only instance (the class has no state).</summary>
    // Jedyny egzemplarz.
    public static CircuitPhotoReading Instance { get; } = new();

    // Konstruktor prywatny: korzystamy z Instance.
    private CircuitPhotoReading()
    {
    }

    /// <inheritdoc/>
    // Polecenie dla obwodów.
    public override string? Prompt => CircuitPrompt.Text;

    /// <inheritdoc/>
    // Zapis obwodu.
    public override string ScriptName => "zapisu obwodu";

    /// <inheritdoc/>
    // Komunikat dla obwodu.
    protected override string Failure(string problems) =>
        "Nie udało się odczytać obwodu ze zdjęcia: " + problems + ". Spróbuj ze wyraźniejszym zdjęciem samego obwodu albo narysuj obwód ręcznie.";

    /// <inheritdoc/>
    // Odczyt zapisu obwodu.
    protected override RecognizedScript? TryRead(string script, bool corrected, out ImmutableArray<string> problems)
    {
        // Parser zadań z obwodem.
        CircuitTask? task = CircuitScript.Parse(script, out ImmutableArray<CircuitScriptError> errors);
        // Błędy z numerami wierszy.
        problems = [.. errors.Select(error => $"wiersz {error.Line}: {error.Message}")];
        // Obwód albo null.
        return task is null ? null : new RecognizedCircuit(script, task, PhotoRecognition.FindUncertain(script), corrected);
    }
}
