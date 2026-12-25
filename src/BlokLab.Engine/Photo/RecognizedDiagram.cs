// Biblioteki: niezmienne tablice i schemat.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>A diagram read from a photo: the script, the diagram built from it and the places the model was unsure about.</summary>
/// <param name="Script">The cleaned BlokScript of the answer.</param>
/// <param name="Diagram">The diagram (not laid out yet).</param>
/// <param name="Uncertain">The uncertain places in script order.</param>
/// <param name="WasCorrected">True when the first answer had mistakes and the corrected one was used.</param>
// Wynik rozpoznania: zapis, schemat, miejsca niepewne i czy była poprawka.
public sealed record RecognizedDiagram(string Script, Diagram Diagram, ImmutableArray<UncertainPlace> Uncertain, bool WasCorrected)
    : RecognizedScript(Script, Uncertain, WasCorrected);
