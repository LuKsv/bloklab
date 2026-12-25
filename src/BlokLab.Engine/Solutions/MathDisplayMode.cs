// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>Whether a formula is placed within a sentence or on its own line.</summary>
// Sposób pokazania wzoru w tekście.
public enum MathDisplayMode
{
    /// <summary>The formula flows with surrounding text.</summary>
    // W linii tekstu.
    Inline,

    /// <summary>The formula occupies its own line.</summary>
    // W osobnym wierszu.
    Block,
}
