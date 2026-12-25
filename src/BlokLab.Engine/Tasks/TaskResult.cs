// Biblioteki: niezmienne tablice i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>The outcome of solving a task: the solutions, or Polish messages saying what is wrong with the input.</summary>
// Wynik zadania: rozwiązania albo błędy.
public sealed record TaskResult
{
    /// <summary>A successful result.</summary>
    // Wynik z rozwiązaniami.
    public TaskResult(IEnumerable<Solution> solutions)
    {
        // Rozwiązania muszą być podane.
        ArgumentNullException.ThrowIfNull(solutions);
        // Kopia rozwiązań.
        Solutions = [.. solutions];
    }

    // Wynik z błędami (tylko przez Failure).
    private TaskResult(ImmutableArray<string> errors) => Errors = errors;

    /// <summary>The solutions, in the order the type gives them; empty when the input had mistakes.</summary>
    // Rozwiązania.
    public ImmutableArray<Solution> Solutions { get; } = [];

    /// <summary>What is wrong with the input and how to fix it; empty on success.</summary>
    // Błędy.
    public ImmutableArray<string> Errors { get; } = [];

    /// <summary>Whether the input was solved.</summary>
    // Czy się udało.
    public bool Succeeded => Errors.IsEmpty;

    /// <summary>A failed result with the given messages (at least one).</summary>
    // Wynik nieudany z komunikatami.
    public static TaskResult Failure(IEnumerable<string> errors)
    {
        // Błędy muszą być podane.
        ArgumentNullException.ThrowIfNull(errors);
        // Kopia listy.
        ImmutableArray<string> list = [.. errors];
        // Co najmniej jeden komunikat.
        return list.IsEmpty ? throw new ArgumentException("A failure needs a message.", nameof(errors)) : new TaskResult(list);
    }
}
