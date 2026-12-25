// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>Two one-ports in series: the impedances add up.</summary>
/// <param name="Left">The first element.</param>
/// <param name="Right">The second element.</param>
// Połączenie szeregowe dwóch elementów (dziedziczy po CircuitElement).
public sealed record SeriesConnection(CircuitElement Left, CircuitElement Right) : CircuitElement
{
    /// <inheritdoc/>
    // Impedancja Z₁ + Z₂.
    public override RationalFunction Impedance => Left.Impedance + Right.Impedance;

    /// <inheritdoc/>
    // Opis z plusem.
    public override string Describe() => $"{Part(Left)} + {Part(Right)}";

    // Część równoległa w nawiasie.
    private static string Part(CircuitElement element) => element is ParallelConnection ? $"({element.Describe()})" : element.Describe();
}
