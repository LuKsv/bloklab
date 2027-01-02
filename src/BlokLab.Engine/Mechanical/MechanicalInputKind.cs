// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>What the input of a mechanical system sets.</summary>
// Rodzaj wejścia układu mechanicznego.
public enum MechanicalInputKind
{
    /// <summary>The displacement of a point, x(t).</summary>
    // Przemieszczenie punktu.
    Displacement,

    /// <summary>The velocity of a point, u(t).</summary>
    // Prędkość punktu.
    Velocity,

    /// <summary>A force at a point, F(t).</summary>
    // Siła w punkcie.
    Force,
}
