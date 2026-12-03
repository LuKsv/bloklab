using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Parsed diagram or all parser and structural errors found in the source.</summary>
public sealed record BlokScriptParseResult
{
    /// <summary>Creates a result; the diagram is present only when there are no errors.</summary>
    public BlokScriptParseResult(Diagram? diagram, IEnumerable<BlokScriptDiagnostic> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = [.. errors];
        if (Errors.Any(error => error is null))
        {
            throw new ArgumentException("Error lists cannot contain null entries.", nameof(errors));
        }

        Diagram = Errors.IsEmpty ? diagram ?? throw new ArgumentNullException(nameof(diagram)) : null;
    }

    /// <summary>The diagram when parsing and validation succeeded.</summary>
    public Diagram? Diagram { get; }

    /// <summary>All errors, sorted by source position.</summary>
    public ImmutableArray<BlokScriptDiagnostic> Errors { get; }

    /// <summary>True when a diagram was produced without errors.</summary>
    public bool IsSuccess => Diagram is not null;
}
