namespace BlokLab.Engine.Criteria;

/// <summary>How a row of the Routh table came about.</summary>
public enum RouthRowKind
{
    /// <summary>Computed from the two rows above.</summary>
    Normal,

    /// <summary>The first element came out zero and was replaced by the small positive ε (the ε method).</summary>
    EpsilonReplaced,

    /// <summary>The row was all zero and was replaced by the coefficients of the derivative of the auxiliary polynomial.</summary>
    AuxiliaryDerivative,
}
