// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>The conclusion drawn from a complete Routh table of a numeric polynomial.</summary>
/// <param name="Stability">Stable, marginal or unstable.</param>
/// <param name="RightHalfPlaneRoots">The number of roots with a positive real part (the sign changes in the first column).</param>
/// <param name="ImaginaryAxisRoots">The number of roots on the imaginary axis (from the auxiliary polynomial), counted with multiplicity.</param>
/// <param name="LeftHalfPlaneRoots">The number of roots with a negative real part.</param>
/// <param name="MultipleAxisRoots">Whether a root on the imaginary axis is multiple (then the system is unstable).</param>
/// <param name="Justification">One or two Polish sentences saying why.</param>
// Werdykt Routha: stabilność, liczby pierwiastków i uzasadnienie.
public sealed record RouthVerdict(
    RouthStability Stability,
    int RightHalfPlaneRoots,
    int ImaginaryAxisRoots,
    int LeftHalfPlaneRoots,
    bool MultipleAxisRoots,
    string Justification);
