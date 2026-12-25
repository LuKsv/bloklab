// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>What the output of a circuit is.</summary>
// Rodzaj wyjścia obwodu.
public enum OutputKind
{
    /// <summary>The voltage of a part (u_C, u_R).</summary>
    // Napięcie na elemencie.
    PartVoltage,

    /// <summary>The current of a part (i_L).</summary>
    // Prąd elementu.
    PartCurrent,

    /// <summary>The voltage between two nodes.</summary>
    // Napięcie między dwoma węzłami.
    NodeVoltage,
}
