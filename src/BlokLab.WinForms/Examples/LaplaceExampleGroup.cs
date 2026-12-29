// Biblioteka kolekcji niezmiennych; potem zapis zadań.
using System.Collections.Immutable;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw przykładów.
namespace BlokLab.WinForms.Examples;

/// <summary>One group of the menu „Przykłady” (LDZ-016): its kind, its Polish name and its tasks from the model files.</summary>
/// <param name="Kind">The kind of the group.</param>
/// <param name="Name">The Polish name shown in the menu.</param>
/// <param name="Tasks">The tasks with their expected results, in the order of the files.</param>
// Grupa przykładów: rodzaj, nazwa i zadania.
public sealed record LaplaceExampleGroup(LaplaceExampleKind Kind, string Name, ImmutableArray<FileTask> Tasks);
