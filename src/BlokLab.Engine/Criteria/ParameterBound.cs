// Biblioteki: formatowanie liczb i ułamki.
using System.Globalization;
using BlokLab.Algebra;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>An end of an interval of the parameter: an exact fraction when the root is rational, otherwise an approximation.</summary>
/// <param name="Value">The value as a number (for ordering and sampling).</param>
/// <param name="Exact">The exact value, or null when <paramref name="Value"/> is an approximation.</param>
// Granica przedziału: wartość przybliżona i (gdy jest) dokładna.
public sealed record ParameterBound(double Value, BigRational? Exact)
{
    /// <summary>The bound as text with a decimal comma: <c>6</c>, <c>1/2</c>, <c>≈2,449</c>.</summary>
    // Tekst: ułamek dokładny albo ≈ liczba.
    public string Text() => Exact is { } exact
        ? exact.Denominator.IsOne ? exact.Numerator.ToString(CultureInfo.InvariantCulture) : $"{exact.Numerator}/{exact.Denominator}"
        : "≈" + Value.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',');
}
