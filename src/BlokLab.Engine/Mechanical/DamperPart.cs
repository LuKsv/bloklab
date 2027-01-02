// Biblioteki: algebra.
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>A damper b between two points: F = b·(ẋ_right − ẋ_left).</summary>
// Tłumik (dziedziczy po elemencie dwupunktowym).
public sealed record DamperPart : TwoPointPart
{
    /// <summary>Creates a damper.</summary>
    // Konstruktor.
    public DamperPart(string name, string left, string right, RationalFunction value)
        : base(name, left, right, value)
    {
    }

    /// <inheritdoc/>
    // Nazwa rodzaju.
    public override string KindName => "tłumik";

    /// <inheritdoc/>
    // Siła tłumika: b·s razy wydłużenie.
    public override RationalFunction Coefficient => Value * RationalFunction.Of(Symbol.S);

    /// <inheritdoc/>
    // Pierwsza pochodna.
    public override int Order => 1;
}
