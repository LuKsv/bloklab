// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Algebra;
using BlokLab.Engine.SteadyState;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>The type of a unity-feedback system, the error constants and the steady-state error for a step, a ramp and a parabola.</summary>
// Typ zadania: uchyb ustalony. Implementuje interfejs ITaskType.
public sealed class SteadyStateTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "uchyb";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Uchyb ustalony";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Typ układu, stałe Kp, Kv, Ka i uchyb ustalony dla skoku, rampy i paraboli (wpisz transmitancję toru otwartego).";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "error";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/uchyb";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "4/(s*(s+2))";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Transmitancja z tekstu.
        RationalFunction? openLoop = TaskInput.Function(input, out string? error);
        // Błędny zapis.
        if (openLoop is null)
        {
            // Komunikat.
            return TaskResult.Failure([error!]);
        }

        // Stałe uchybowe i uchyb ustalony.
        return new TaskResult([ErrorConstants.Of(openLoop).Explain(), SteadyStateExplainer.Explain(openLoop)]);
    }
}
