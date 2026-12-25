// Biblioteki: niezmienne tablice i obwody.
using System.Collections.Immutable;
using BlokLab.Engine.Electrical;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>A circuit read from a photo (ELE-015): the text of the task, the task built from it and the uncertain places.</summary>
/// <param name="Script">The cleaned text of the circuit task (docs: <see cref="CircuitScript"/>).</param>
/// <param name="Task">The task read from the text.</param>
/// <param name="Uncertain">The uncertain places in text order.</param>
/// <param name="WasCorrected">True when the first answer had mistakes and the corrected one was used.</param>
// Obwód rozpoznany ze zdjęcia: zapis, zadanie i miejsca niepewne.
public sealed record RecognizedCircuit(string Script, CircuitTask Task, ImmutableArray<UncertainPlace> Uncertain, bool WasCorrected)
    : RecognizedScript(Script, Uncertain, WasCorrected)
{
    /// <summary>The names of the circuit's parts the model was unsure about, sorted.</summary>
    // Nazwy niepewnych elementów, które są w obwodzie.
    public ImmutableSortedSet<string> UncertainParts =>
        [.. Uncertain.Select(place => place.ElementName).OfType<string>().Where(name => Task.Circuit.Parts.Any(part => part.Name == name))];
}
