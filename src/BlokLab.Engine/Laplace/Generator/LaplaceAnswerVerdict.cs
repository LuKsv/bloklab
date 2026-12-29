// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>The verdict on an answer typed in the practice mode (LDZ-022).</summary>
// Werdykt sprawdzenia wyniku studenta.
public enum LaplaceAnswerVerdict
{
    /// <summary>The answer is the same function of time as the correct one.</summary>
    // Wynik poprawny.
    Correct,

    /// <summary>The answer is a different function.</summary>
    // Wynik błędny.
    Wrong,

    /// <summary>The answer could not be read.</summary>
    // Zapisu nie da się odczytać.
    Unreadable,
}
