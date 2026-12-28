// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw typowych błędów.
namespace BlokLab.Engine.Laplace.Mistakes;

/// <summary>
/// What <see cref="MistakeDiagnosis"/> found: the answer is right, or the mistakes that give exactly the answer (empty
/// when the answer is wrong in a way the program does not know).
/// </summary>
// Wynik rozpoznania błędów.
public sealed record MistakeReport(bool Correct, ImmutableArray<Mistake> Mistakes)
{
    /// <summary>A Polish message for the student.</summary>
    // Komunikat dla studenta.
    public string Message => Correct
        ? "Wynik jest poprawny."
        : Mistakes.IsEmpty
            ? "Wynik różni się od poprawnego, ale nie przypomina żadnego z typowych błędów. Sprawdź rachunek krok po kroku."
            : string.Join(" ", Mistakes.Select(mistake => mistake.Description));
}
