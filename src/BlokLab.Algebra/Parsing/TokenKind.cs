// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>Kind of a <see cref="Token"/> of a formula.</summary>
// Wyliczenie: rodzaje tokenów.
public enum TokenKind
{
    /// <summary>A number such as <c>2</c>, <c>0,5</c> or <c>1.25</c>.</summary>
    // Liczba.
    Number,

    /// <summary>A symbol such as <c>G1</c>, <c>K_p</c> or <c>s</c>.</summary>
    // Symbol.
    Symbol,

    /// <summary><c>+</c></summary>
    // Plus.
    Plus,

    /// <summary><c>-</c> or <c>−</c> (U+2212).</summary>
    // Minus.
    Minus,

    /// <summary><c>*</c>, <c>·</c> or <c>×</c>.</summary>
    // Razy.
    Times,

    /// <summary><c>/</c></summary>
    // Dzielenie.
    Divide,

    /// <summary><c>^</c>; a superscript such as <c>²</c> gives <see cref="Caret"/> followed by a <see cref="Number"/>.</summary>
    // Daszek potęgi (też indeks górny ²).
    Caret,

    /// <summary><c>(</c></summary>
    // Nawias otwierający.
    LeftParenthesis,

    /// <summary><c>)</c></summary>
    // Nawias zamykający.
    RightParenthesis,
}
