// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>The kinds of intermediate results the student can check (LDZ-023).</summary>
// Rodzaj sprawdzanego kroku.
public enum LaplaceStepKind
{
    /// <summary>X(s) after the transform of both sides of the equation.</summary>
    // X(s) po transformacie obu stron.
    Transform,

    /// <summary>The partial fractions with their constants A, B, C.</summary>
    // Rozkład na ułamki proste.
    Decomposition,

    /// <summary>The quadratic factors written as (s − σ)² + ω².</summary>
    // Postać po dopełnieniu do kwadratu.
    CompletedSquare,
}
