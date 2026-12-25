// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>One element of a circuit as a branch between two nodes.</summary>
/// <param name="Name">The name of the element (for example R1).</param>
/// <param name="NodeA">Number of the first node (0 is the ground).</param>
/// <param name="NodeB">Number of the second node.</param>
/// <param name="Admittance">The admittance <c>Y(s)</c> of the element.</param>
// Gałąź obwodu między dwoma węzłami z admitancją.
public sealed record CircuitBranch(string Name, int NodeA, int NodeB, RationalFunction Admittance);
