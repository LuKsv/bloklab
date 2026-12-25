// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>The kind of an elementary factor of a transfer in Bode form.</summary>
// Rodzaj członu.
public enum BodeTermKind
{
    /// <summary>A factor <c>1 ± s/ω</c> from a real root (a lag when it stands in the denominator, a lead in the numerator).</summary>
    // Pierwszego rzędu.
    FirstOrder,

    /// <summary>A factor <c>s²/ωₙ² + 2ζs/ωₙ + 1</c> from a pair of complex roots (an oscillating term).</summary>
    // Drugiego rzędu.
    SecondOrder,
}
