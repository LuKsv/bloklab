// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Algebra;
using BlokLab.Engine.Frequency;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>Frequency characteristics of an open loop: asymptotic Bode magnitude, stability margins and the Nyquist criterion.</summary>
// Typ zadania: charakterystyki częstotliwościowe. Implementuje interfejs ITaskType.
public sealed class FrequencyTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "czestotliwosc";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Charakterystyki częstotliwościowe";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Asymptoty wykresu Bodego, zapas fazy i modułu oraz kryterium Nyquista dla toru otwartego (wpisz transmitancję toru otwartego).";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "bode";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/czestotliwosc";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "1/(s*(s+1)*(s+2))";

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

        // Zero.
        if (openLoop.IsZero)
        {
            // Komunikat.
            return TaskResult.Failure(["Transmitancja równa zero nie ma charakterystyk częstotliwościowych. Wpisz niezerową funkcję zmiennej s."]);
        }

        // Asymptoty Bodego i zapasy stabilności.
        return new TaskResult([BodeAsymptotesExplainer.Explain(openLoop), StabilityMarginsExplainer.Explain(openLoop)]);
    }
}
