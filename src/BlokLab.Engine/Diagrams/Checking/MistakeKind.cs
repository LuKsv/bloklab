// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The kind of mistake found in a student's step (docs/MATH.md §10, points 1–3).</summary>
// Wyliczenie: rodzaj błędu w kroku.
public enum MistakeKind
{
    /// <summary>The step is correct.</summary>
    // Brak błędu.
    None,

    /// <summary>A branch or junction input was moved across a block without the compensating block.</summary>
    // Brak bloku kompensującego.
    MissingCompensation,

    /// <summary>The compensating block is the inverse of the right one (<c>G</c> instead of <c>1/G</c> or the other way round).</summary>
    // Zły blok kompensujący.
    WrongCompensation,

    /// <summary>A junction input has the wrong sign.</summary>
    // Zły znak.
    WrongSign,

    /// <summary>The step changed the system, but none of the known mistakes explains it.</summary>
    // Nieznany błąd.
    Unknown,
}
