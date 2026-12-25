// Przestrzeń nazw teorii transformaty Laplace’a.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>How much of the theory the introduction of a solution shows (LTR-029).</summary>
// Poziom wstępu teoretycznego.
public enum TheoryLevel
{
    /// <summary>„Same wzory”: only the formulas.</summary>
    // Same wzory.
    Formulas,

    /// <summary>„Wzory z wyjaśnieniem”: the formulas with a short explanation of each chapter (the default).</summary>
    // Wzory z wyjaśnieniem (domyślnie).
    Explained,

    /// <summary>„Z wyprowadzeniami”: the formulas, the explanations and the derivations step by step.</summary>
    // Z wyprowadzeniami.
    Derivations,
}
