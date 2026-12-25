// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>One example for the model: what the picture shows (in words) and the BlokScript that describes it.</summary>
/// <param name="Description">Short Polish description of the picture.</param>
/// <param name="Script">The correct BlokScript for it.</param>
// Przykład w instrukcji: opis i zapis.
public sealed record PromptExample(string Description, string Script);
