// Biblioteki: kolekcje i zadania zestawu.
using System.Collections.Immutable;
using System.Globalization;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw odczytu ze zdjęcia.
namespace BlokLab.Engine.Photo;

/// <summary>The tasks read from a photo of a page (LDZ-025): the text, the tasks and the places the model was not sure of.</summary>
/// <param name="Script">The text of the tasks as the model wrote it.</param>
/// <param name="Tasks">The numbered tasks in their order.</param>
/// <param name="Uncertain">The lines <c># niepewne: n: …</c>.</param>
/// <param name="WasCorrected">Whether the model had to correct its first answer.</param>
// Zadania odczytane ze zdjęcia.
public sealed record RecognizedTasks(string Script, ImmutableArray<SetTask> Tasks, ImmutableArray<UncertainPlace> Uncertain, bool WasCorrected)
    : RecognizedScript(Script, Uncertain, WasCorrected)
{
    /// <summary>The numbers of the tasks marked uncertain (only numbers that are tasks of the set), sorted.</summary>
    // Numery niepewnych zadań: liczba przed dwukropkiem, która jest numerem zadania.
    public ImmutableSortedSet<int> UncertainTasks =>
        [.. Uncertain.Select(place => int.TryParse(place.Text.Split(':')[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : -1).Where(number => Tasks.Any(task => task.Number == number))];
}
