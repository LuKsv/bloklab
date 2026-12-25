// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>An open interval of the parameter; a missing end means no limit on that side.</summary>
/// <param name="Lower">The lower end (excluded), or null for −∞.</param>
/// <param name="Upper">The upper end (excluded), or null for +∞.</param>
// Przedział otwarty parametru (granice mogą być nieskończone).
public sealed record ParameterInterval(ParameterBound? Lower, ParameterBound? Upper)
{
    /// <summary>The interval written for <paramref name="name"/>: <c>0 &lt; K &lt; 6</c>, <c>K &gt; 2</c>, <c>K &lt; −1</c>.</summary>
    // Przedział jako tekst.
    public string Text(string name) => (Lower, Upper) switch
    {
        // Obie granice.
        (not null, not null) => $"{Lower.Text()} < {name} < {Upper.Text()}",
        // Tylko dolna.
        (not null, null) => $"{name} > {Lower.Text()}",
        // Tylko górna.
        (null, not null) => $"{name} < {Upper.Text()}",
        // Bez granic.
        _ => $"{name} dowolne",
    };
}
