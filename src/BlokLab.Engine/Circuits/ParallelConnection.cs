// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>Two one-ports in parallel: <c>Z = Z₁·Z₂/(Z₁ + Z₂)</c>.</summary>
/// <param name="Left">The first element.</param>
/// <param name="Right">The second element.</param>
// Połączenie równoległe dwóch elementów (dziedziczy po CircuitElement).
public sealed record ParallelConnection(CircuitElement Left, CircuitElement Right) : CircuitElement
{
    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The impedances sum to zero, so the parallel connection is not defined.</exception>
    // Impedancja Z₁Z₂/(Z₁ + Z₂).
    public override RationalFunction Impedance
    {
        // Liczymy przy odczycie.
        get
        {
            // Suma impedancji.
            RationalFunction sum = Left.Impedance + Right.Impedance;
            // Suma zero to błąd.
            return sum.IsZero
                ? throw new ArgumentException($"Połączenie równoległe „{Describe()}” ma sumę impedancji równą zero, więc jego impedancja nie jest określona.")
                : Left.Impedance * Right.Impedance / sum;
        }
    }

    /// <inheritdoc/>
    // Opis z symbolem ‖.
    public override string Describe() => $"{Part(Left)} ‖ {Part(Right)}";

    // Część w nawiasie, gdy złożona.
    private static string Part(CircuitElement element) => element is SeriesConnection or ParallelConnection ? $"({element.Describe()})" : element.Describe();
}
