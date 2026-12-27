// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>A problem of a typed task, as <see cref="TaskDiagnostics"/> explains it to the student.</summary>
/// <param name="Start">Where the problem starts in the text, in characters.</param>
/// <param name="Length">How many characters to mark (at least 1, unless the text is empty).</param>
/// <param name="Message">What is wrong, in Polish.</param>
/// <param name="Suggestion">How to correct it, in Polish (often „Czy chodziło o …?”).</param>
/// <param name="IsWarning">True when the task can be solved, but probably not as the student meant it.</param>
// Problem zapisu zadania: miejsce, opis i propozycja poprawki.
public sealed record TaskProblem(int Start, int Length, string Message, string Suggestion, bool IsWarning = false)
{
    /// <summary>The message and the suggestion in one sentence for the window.</summary>
    // Opis z propozycją w jednym napisie.
    public string Text => Message + " " + Suggestion;
}
