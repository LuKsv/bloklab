// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>What the task asks for („policz: …”).</summary>
// Pytania zadania (można łączyć).
[Flags]
public enum MechanicalQuestion
{
    /// <summary>Nothing.</summary>
    // Nic.
    None = 0,

    /// <summary>The input-output equation.</summary>
    // Równanie wejścia-wyjścia.
    Equation = 1,

    /// <summary>The transfer function.</summary>
    // Transmitancja.
    Transfer = 2,

    /// <summary>The response to the given input.</summary>
    // Odpowiedź na wymuszenie.
    Response = 4,

    /// <summary>The state and output equations.</summary>
    // Równania stanu.
    StateSpace = 8,
}
