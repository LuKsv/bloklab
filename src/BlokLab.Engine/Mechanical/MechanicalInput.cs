// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>The input: the displacement or the velocity of a point, or a force at a point; <see cref="Name"/> is the name of the signal.</summary>
// Wejście układu: rodzaj, punkt i nazwa sygnału.
public sealed record MechanicalInput(MechanicalInputKind Kind, string Point, string Name)
{
    /// <summary>True when the input sets the motion of the point (displacement or velocity).</summary>
    // Czy wejście zadaje ruch punktu.
    public bool SetsMotion => Kind != MechanicalInputKind.Force;

    /// <summary>The notation of the input, e.g. x, v(u), F(h).</summary>
    // Zapis wejścia.
    public string Notation => Kind switch
    {
        // Przemieszczenie: sama nazwa punktu.
        MechanicalInputKind.Displacement => Point,
        // Prędkość punktu.
        MechanicalInputKind.Velocity => $"v({Point})",
        // Siła w punkcie (nazwa siły przed nawiasem).
        _ => $"{Name}({Point})",
    };
}
