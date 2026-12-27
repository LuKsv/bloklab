// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>A set of tasks read from a <c>.zad</c> file by <see cref="TaskFileFormat"/>.</summary>
/// <param name="Title">The title (line <c>tytuł: …</c>), or empty.</param>
/// <param name="Settings">The settings by key (e.g. <c>postać</c> → <c>sin-cos</c>), sorted by key.</param>
/// <param name="Tasks">The tasks in their order.</param>
// Zestaw zadań z pliku .zad.
public sealed record TaskFile(string Title, ImmutableSortedDictionary<string, string> Settings, ImmutableArray<FileTask> Tasks)
{
    /// <summary>The version the file was written in (0: plain text without the first line <c># BlokLab zadania N</c>).</summary>
    // Wersja, w której zapisano plik.
    public int SourceVersion { get; init; } = TaskFileFormat.Version;
}
