// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Highlight colours of docs/UX.md §3; each also changes line width or dashing, not only colour.</summary>
// Wyliczenie: style wyróżnienia na schemacie.
public enum HighlightStyle
{
    /// <summary>New element (green, thick outline).</summary>
    // Nowy element.
    New,

    /// <summary>Element being replaced (red, dashed, translucent).</summary>
    // Zastąpiony element.
    Replaced,

    /// <summary>Element affected by a change (amber).</summary>
    // Element dotknięty zmianą.
    Affected,

    /// <summary>Mason path or loop (blue).</summary>
    // Ścieżka albo pętla.
    Path,
}
