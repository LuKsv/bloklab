// Biblioteki: algebra.
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The output: the displacement or the velocity of <see cref="Target"/> (a point), the angle φ = y/l of a rod at the point
/// <see cref="Target"/> with the arm <see cref="Arm"/>, or the force in the part <see cref="Target"/>.
/// </summary>
// Wyjście układu: rodzaj, punkt albo element i ramię pręta.
public sealed record MechanicalOutput(MechanicalOutputKind Kind, string Target, RationalFunction? Arm = null)
{
    /// <summary>The displacement of a point.</summary>
    // Przemieszczenie punktu.
    public static MechanicalOutput DisplacementOf(string point) => new(MechanicalOutputKind.Displacement, point);

    /// <summary>The velocity of a point.</summary>
    // Prędkość punktu.
    public static MechanicalOutput VelocityOf(string point) => new(MechanicalOutputKind.Velocity, point);

    /// <summary>The angle of a rod at a point with an arm.</summary>
    // Kąt pręta.
    public static MechanicalOutput AngleAt(string point, RationalFunction arm) => new(MechanicalOutputKind.Angle, point, arm);

    /// <summary>The force in a part.</summary>
    // Siła w elemencie.
    public static MechanicalOutput ForceIn(string part) => new(MechanicalOutputKind.Force, part);

    /// <summary>The name of the output signal: y, v_h, φ, F_k.</summary>
    // Nazwa sygnału wyjścia.
    public string Label => Kind switch
    {
        // Przemieszczenie: nazwa punktu.
        MechanicalOutputKind.Displacement => Target,
        // Prędkość punktu (jedno v dla zwykłej nazwy).
        MechanicalOutputKind.Velocity => "v_" + Target,
        // Kąt.
        MechanicalOutputKind.Angle => "φ",
        // Siła w elemencie.
        _ => "F_" + Target,
    };

    /// <summary>The notation of the output, e.g. y, v(h), φ(y, l), F(k).</summary>
    // Zapis wyjścia.
    public string Notation => Kind switch
    {
        // Przemieszczenie.
        MechanicalOutputKind.Displacement => Target,
        // Prędkość.
        MechanicalOutputKind.Velocity => $"v({Target})",
        // Kąt z ramieniem.
        MechanicalOutputKind.Angle => $"φ({Target}, {Arm})",
        // Siła.
        _ => $"F({Target})",
    };
}
