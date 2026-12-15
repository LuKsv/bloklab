namespace BlokLab.Algebra.Display;

/// <summary>What a <see cref="MathNode.Highlight"/> marks.</summary>
public enum HighlightKind
{
    /// <summary>A part that appeared in this step.</summary>
    New,

    /// <summary>A part that was replaced in this step.</summary>
    Replaced,

    /// <summary>A part to which the reader should pay attention.</summary>
    Note,
}
