// Przestrzeń nazw działu elektrycznego.
using BlokLab.Engine.Electrical;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>
/// The task type „Obwód elektryczny” (ELE-008): a circuit in the text notation of <see cref="CircuitScript"/>, solved by
/// <see cref="CircuitSolutionBuilder"/> into one solution with the parts asked in „policz:”.
/// </summary>
// Typ zadania „Obwód elektryczny”.
public sealed class ElectricalCircuitTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator.
    public string Id => "elektryczne";

    /// <inheritdoc/>
    // Nazwa.
    public string Name => "Obwód elektryczny";

    /// <inheritdoc/>
    // Opis.
    public string Description => "Obwód RLC ze źródłem: równanie wejścia-wyjścia, transmitancja, odpowiedź na wymuszenie, napięcia elementów i równania stanu, krok po kroku.";

    /// <inheritdoc/>
    // Ikona.
    public string IconName => "circuit";

    /// <inheritdoc/>
    // Adres.
    public string Route => "/elektryczne";

    /// <inheritdoc/>
    // Przykład: zadanie 2.
    public string Example => "e 1 0\nR 1 2\nC 2 0\ne(t) = u0*(1 - e^(-t/(R*C)))\nwyjście: uC\nuC(0) = 0\npolicz: równanie, transmitancja, odpowiedź\n";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z zapisu tekstowego.
    public TaskResult Solve(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Pusty tekst.
        if (string.IsNullOrWhiteSpace(input))
        {
            // Podpowiedź.
            return TaskResult.Failure(["Wpisz obwód: źródło i elementy z węzłami (np. „e 1 0”, „R 1 2”, „C 2 0”) oraz wyjście („wyjście: uC”)."]);
        }

        // Zapis tekstowy.
        CircuitTask? task = CircuitScript.Parse(input, out var errors);
        // Błędy zapisu.
        if (task is null)
        {
            // Komunikaty z numerami linii.
            return TaskResult.Failure(errors.Select(error => error.Line > 0 ? $"Linia {error.Line}: {error.Message}" : error.Message));
        }

        // Rozwiązanie.
        try
        {
            // Jedno rozwiązanie.
            return new TaskResult([CircuitSolutionBuilder.Build(task)]);
        }
        // Obwodu nie da się rozwiązać.
        catch (ArgumentException exception)
        {
            // Polski komunikat.
            return TaskResult.Failure([exception.Message]);
        }
    }
}
