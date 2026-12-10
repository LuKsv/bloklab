namespace BlokLab.Engine.Numeric;

/// <summary>What a row of the value panel stands for.</summary>
public enum ValueKind
{
    /// <summary>A block of the diagram (<c>G1</c>).</summary>
    Block,

    /// <summary>A parameter used in values (<c>K_p</c>) that is not a block.</summary>
    Parameter,
}
