// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// A part between two points (a spring or a damper). Its force is F = Z(s)·(X(Right) − X(Left)) in the s domain, positive when
/// the part is stretched; <see cref="Coefficient"/> gives Z(s) (k for a spring, b·s for a damper).
/// </summary>
// Element między dwoma punktami (sprężyna albo tłumik).
public abstract record TwoPointPart : MechanicalPart
{
    /// <summary>Creates a part between the left and the right point.</summary>
    // Konstruktor: nazwa, punkty i wartość.
    protected TwoPointPart(string name, string left, string right, RationalFunction value)
        : base(name, value)
    {
        // Lewy punkt musi być podany.
        ArgumentException.ThrowIfNullOrWhiteSpace(left);
        // Prawy też.
        ArgumentException.ThrowIfNullOrWhiteSpace(right);
        // Lewy punkt.
        Left = left;
        // Prawy punkt.
        Right = right;
    }

    /// <summary>The left point (the first in the notation).</summary>
    // Lewy punkt.
    public string Left { get; init; }

    /// <summary>The right point (the second in the notation).</summary>
    // Prawy punkt.
    public string Right { get; init; }

    /// <inheritdoc/>
    // Oba punkty.
    public override ImmutableArray<string> Points => [Left, Right];

    /// <summary>The factor Z(s) of the force: k for a spring, b·s for a damper.</summary>
    // Współczynnik siły w dziedzinie s (każdy rodzaj podaje swój).
    public abstract RationalFunction Coefficient { get; }

    /// <summary>The order of the derivative of the stretch in the force: 0 for a spring, 1 for a damper.</summary>
    // Rząd pochodnej wydłużenia w sile.
    public abstract int Order { get; }

    /// <summary>The other point of the part, seen from <paramref name="point"/>.</summary>
    // Drugi koniec elementu.
    public string Other(string point) => string.Equals(point, Left, StringComparison.Ordinal) ? Right : Left;
}
