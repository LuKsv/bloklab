// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>The blocks of the solution of a differential equation in the order of docs/STYL.md §2 (LRR-019).</summary>
// Bloki rozwiązania równania różniczkowego w kolejności z zajęć.
public enum OdeBlock
{
    /// <summary>„Dane”: the equation and the conditions (with the ordering of the equation).</summary>
    // Dane.
    Given,

    /// <summary>„Rozpiszemy każdy element po kolei”: the transform of every term.</summary>
    // Transformaty elementów.
    Elements,

    /// <summary>„Równanie w s”.</summary>
    // Równanie w dziedzinie s.
    EquationInS,

    /// <summary>„X(s)”: the transform of the unknown.</summary>
    // Wyznaczenie X(s).
    Transform,

    /// <summary>„Proste części”: the partial fractions.</summary>
    // Ułamki proste.
    Fractions,

    /// <summary>„Transformata odwrotna” of every part.</summary>
    // Transformata odwrotna.
    Inverse,

    /// <summary>„Wynik”.</summary>
    // Wynik.
    Result,

    /// <summary>„Uwagi”.</summary>
    // Uwagi.
    Notes,

    /// <summary>„Sprawdzenie”.</summary>
    // Sprawdzenie.
    Check,
}
