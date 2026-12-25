// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>What is sent to the recognizer: the picture and, for the one correction round, the previous answer with the parser's complaints.</summary>
/// <param name="Image">The bytes of the picture (JPEG or PNG).</param>
/// <param name="MediaType">The type of the picture: <c>image/jpeg</c> or <c>image/png</c>.</param>
/// <param name="PreviousScript">The script of the first answer when it had mistakes, otherwise null.</param>
/// <param name="Problems">Polish messages of the parser about <paramref name="PreviousScript"/> (empty in the first round).</param>
/// <param name="Prompt">The instruction for the model; null means the one for block diagrams (<see cref="DiagramPrompt.Text"/>).</param>
/// <param name="ScriptName">The name of the text format, used in the correction round (BlokScript or „zapis obwodu”).</param>
// Prośba o rozpoznanie: zdjęcie, typ, poprzedni zapis, błędy, polecenie i nazwa zapisu.
public sealed record RecognitionRequest(byte[] Image, string MediaType, string? PreviousScript = null, ImmutableArray<string> Problems = default, string? Prompt = null, string ScriptName = "BlokScript")
{
    /// <summary>The complaints, never the default (uninitialised) array.</summary>
    // Błędy (pusta lista, gdy brak).
    public ImmutableArray<string> ProblemList => Problems.IsDefault ? [] : Problems;
}
