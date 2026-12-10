namespace BlokLab.Engine.Criteria;

/// <summary>An open interval of the parameter; a missing end means no limit on that side.</summary>
/// <param name="Lower">The lower end (excluded), or null for −∞.</param>
/// <param name="Upper">The upper end (excluded), or null for +∞.</param>
public sealed record ParameterInterval(ParameterBound? Lower, ParameterBound? Upper)
{
    /// <summary>The interval written for <paramref name="name"/>: <c>0 &lt; K &lt; 6</c>, <c>K &gt; 2</c>, <c>K &lt; −1</c>.</summary>
    public string Text(string name) => (Lower, Upper) switch
    {
        (not null, not null) => $"{Lower.Text()} < {name} < {Upper.Text()}",
        (not null, null) => $"{name} > {Lower.Text()}",
        (null, not null) => $"{name} < {Upper.Text()}",
        _ => $"{name} dowolne",
    };
}
