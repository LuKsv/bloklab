namespace BlokLab.Web.State;

/// <summary>Highlight colours of docs/UX.md §3; each also changes line width or dashing, not only colour.</summary>
public enum HighlightStyle
{
    /// <summary>New element (green, thick outline).</summary>
    New,

    /// <summary>Element being replaced (red, dashed, translucent).</summary>
    Replaced,

    /// <summary>Element affected by a change (amber).</summary>
    Affected,

    /// <summary>Mason path or loop (blue).</summary>
    Path,
}
