namespace BlokLab.Engine.Solutions;

/// <summary>Whether a formula is placed within a sentence or on its own line.</summary>
public enum MathDisplayMode
{
    /// <summary>The formula flows with surrounding text.</summary>
    Inline,

    /// <summary>The formula occupies its own line.</summary>
    Block,
}
