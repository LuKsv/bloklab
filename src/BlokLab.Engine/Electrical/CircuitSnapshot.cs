// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The drawing of a solution step in the electrical department (ELE-004): the circuit, in the operator form (impedances
/// Z = R, sL, 1/(sC) and the transform E(s)) or in the time form, with the parts to mark.
/// </summary>
/// <param name="Circuit">The circuit to draw.</param>
/// <param name="Operator">True for the operator circuit.</param>
/// <param name="Marked">The names of the parts the step talks about, separated by commas (empty for none).</param>
// Rysunek kroku: obwód (operatorowy albo w czasie) i wyróżnione elementy.
public sealed record CircuitSnapshot(Circuit Circuit, bool Operator, string Marked = "")
{
    /// <summary>The names of the marked parts.</summary>
    // Nazwy wyróżnionych elementów.
    public IReadOnlyList<string> MarkedParts => Marked.Length == 0 ? [] : Marked.Split(',');
}
