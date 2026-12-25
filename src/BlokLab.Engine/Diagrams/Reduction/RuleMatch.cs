// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>A place in the diagram where a rule can be applied.</summary>
/// <param name="RuleId">Identifier of the rule that found it.</param>
/// <param name="ElementIds">Ids of the elements the rule would change, in signal order.</param>
// Dopasowanie reguły: id reguły i elementy, których dotyczy.
public sealed record RuleMatch(string RuleId, ImmutableArray<string> ElementIds)
{
    /// <summary>Creates a match from a list of element ids.</summary>
    // Konstruktor z dowolnej listy elementów.
    public RuleMatch(string ruleId, IEnumerable<string> elementIds)
        : this(ruleId, [.. elementIds])
    {
    }
}
