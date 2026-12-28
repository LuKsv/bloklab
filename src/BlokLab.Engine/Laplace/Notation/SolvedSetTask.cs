// Rozwiązania i równania różniczkowe.
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>One task of a set after <see cref="SetTaskSolver"/>: its solution, or why it could not be solved.</summary>
/// <param name="Task">The task as it was written in the set.</param>
/// <param name="Solution">The solution step by step, or null when the task was not solved.</param>
/// <param name="Equation">The solution of a single differential equation (for its plot), or null for other tasks.</param>
/// <param name="Error">The Polish reason when the task was not solved, otherwise null.</param>
// Zadanie zestawu po rozwiązaniu.
public sealed record SolvedSetTask(SetTask Task, Solution? Solution, OdeSolution? Equation, string? Error);
