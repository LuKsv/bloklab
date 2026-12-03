namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Lexical categories in BlokScript source.</summary>
public enum ScriptTokenKind
{
    /// <summary>A canonicalized language keyword.</summary>
    Keyword,

    /// <summary>An element or symbol name.</summary>
    Name,

    /// <summary>A bracketed expression, without its square brackets.</summary>
    BracketExpression,

    /// <summary>An integer or decimal number.</summary>
    Number,

    /// <summary>ASCII or Unicode signal arrow.</summary>
    Arrow,

    /// <summary>Plus sign.</summary>
    Plus,

    /// <summary>Minus sign, ASCII or Unicode.</summary>
    Minus,

    /// <summary>Equals sign.</summary>
    Equals,

    /// <summary>Comma.</summary>
    Comma,

    /// <summary>Colon.</summary>
    Colon,

    /// <summary>At sign before a position.</summary>
    At,

    /// <summary>Slash in an expected transfer pair.</summary>
    Slash,

    /// <summary>Instruction separator.</summary>
    Semicolon,

    /// <summary>End of source line.</summary>
    NewLine,

    /// <summary>End of input.</summary>
    End,

    /// <summary>A character reserved for statement text or expression syntax.</summary>
    Other,
}
