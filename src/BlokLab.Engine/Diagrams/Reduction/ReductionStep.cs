// Kolekcje niezmienne; potem przestrzenie nazw wzorów i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>One step of a reduction: which rule, on which elements, the states before and after, formulas and description.</summary>
/// <param name="RuleId">Identifier of the rule.</param>
/// <param name="Title">Polish name of the rule.</param>
/// <param name="ElementIds">Ids of the elements the step concerns (in the diagram before it).</param>
/// <param name="Before">State before the step.</param>
/// <param name="After">State after the step.</param>
/// <param name="Formulas">General formula, substitution and simplified result, in this order.</param>
/// <param name="Description">Explanation of the step.</param>
/// <param name="Highlights">Elements added, removed or changed (added and changed ids refer to <paramref name="After"/>).</param>
// Krok przekształcenia: reguła, tytuł, elementy, stan przed i po, wzory, opis, wyróżnienia.
public sealed record ReductionStep(
    string RuleId,
    string Title,
    ImmutableArray<string> ElementIds,
    ReductionState Before,
    ReductionState After,
    ImmutableArray<MathNode> Formulas,
    RichText Description,
    SolutionStep.ElementHighlights Highlights);
