// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>How many steps a solution shows (LTR-023, LDZ-020); the result is the same on every level.</summary>
// Poziom szczegółowości rozwiązania.
public enum DetailLevel
{
    /// <summary>„Krótko”: the data, the main steps and the result.</summary>
    // Krótko.
    Brief,

    /// <summary>„Normalnie”: also the check of the transform and the value theorems; other checks only in the badge.</summary>
    // Normalnie.
    Normal,

    /// <summary>„Bardzo szczegółowo”: every step, also the notes and every check.</summary>
    // Bardzo szczegółowo.
    Detailed,
}
