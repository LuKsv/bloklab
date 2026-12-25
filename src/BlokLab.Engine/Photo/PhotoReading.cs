// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// The way of reading a photo (template method): ask the model with <see cref="Prompt"/>, clean the answer, check it with the parser of
/// the subclass and, when the parser finds mistakes, ask once more with its messages. Subclasses: <see cref="DiagramPhotoReading"/>
/// (block diagram, BlokScript) and <see cref="CircuitPhotoReading"/> (electrical circuit, ELE-015).
/// </summary>
// Klasa bazowa odczytu zdjęcia: wspólny przebieg, różne zapisy w klasach pochodnych.
public abstract class PhotoReading
{
    /// <summary>The instruction for the model; null means the one of block diagrams.</summary>
    // Polecenie dla modelu (null: polecenie schematów blokowych).
    public abstract string? Prompt { get; }

    /// <summary>The name of the text format in the correction round.</summary>
    // Nazwa zapisu w prośbie o poprawkę.
    public abstract string ScriptName { get; }

    /// <summary>The Polish message when the answer does not parse twice, with the first parser messages joined.</summary>
    // Komunikat, gdy zapis jest dwa razy błędny.
    protected abstract string Failure(string problems);

    /// <summary>Reads the photo; the result is of the subclass's kind.</summary>
    /// <exception cref="RecognitionException">The recognizer failed, or the answer does not parse even after the correction.</exception>
    // Odczytuje zdjęcie; przy błędach prosi model o poprawkę.
    public async Task<RecognizedScript> ReadAsync(IDiagramRecognizer recognizer, byte[] image, string mediaType, CancellationToken cancellation = default)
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
        string first = PhotoRecognition.Clean(await recognizer.RecognizeAsync(new RecognitionRequest(image, mediaType, Prompt: Prompt, ScriptName: ScriptName), cancellation).ConfigureAwait(false));
        // Poprawny zapis: gotowe.
        if (TryRead(first, corrected: false, out ImmutableArray<string> problems) is { } result)
        {
            // Wynik.
            return result;
        }

        // Druga odpowiedź z błędami w prośbie.
        string second = PhotoRecognition.Clean(await recognizer.RecognizeAsync(new RecognitionRequest(image, mediaType, first, problems, Prompt, ScriptName), cancellation).ConfigureAwait(false));
        // Poprawny po poprawce: gotowe.
        if (TryRead(second, corrected: true, out ImmutableArray<string> again) is { } corrected)
        {
            // Wynik po poprawce.
            return corrected;
        }

        // Dwa razy błędny: komunikat z błędami.
        throw new RecognitionException(Failure(string.Join("; ", again.Take(3))));
    }

    /// <summary>Parses the cleaned answer; null with the parser's Polish messages („wiersz N: …”) when it has mistakes.</summary>
    // Odczyt zapisu przez parser klasy pochodnej.
    protected abstract RecognizedScript? TryRead(string script, bool corrected, out ImmutableArray<string> problems);
}
