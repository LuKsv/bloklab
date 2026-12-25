// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary>Method used by <c>bloklab solve</c> to compute and describe the transfer.</summary>
// Metoda rozwiązania.
public enum SolveMethod
{
    /// <summary>Mason's gain formula.</summary>
    // Wzór Masona.
    Mason,

    /// <summary>Signal equations solved by substitution.</summary>
    // Równania (podstawianie).
    Equations,

    /// <summary>Signal equations solved with Cramer's rule.</summary>
    // Metoda Cramera.
    Cramer,

    /// <summary>Step-by-step reduction of the diagram (transformation rules).</summary>
    // Przekształcenia schematu.
    Reduction,
}
