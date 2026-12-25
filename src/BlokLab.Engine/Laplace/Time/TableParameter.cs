// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>A parameter of a table entry with its value in one term, e.g. a = −2 or ω = 3.</summary>
/// <param name="Name">The name in the table: n, a, b, ω or τ.</param>
/// <param name="Value">The value (exact, may hold parameters and roots).</param>
// Parametr pozycji tablicy, np. a = 2.
public sealed record TableParameter(string Name, RationalFunction Value);
