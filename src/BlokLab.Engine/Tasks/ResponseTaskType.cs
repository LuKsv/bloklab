// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>The exact step, impulse and ramp response y(t) of a transfer function.</summary>
// Typ zadania: odpowiedź czasowa. Implementuje interfejs ITaskType.
public sealed class ResponseTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "odpowiedz";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Odpowiedź czasowa";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Odpowiedź y(t) na skok, impuls i rampę policzona dokładnie transformatą Laplace'a.";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "response";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/odpowiedz";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "5/(s^2+2*s+5)";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Transmitancja z tekstu.
        RationalFunction? transfer = TaskInput.Function(input, out string? error);
        // Błędny zapis.
        if (transfer is null)
        {
            // Komunikat.
            return TaskResult.Failure([error!]);
        }

        // Rozwiązania.
        List<Solution> solutions = [];
        // Uwagi o sygnałach, których nie da się policzyć.
        List<string> notes = [];
        // Skok, impuls i rampa.
        foreach (ResponseInput signal in new[] { ResponseInput.Step, ResponseInput.Impulse, ResponseInput.Ramp })
        {
            // Liczenie może się nie udać.
            try
            {
                // Odpowiedź na sygnał.
                solutions.Add(AnalyticResponse.Of(transfer, signal).Explain());
            }
            // Nie da się policzyć.
            catch (ArgumentException exception)
            {
                // Zapamiętujemy powód.
                notes.Add(exception.Message);
            }
        }

        // Rozwiązania albo błędy.
        return solutions.Count > 0 ? new TaskResult(solutions) : TaskResult.Failure(notes);
    }
}
