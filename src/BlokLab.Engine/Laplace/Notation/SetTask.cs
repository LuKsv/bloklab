// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>One task of a set read by <see cref="TaskSetParser"/>.</summary>
/// <param name="Number">The number of the task as in the original („3.”, „Zad. 3” → 3).</param>
/// <param name="Text">The task without its number, remarks in parentheses and ellipses; its lines joined by new lines.</param>
/// <param name="Start">Where the task (after its number) starts in the whole text, in characters.</param>
/// <param name="Length">How many characters of the whole text the task takes.</param>
/// <param name="Heading">The last heading before the task („Znaleźć oryginał”), or null.</param>
/// <param name="Classification">The kind of the task, the heading taken into account.</param>
// Jedno zadanie zestawu.
public sealed record SetTask(int Number, string Text, int Start, int Length, string? Heading, TaskClassification Classification);
