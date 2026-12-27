// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>One task of a <c>.zad</c> file: the task of the set and its expected results (lines <c>oczekiwane: …</c>).</summary>
/// <param name="Task">The task as <see cref="TaskSetParser"/> read it.</param>
/// <param name="Expected">The expected results written under the task, e.g. <c>f(t) = 2t − 6 + 6e^(−t/3)</c>.</param>
// Zadanie z pliku z oczekiwanymi wynikami.
public sealed record FileTask(SetTask Task, ImmutableArray<string> Expected);
