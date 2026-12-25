// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>What a circuit task asks for (several at once).</summary>
// Co policzyć w zadaniu z obwodem (można łączyć).
[Flags]
public enum CircuitQuestion
{
    /// <summary>Nothing.</summary>
    // Nic.
    None = 0,

    /// <summary>The input-output differential equation.</summary>
    // Równanie różniczkowe wejścia-wyjścia.
    Equation = 1,

    /// <summary>The operator transfer function.</summary>
    // Transmitancja operatorowa.
    Transfer = 2,

    /// <summary>The response to the given input (and the voltages of the other parts).</summary>
    // Odpowiedź na zadane wymuszenie.
    Response = 4,

    /// <summary>The state equations and the output equation.</summary>
    // Równania stanu i równanie wyjścia.
    StateSpace = 8,
}
