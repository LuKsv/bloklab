// Kolekcje niezmienne; potem przestrzeń nazw modelu schematu.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw BlokScript.
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Parsed diagram or all parser and structural errors found in the source.</summary>
// Wynik czytania BlokScript: schemat albo lista błędów.
public sealed record BlokScriptParseResult
{
    /// <summary>Creates a result; the diagram is present only when there are no errors.</summary>
    // Konstruktor: schemat i błędy.
    public BlokScriptParseResult(Diagram? diagram, IEnumerable<BlokScriptDiagnostic> errors)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(errors);
        // Kopiujemy błędy.
        Errors = [.. errors];
        // Pusta pozycja…
        if (Errors.Any(error => error is null))
        {
            // …błąd programu.
            throw new ArgumentException("Error lists cannot contain null entries.", nameof(errors));
        }

        // Schemat tylko, gdy nie ma błędów.
        Diagram = Errors.IsEmpty ? diagram ?? throw new ArgumentNullException(nameof(diagram)) : null;
    }

    /// <summary>The diagram when parsing and validation succeeded.</summary>
    // Schemat (null przy błędach).
    public Diagram? Diagram { get; }

    /// <summary>All errors, sorted by source position.</summary>
    // Błędy.
    public ImmutableArray<BlokScriptDiagnostic> Errors { get; }

    /// <summary>True when a diagram was produced without errors.</summary>
    // Czy się udało.
    public bool IsSuccess => Diagram is not null;
}
