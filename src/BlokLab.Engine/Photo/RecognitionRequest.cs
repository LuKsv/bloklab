// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>What is sent to the recognizer: the picture and, for the one correction round, the previous answer with the parser's complaints.</summary>
/// <param name="Image">The bytes of the picture (JPEG or PNG).</param>
/// <param name="MediaType">The type of the picture: <c>image/jpeg</c> or <c>image/png</c>.</param>
/// <param name="PreviousScript">The script of the first answer when it had mistakes, otherwise null.</param>
/// <param name="Problems">Polish messages of the parser about <paramref name="PreviousScript"/> (empty in the first round).</param>
// Prośba o rozpoznanie: zdjęcie, typ, poprzedni zapis i błędy.
public sealed record RecognitionRequest(byte[] Image, string MediaType, string? PreviousScript = null, ImmutableArray<string> Problems = default)
{
    /// <summary>The complaints, never the default (uninitialised) array.</summary>
    // Błędy (pusta lista, gdy brak).
    public ImmutableArray<string> ProblemList => Problems.IsDefault ? [] : Problems;
}
