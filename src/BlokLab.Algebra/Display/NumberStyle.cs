// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>How a <see cref="MathNode.Number"/> is written.</summary>
// Typ wyliczeniowy: jak zapisać liczbę.
public enum NumberStyle
{
    /// <summary>An integer, or a fraction <c>a/b</c> for a non-integer (exact; the default).</summary>
    // Ułamek a/b (domyślnie, dokładnie).
    Fraction,

    /// <summary>A decimal such as <c>0,5</c> or <c>2,75</c>, as the user typed it (only for values with a finite decimal expansion).</summary>
    // Ułamek dziesiętny, np. 0,5 (gdy rozwinięcie jest skończone).
    Decimal,
}
