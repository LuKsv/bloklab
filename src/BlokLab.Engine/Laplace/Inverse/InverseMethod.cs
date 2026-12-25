// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>How the original of F(s) is found (docs/MATH.md §12.8, LTR-022).</summary>
// Metody transformaty odwrotnej.
public enum InverseMethod
{
    /// <summary>One entry of the table (T1…T8) read without calculation, after taking out the constant.</summary>
    // Wprost z tablicy.
    Table,

    /// <summary>Completing the square and the table (T9, T10 with W2; T13, T14 for a double pair), as in task 6 (<see cref="CompletingSquare"/>).</summary>
    // Dopełnienie do kwadratu.
    CompletingSquare,

    /// <summary>The residues of F(s)·e^(st), as in tasks 1–2 (<see cref="ResidueInverse"/>).</summary>
    // Residua.
    Residues,

    /// <summary>Partial fractions, each one from the table, as in tasks 4–5 (<see cref="CompletingSquare.TryExplain"/>).</summary>
    // Ułamki proste.
    PartialFractions,

    /// <summary>Numeric poles and a result marked as approximate (<see cref="Numeric.ApproximateInverse"/>).</summary>
    // Przybliżona (liczbowo).
    Approximate,
}
