// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The transfers of one input → output pair in two diagrams.</summary>
/// <param name="InputName">Name of the input.</param>
/// <param name="OutputName">Name of the output.</param>
/// <param name="First">Transfer in the first diagram, or null when its system is singular.</param>
/// <param name="Second">Transfer in the second diagram, or null when its system is singular.</param>
// Porównanie pary wejście–wyjście w dwóch schematach.
public sealed record PairComparison(string InputName, string OutputName, RationalFunction? First, RationalFunction? Second)
{
    /// <summary>Whether both transfers are the same function (compared as functions, not as text).</summary>
    // Czy równe.
    public bool IsEquivalent => Equals(First, Second);
}
