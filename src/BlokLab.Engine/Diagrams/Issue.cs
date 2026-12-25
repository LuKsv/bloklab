// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A Polish validation message and the diagram elements it concerns.</summary>
/// <param name="Code">Stable machine-readable issue code.</param>
/// <param name="Severity">Whether this is an error or a warning.</param>
/// <param name="ElementIds">Affected element ids in diagram order.</param>
/// <param name="Message">Short Polish explanation and an action to fix the issue.</param>
// Problem w schemacie: kod, waga, elementy, komunikat.
public sealed record Issue(string Code, IssueSeverity Severity, ImmutableArray<string> ElementIds, string Message);
