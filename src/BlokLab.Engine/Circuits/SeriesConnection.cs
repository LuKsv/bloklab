using BlokLab.Algebra;

namespace BlokLab.Engine.Circuits;

/// <summary>Two one-ports in series: the impedances add up.</summary>
/// <param name="Left">The first element.</param>
/// <param name="Right">The second element.</param>
public sealed record SeriesConnection(CircuitElement Left, CircuitElement Right) : CircuitElement
{
    /// <inheritdoc/>
    public override RationalFunction Impedance => Left.Impedance + Right.Impedance;

    /// <inheritdoc/>
    public override string Describe() => $"{Part(Left)} + {Part(Right)}";

    private static string Part(CircuitElement element) => element is ParallelConnection ? $"({element.Describe()})" : element.Describe();
}
