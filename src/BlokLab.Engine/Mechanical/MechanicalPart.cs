// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// A part of a mechanical system (MEC-002, docs/MATH.md §14.1): a spring, a damper or a mass, with its name and value (a number or
/// a symbol such as k, b, m). The points are named; the wall is the point „0”.
/// </summary>
// Element układu mechanicznego (wspólna klasa bazowa sprężyny, tłumika i masy).
public abstract record MechanicalPart
{
    /// <summary>Creates a part with its name and value.</summary>
    // Konstruktor wspólny.
    protected MechanicalPart(string name, RationalFunction value)
    {
        // Nazwa musi być podana.
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        // Wartość musi być podana.
        ArgumentNullException.ThrowIfNull(value);
        // Nazwa.
        Name = name;
        // Wartość.
        Value = value;
    }

    /// <summary>The name, e.g. k, b1, m2.</summary>
    // Nazwa elementu.
    public string Name { get; init; }

    /// <summary>The value: a number or an expression of symbols.</summary>
    // Wartość elementu.
    public RationalFunction Value { get; init; }

    /// <summary>The Polish name of the kind, e.g. „sprężyna”.</summary>
    // Polska nazwa rodzaju (każdy rodzaj podaje swoją).
    public abstract string KindName { get; }

    /// <summary>The points the part touches.</summary>
    // Punkty, których dotyka element.
    public abstract ImmutableArray<string> Points { get; }

    /// <summary>True when the part touches the point.</summary>
    // Czy element dotyka punktu.
    public bool Touches(string point) => Points.Contains(point, StringComparer.Ordinal);
}
