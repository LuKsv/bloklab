namespace BlokLab.Algebra.Parsing;

/// <summary>Kind of a <see cref="Token"/> of a formula.</summary>
public enum TokenKind
{
    /// <summary>A number such as <c>2</c>, <c>0,5</c> or <c>1.25</c>.</summary>
    Number,

    /// <summary>A symbol such as <c>G1</c>, <c>K_p</c> or <c>s</c>.</summary>
    Symbol,

    /// <summary><c>+</c></summary>
    Plus,

    /// <summary><c>-</c> or <c>−</c> (U+2212).</summary>
    Minus,

    /// <summary><c>*</c>, <c>·</c> or <c>×</c>.</summary>
    Times,

    /// <summary><c>/</c></summary>
    Divide,

    /// <summary><c>^</c>; a superscript such as <c>²</c> gives <see cref="Caret"/> followed by a <see cref="Number"/>.</summary>
    Caret,

    /// <summary><c>(</c></summary>
    LeftParenthesis,

    /// <summary><c>)</c></summary>
    RightParenthesis,
}
