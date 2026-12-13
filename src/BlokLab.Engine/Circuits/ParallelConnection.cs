using BlokLab.Algebra;

namespace BlokLab.Engine.Circuits;

/// <summary>Two one-ports in parallel: <c>Z = Z₁·Z₂/(Z₁ + Z₂)</c>.</summary>
/// <param name="Left">The first element.</param>
/// <param name="Right">The second element.</param>
public sealed record ParallelConnection(CircuitElement Left, CircuitElement Right) : CircuitElement
{
    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The impedances sum to zero, so the parallel connection is not defined.</exception>
    public override RationalFunction Impedance
    {
        get
        {
            RationalFunction sum = Left.Impedance + Right.Impedance;
            return sum.IsZero
                ? throw new ArgumentException($"Połączenie równoległe „{Describe()}” ma sumę impedancji równą zero, więc jego impedancja nie jest określona.")
                : Left.Impedance * Right.Impedance / sum;
        }
    }

    /// <inheritdoc/>
    public override string Describe() => $"{Part(Left)} ‖ {Part(Right)}";

    private static string Part(CircuitElement element) => element is SeriesConnection or ParallelConnection ? $"({element.Describe()})" : element.Describe();
}
