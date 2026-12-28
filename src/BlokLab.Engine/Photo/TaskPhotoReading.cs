// Biblioteki: kolekcje, zapis zadań i równania.
using System.Collections.Immutable;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw odczytu ze zdjęcia.
namespace BlokLab.Engine.Photo;

/// <summary>
/// Reading a page of tasks from a photo (LDZ-025): the instruction <see cref="TaskPrompt"/>, and an answer is right when it
/// has numbered tasks and each one is an equation, a system or an F(s) the program reads; after the correction a task the
/// program does not read stays in the set to be fixed by hand.
/// </summary>
// Odczyt zadań ze zdjęcia (klasa pochodna).
public sealed class TaskPhotoReading : PhotoReading
{
    /// <summary>The only instance.</summary>
    // Jedyna instancja.
    public static TaskPhotoReading Instance { get; } = new();

    // Konstruktor prywatny (jedna instancja).
    private TaskPhotoReading()
    {
    }

    /// <inheritdoc/>
    // Polecenie dla modelu.
    public override string? Prompt => TaskPrompt.Text;

    /// <inheritdoc/>
    // Nazwa zapisu w prośbie o poprawkę.
    public override string ScriptName => "zapisu zadań BlokLab";

    /// <inheritdoc/>
    // Komunikat, gdy nie wyszło.
    protected override string Failure(string problems) =>
        "Nie udało się odczytać zadań ze zdjęcia: " + problems + ". Spróbuj ze wyraźniejszym zdjęciem kartki albo wpisz zadania ręcznie.";

    /// <inheritdoc/>
    // Czyta odpowiedź modelu.
    protected override RecognizedScript? TryRead(string script, bool corrected, out ImmutableArray<string> problems)
    {
        // Plik zadań (linie „#” to komentarze, także niepewne miejsca)…
        if (!TaskFileFormat.TryRead(script, out TaskFile? file, out var error))
        {
            // …błąd zapisu.
            problems = [error.Message];
            // Porażka.
            return null;
        }

        // Zadania.
        ImmutableArray<SetTask> tasks = [.. file.Tasks.Select(item => item.Task)];
        // Zadania, których program nie czyta.
        problems = [.. tasks.Where(task => !Readable(task.Text)).Select(task => $"zadanie {task.Number}: program nie rozumie zapisu „{task.Text}”")];
        // Bez zadań albo (przed poprawką) z błędami…
        if (tasks.IsEmpty || (!corrected && !problems.IsEmpty))
        {
            // …powód, gdy pusty…
            problems = tasks.IsEmpty ? ["brak zadań z numerami (1. …)"] : problems;
            // …porażka.
            return null;
        }

        // Zadania z niepewnymi miejscami.
        return new RecognizedTasks(script, tasks, PhotoRecognition.FindUncertain(script), corrected);
    }

    // Czy program czyta zadanie: równanie, układ albo F(s).
    private static bool Readable(string text) =>
        OdeParser.TryParse(text, out _, out _) || TaskSFunctionParser.TryParse(text, out _, out _) || OdeParser.TryParseSystem(text, out _, out _);
}
