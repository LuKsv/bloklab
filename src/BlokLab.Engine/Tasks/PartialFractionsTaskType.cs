// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>Partial fraction expansion of a rational function of s.</summary>
// Typ zadania: ułamki proste. Implementuje interfejs ITaskType.
public sealed class PartialFractionsTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "ulamki";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Ułamki proste";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Rozkład funkcji wymiernej na ułamki proste krok po kroku (zasłanianie, porównanie współczynników).";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "fractions";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/ulamki";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "1/(s*(s+1)*(s+2))";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Funkcja z tekstu.
        RationalFunction? function = TaskInput.Function(input, out string? error);
        // Błędny zapis.
        if (function is null)
        {
            // Komunikat.
            return TaskResult.Failure([error!]);
        }

        // Rozkład na ułamki proste.
        return new TaskResult([PartialFractionsExplainer.Explain(function, Symbol.S)]);
    }
}
