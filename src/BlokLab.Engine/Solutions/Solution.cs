// Biblioteki: niezmienne tablice i wzory.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>An immutable, step-by-step solution to a control systems task.</summary>
// Rozwiązanie zadania: tytuł, metoda, kroki, wynik, ostrzeżenia i metody sprawdzenia.
public sealed record Solution
{
    /// <summary>Creates a solution and copies all supplied lists.</summary>
    // Tworzy rozwiązanie.
    public Solution(
        string title,
        string method,
        IEnumerable<SolutionStep> steps,
        MathNode result,
        IEnumerable<string>? warnings = null,
        IEnumerable<string>? verifiedBy = null)
    {
        // Tytuł musi być podany.
        ArgumentNullException.ThrowIfNull(title);
        // Metoda musi być podana.
        ArgumentNullException.ThrowIfNull(method);
        // Kroki muszą być podane.
        ArgumentNullException.ThrowIfNull(steps);
        // Wynik musi być podany.
        ArgumentNullException.ThrowIfNull(result);
        // Zapamiętujemy tytuł.
        Title = title;
        // Zapamiętujemy metodę.
        Method = method;
        // Kopia kroków.
        Steps = [.. steps];
        // Zapamiętujemy wynik.
        Result = result;
        // Kopia ostrzeżeń.
        Warnings = warnings is null ? [] : [.. warnings];
        // Kopia metod sprawdzenia.
        VerifiedBy = verifiedBy is null ? [] : [.. verifiedBy];
        // Listy bez pustych wpisów.
        if (Steps.Any(step => step is null) || Warnings.Any(warning => warning is null) || VerifiedBy.Any(name => name is null))
        {
            // Błąd programu.
            throw new ArgumentException("Solution lists cannot contain null entries.");
        }
    }

    /// <summary>Task title.</summary>
    // Tytuł.
    public string Title { get; }

    /// <summary>Name of the method that produced this solution.</summary>
    // Metoda.
    public string Method { get; }

    /// <summary>Steps in presentation order.</summary>
    // Kroki.
    public ImmutableArray<SolutionStep> Steps { get; }

    /// <summary>Final exact result.</summary>
    // Wynik.
    public MathNode Result { get; }

    /// <summary>Explanations or limitations to show with the solution.</summary>
    // Ostrzeżenia.
    public ImmutableArray<string> Warnings { get; }

    /// <summary>Independent methods that confirmed the result.</summary>
    // Metody, którymi wynik sprawdzono.
    public ImmutableArray<string> VerifiedBy { get; }
}
