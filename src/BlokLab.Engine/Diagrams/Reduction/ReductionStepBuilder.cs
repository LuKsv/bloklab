// Kolekcje niezmienne; potem przestrzenie nazw wzorów i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Finishes a step for every rule: tidies the result (the tidying belongs to the same step, docs/MATH.md §8 point 2),
/// adds what the tidying did to the description and the highlights, and puts the pieces into a <see cref="ReductionStep"/>.
/// </summary>
// Kończy krok: porządkowanie i wyróżnienia; klasa statyczna.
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
    // Buduje krok po zastosowaniu reguły.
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
        // Porządkujemy schemat.
        CleanupResult cleanup = ReductionCleanup.Run(after);
        // Dla każdej czynności…
        foreach (CleanupAction action in cleanup.Actions)
        {
            // …dopisujemy opis.
            description.AddText(" ").AddText(action.Description);
        }

        // Dodane.
        HashSet<string> addedIds = [.. added, .. cleanup.Added];
        // Usunięte.
        HashSet<string> removedIds = [.. removed, .. cleanup.Removed];
        // Created by the rule and removed by the tidying: never shown.
        addedIds.ExceptWith(removedIds.Where(addedIds.Contains).ToArray());
        // Usunięte, których przed krokiem nie było: pomijamy.
        removedIds.ExceptWith(removedIds.Where(id => !before.Diagram.Elements.Any(element => element.Id == id)).ToArray());
        // Zmienione.
        HashSet<string> changedIds = [.. changed, .. cleanup.Changed];
        // Bez dodanych.
        changedIds.ExceptWith(addedIds);
        // Bez usuniętych.
        changedIds.ExceptWith(removedIds);
        // Elementy dopasowania.
        ImmutableArray<string> ids = match.ElementIds;
        // Krok.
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
