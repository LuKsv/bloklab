namespace BlokLab.Engine.Diagrams;

/// <summary>How big a block is drawn; the sizes are in whole grid units, so ports of every size lie on the grid.</summary>
public enum BlockSize
{
    /// <summary>4 × 2 grid units, for short names.</summary>
    Small,

    /// <summary>6 × 4 grid units (the size every new block has).</summary>
    Normal,

    /// <summary>10 × 6 grid units, for long formulas.</summary>
    Large,
}
