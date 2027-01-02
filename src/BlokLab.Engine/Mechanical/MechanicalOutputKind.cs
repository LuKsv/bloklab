// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>What the output of a mechanical system is.</summary>
// Rodzaj wyjścia układu mechanicznego.
public enum MechanicalOutputKind
{
    /// <summary>The displacement of a point.</summary>
    // Przemieszczenie punktu.
    Displacement,

    /// <summary>The velocity of a point.</summary>
    // Prędkość punktu.
    Velocity,

    /// <summary>The angle of a rod φ = y/l at a point y at the arm l (small angles).</summary>
    // Kąt pręta.
    Angle,

    /// <summary>The force in a spring or a damper.</summary>
    // Siła w elemencie.
    Force,
}
