// Biblioteki: niezmienne tablice i symbole.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>The values of one parameter for which a system is asymptotically stable, as a union of open intervals.</summary>
/// <param name="Parameter">The parameter (usually K).</param>
/// <param name="Intervals">The intervals from the lowest; empty when no value of the parameter gives a stable system.</param>
// Warunki stabilności na parametr: suma przedziałów.
public sealed record ParameterConditions(Symbol Parameter, ImmutableArray<ParameterInterval> Intervals)
{
    /// <summary>Whether every end is an exact fraction (otherwise some are approximations marked with ≈).</summary>
    // Czy wszystkie granice są dokładne.
    public bool IsExact => Intervals.All(interval => (interval.Lower?.Exact is not null || interval.Lower is null) && (interval.Upper?.Exact is not null || interval.Upper is null));

    /// <summary>Whether no value of the parameter makes the system stable.</summary>
    // Czy brak przedziałów.
    public bool IsEmpty => Intervals.IsEmpty;

    /// <summary>Whether <paramref name="value"/> lies in the set.</summary>
    // Czy wartość spełnia warunki.
    public bool Contains(double value) => Intervals.Any(interval =>
        (interval.Lower is null || value > interval.Lower.Value) && (interval.Upper is null || value < interval.Upper.Value));

    /// <summary>The set in words and symbols: <c>0 &lt; K &lt; 6</c>, or the pieces joined with „lub”, or „brak takich K”.</summary>
    // Warunki jako tekst.
    public string Text() => IsEmpty
        ? $"brak takich {Parameter.Name}"
        : string.Join(" lub ", Intervals.Select(interval => interval.Text(Parameter.Name)));
}
