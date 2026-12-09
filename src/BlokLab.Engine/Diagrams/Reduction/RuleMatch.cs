using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>A place in the diagram where a rule can be applied.</summary>
/// <param name="RuleId">Identifier of the rule that found it.</param>
/// <param name="ElementIds">Ids of the elements the rule would change, in signal order.</param>
public sealed record RuleMatch(string RuleId, ImmutableArray<string> ElementIds)
{
    /// <summary>Creates a match from a list of element ids.</summary>
    public RuleMatch(string ruleId, IEnumerable<string> elementIds)
        : this(ruleId, [.. elementIds])
    {
    }
}
