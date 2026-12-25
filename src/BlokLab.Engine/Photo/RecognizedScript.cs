// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// What a photo was read into (the base of <see cref="RecognizedDiagram"/> and <see cref="RecognizedCircuit"/>): the cleaned text the
/// model answered, the places it was unsure about and whether the correction round was needed.
/// </summary>
/// <param name="Script">The cleaned text of the answer.</param>
/// <param name="Uncertain">The uncertain places in text order.</param>
/// <param name="WasCorrected">True when the first answer had mistakes and the corrected one was used.</param>
// Wspólna podstawa wyników rozpoznania: zapis, miejsca niepewne i czy była poprawka.
public abstract record RecognizedScript(string Script, ImmutableArray<UncertainPlace> Uncertain, bool WasCorrected);
