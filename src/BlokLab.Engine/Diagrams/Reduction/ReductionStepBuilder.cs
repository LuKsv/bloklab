using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Finishes a step for every rule: tidies the result (the tidying belongs to the same step, docs/MATH.md §8 point 2),
/// adds what the tidying did to the description and the highlights, and puts the pieces into a <see cref="ReductionStep"/>.
/// </summary>
internal static class ReductionStepBuilder
{
    /// <param name="rule">The rule that made the step.</param>
    /// <param name="before">State the rule was applied to.</param>
    /// <param name="match">Where it was applied.</param>
    /// <param name="after">State right after the rule, before tidying.</param>
    /// <param name="description">Explanation of the rule's own change.</param>
    /// <param name="formulas">General formula, substitution and result.</param>
    /// <param name="added">Ids of elements the rule added.</param>
    /// <param name="removed">Ids of elements the rule removed.</param>
    /// <param name="changed">Ids of elements the rule changed.</param>
    public static ReductionStep Finish(
        IReductionRule rule,
        ReductionState before,
        RuleMatch match,
        ReductionState after,
        RichTextBuilder description,
        IEnumerable<MathNode> formulas,
        IEnumerable<string> added,
        IEnumerable<string> removed,
        IEnumerable<string> changed)
    {
        CleanupResult cleanup = ReductionCleanup.Run(after);
        foreach (CleanupAction action in cleanup.Actions)
        {
            description.AddText(" ").AddText(action.Description);
        }

        HashSet<string> addedIds = [.. added, .. cleanup.Added];
        HashSet<string> removedIds = [.. removed, .. cleanup.Removed];
        // Created by the rule and removed by the tidying: never shown.
        addedIds.ExceptWith(removedIds.Where(addedIds.Contains).ToArray());
        removedIds.ExceptWith(removedIds.Where(id => !before.Diagram.Elements.Any(element => element.Id == id)).ToArray());
        HashSet<string> changedIds = [.. changed, .. cleanup.Changed];
        changedIds.ExceptWith(addedIds);
        changedIds.ExceptWith(removedIds);
        ImmutableArray<string> ids = match.ElementIds;
        return new ReductionStep(
            rule.Id,
            rule.Title,
            ids,
            before,
            cleanup.State,
            [.. formulas],
            description.Build(),
            new SolutionStep.ElementHighlights(addedIds, removedIds, changedIds));
    }
}
