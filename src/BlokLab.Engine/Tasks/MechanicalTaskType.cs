// Biblioteki: dział mechaniczny.
using BlokLab.Engine.Mechanical;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>The task type of the mechanical section (MEC-008): the notation of a system → the solution, or Polish mistakes.</summary>
// Typ zadania: układ mechaniczny.
public sealed class MechanicalTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator.
    public string Id => "mechaniczne";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "Układ mechaniczny";

    /// <inheritdoc/>
    // Opis.
    public string Description => "Masy, sprężyny i tłumiki: równanie ruchu, transmitancja, odpowiedź na wymuszenie, siły w elementach i równania stanu, krok po kroku jak w zeszycie.";

    /// <inheritdoc/>
    // Ikona.
    public string IconName => "spring";

    /// <inheritdoc/>
    // Adres.
    public string Route => "/mechaniczne";

    /// <inheritdoc/>
    // Przykład: zadanie 18.
    public string Example => "k1 h1 h2 k\nk2 h2 0 k\nm h2\nwejście: h1\nwyjście: h2\npolicz: równanie, transmitancja, stan\n";

    /// <inheritdoc/>
    // Rozwiązuje zadanie.
    public TaskResult Solve(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Pusty tekst.
        if (string.IsNullOrWhiteSpace(input))
        {
            // Podpowiedź.
            return TaskResult.Failure(["Wpisz układ: elementy z punktami (np. „k 0 h”, „b h 0”, „m h”), wejście („wejście: F(h)”) i wyjście („wyjście: h”)."]);
        }

        // Zapis.
        MechanicalTask? task = MechanicalScript.Parse(input, out var errors);
        // Błędy zapisu.
        if (task is null)
        {
            // Błędy z liniami.
            return TaskResult.Failure(errors.Select(error => error.Line > 0 ? $"Linia {error.Line}: {error.Message}" : error.Message));
        }

        // Rozwiązanie.
        try
        {
            // Wynik.
            return new TaskResult([MechanicalSolutionBuilder.Build(task)]);
        }
        // Polski komunikat.
        catch (ArgumentException exception)
        {
            // Błąd.
            return TaskResult.Failure([exception.Message.Split(" (Parameter", StringSplitOptions.None)[0]]);
        }
    }
}
