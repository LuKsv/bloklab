// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>One transformation of a block diagram (docs/MATH.md §2–§3), applied as one step of the solution.</summary>
// Interfejs reguły przekształcenia; każda reguła (szeregowe, równoległe, sprzężenie…) realizuje go po swojemu.
public interface IReductionRule
{
    /// <summary>Stable identifier, such as <c>series</c>, <c>parallel</c> or <c>feedback</c>.</summary>
    // Id reguły.
    string Id { get; }

    /// <summary>Polish name of the rule.</summary>
    // Nazwa reguły.
    string Title { get; }

    /// <summary>Every place the rule applies, always in the same order.</summary>
    // Miejsca, gdzie reguła pasuje.
    IEnumerable<RuleMatch> FindMatches(ReductionState state);

    /// <summary>Applies the rule at a match and describes the step.</summary>
    // Stosuje regułę w danym miejscu.
    ReductionStep Apply(ReductionState state, RuleMatch match);
}
