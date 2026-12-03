using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Title and explicitly declared element names from a BlokScript file.</summary>
public sealed record BlokScriptDeclarations(
    string? Title,
    ImmutableArray<string> Inputs,
    ImmutableArray<string> Outputs,
    ImmutableArray<string> Sums,
    ImmutableArray<string> Branches,
    ImmutableArray<string> Blocks);
