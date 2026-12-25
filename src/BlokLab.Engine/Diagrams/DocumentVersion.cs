// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>One named version of a document, such as the task or a student's step.</summary>
/// <param name="Name">Name shown on the version tab.</param>
/// <param name="Diagram">The diagram of this version.</param>
// Wersja w dokumencie: nazwa i schemat.
public sealed record DocumentVersion(string Name, Diagram Diagram);
