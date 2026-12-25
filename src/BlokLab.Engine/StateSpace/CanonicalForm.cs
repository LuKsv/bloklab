// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>The canonical realizations of a single-input single-output transfer function.</summary>
// Postać kanoniczna.
public enum CanonicalForm
{
    /// <summary>The controllable canonical form (the companion matrix in the last row, <c>B = [0 … 0 1]ᵀ</c>).</summary>
    // Sterowalna.
    Controllable,

    /// <summary>The observable canonical form (the dual one: <c>A</c>, <c>B</c>, <c>C</c> become <c>Aᵀ</c>, <c>Cᵀ</c>, <c>Bᵀ</c>).</summary>
    // Obserwowalna.
    Observable,
}
