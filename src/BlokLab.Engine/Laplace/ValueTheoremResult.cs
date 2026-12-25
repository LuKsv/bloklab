// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>The outcome of the initial or the final value theorem.</summary>
/// <param name="Applicable">True when the theorem may be used, false when it must not, null when a parameter prevents deciding.</param>
/// <param name="Value">The limit (a number or a function of the parameters), or null when it does not exist or is unlimited.</param>
/// <param name="Reason">A Polish explanation when the theorem is not applicable, when it cannot be decided or when the limit is unlimited; otherwise null.</param>
// Wynik twierdzenia: czy działa, wartość, powód.
public sealed record ValueTheoremResult(bool? Applicable, RationalFunction? Value, string? Reason);
