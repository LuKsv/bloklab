// Biblioteki: algebra.
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>A spring k between two points: F = k·(x_right − x_left).</summary>
// Sprężyna (dziedziczy po elemencie dwupunktowym).
public sealed record SpringPart : TwoPointPart
{
    /// <summary>Creates a spring.</summary>
    // Konstruktor.
    public SpringPart(string name, string left, string right, RationalFunction value)
        : base(name, left, right, value)
    {
    }

    /// <inheritdoc/>
    // Nazwa rodzaju.
    public override string KindName => "sprężyna";

    /// <inheritdoc/>
    // Siła sprężyny: k razy wydłużenie.
    public override RationalFunction Coefficient => Value;

    /// <inheritdoc/>
    // Bez pochodnej.
    public override int Order => 0;
}
