// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>A place the model marked as uncertain with a <c># niepewne:</c> comment.</summary>
/// <param name="Line">Line of the comment in the script (from 1).</param>
/// <param name="Text">What is uncertain, as the model wrote it.</param>
/// <param name="ElementName">The element the text starts with (for example S1), or null when it does not name one.</param>
// Miejsce niepewne: linia, opis i nazwa elementu.
public sealed record UncertainPlace(int Line, string Text, string? ElementName);
