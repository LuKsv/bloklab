// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>The output of a circuit: the voltage or the current of a part, or the voltage between two nodes.</summary>
/// <param name="Kind">What is measured.</param>
/// <param name="Part">The name of the part (for <see cref="OutputKind.PartVoltage"/> and <see cref="OutputKind.PartCurrent"/>).</param>
/// <param name="Plus">The node of the arrow (for <see cref="OutputKind.NodeVoltage"/>).</param>
/// <param name="Minus">The other node (for <see cref="OutputKind.NodeVoltage"/>).</param>
// Wyjście obwodu: co mierzymy i gdzie.
public sealed record CircuitOutput(OutputKind Kind, string? Part, int Plus = 0, int Minus = 0)
{
    /// <summary>The voltage of a part, e.g. u_C.</summary>
    // Napięcie na elemencie.
    public static CircuitOutput VoltageOf(string part) => new(OutputKind.PartVoltage, part);

    /// <summary>The current of a part, e.g. i_L.</summary>
    // Prąd elementu.
    public static CircuitOutput CurrentOf(string part) => new(OutputKind.PartCurrent, part);

    /// <summary>The voltage between two nodes.</summary>
    // Napięcie między węzłami.
    public static CircuitOutput Between(int plus, int minus) => new(OutputKind.NodeVoltage, null, plus, minus);

    /// <summary>The name of the output as in the classes: u_C1, i_L, u_23.</summary>
    // Nazwa wyjścia do wyświetlania.
    public string Label => Kind switch
    {
        // u z nazwą elementu.
        OutputKind.PartVoltage => $"u_{Part}",
        // i z nazwą elementu.
        OutputKind.PartCurrent => $"i_{Part}",
        // u z numerami węzłów.
        _ => $"u_{Plus}{Minus}",
    };
}
