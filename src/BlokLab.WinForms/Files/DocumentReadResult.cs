// Przestrzeń nazw schematów.
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw plików.
namespace BlokLab.WinForms.Files;

/// <summary>The outcome of reading a file: the document, or a Polish message saying what is wrong.</summary>
/// <param name="Document">The document, or null when the file could not be read.</param>
/// <param name="Error">What is wrong and what to do, or null when the file was read.</param>
// Rekord wyniku odczytu: dokument albo błąd.
public sealed record DocumentReadResult(Document? Document, string? Error);
