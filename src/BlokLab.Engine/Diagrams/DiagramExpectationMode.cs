// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Whether an expected transfer is compared symbolically or after substituting values.</summary>
// Wyliczenie: jak porównać oczekiwany wynik.
public enum DiagramExpectationMode
{
    /// <summary>Keep block names symbolic during comparison.</summary>
    // Dokładnie (symbolicznie).
    Symbolic,

    /// <summary>Substitute block and parameter values before comparison.</summary>
    // Liczbowo.
    Numeric,
}
