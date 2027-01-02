// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>A mass m at a point: m·ẍ = ΣF.</summary>
// Masa w punkcie (dziedziczy po elemencie układu).
public sealed record MassPart : MechanicalPart
{
    /// <summary>Creates a mass at a point.</summary>
    // Konstruktor.
    public MassPart(string name, string at, RationalFunction value)
        : base(name, value)
    {
        // Punkt musi być podany.
        ArgumentException.ThrowIfNullOrWhiteSpace(at);
        // Punkt.
        At = at;
    }

    /// <summary>The point of the mass.</summary>
    // Punkt masy.
    public string At { get; init; }

    /// <inheritdoc/>
    // Nazwa rodzaju.
    public override string KindName => "masa";

    /// <inheritdoc/>
    // Jeden punkt.
    public override ImmutableArray<string> Points => [At];
}
