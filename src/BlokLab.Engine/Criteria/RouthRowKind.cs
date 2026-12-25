// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>How a row of the Routh table came about.</summary>
// Rodzaj wiersza tablicy Routha.
public enum RouthRowKind
{
    /// <summary>Computed from the two rows above.</summary>
    // Zwykły.
    Normal,

    /// <summary>The first element came out zero and was replaced by the small positive ε (the ε method).</summary>
    // Z zerem zastąpionym przez ε.
    EpsilonReplaced,

    /// <summary>The row was all zero and was replaced by the coefficients of the derivative of the auxiliary polynomial.</summary>
    // Z pochodnej wielomianu pomocniczego.
    AuxiliaryDerivative,
}
