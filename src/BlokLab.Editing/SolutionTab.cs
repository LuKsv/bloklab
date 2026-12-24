// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Tabs of the solution panel.</summary>
// Wyliczenie: karty rozwiązania.
public enum SolutionTab
{
    /// <summary>Final transfer functions.</summary>
    // Wynik.
    Result,

    /// <summary>Step-by-step diagram transformations.</summary>
    // Kroki przekształceń.
    Steps,

    /// <summary>Mason's gain formula.</summary>
    // Wzór Masona.
    Mason,

    /// <summary>Signal equations and Cramer's rule.</summary>
    // Równania.
    Equations,

    /// <summary>Values of blocks and parameters, the numeric result, poles and zeros, stability and plots.</summary>
    // Część numeryczna.
    Numeric,
}
