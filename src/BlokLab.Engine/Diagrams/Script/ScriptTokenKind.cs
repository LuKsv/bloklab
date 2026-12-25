// Przestrzeń nazw BlokScript (tekstowy zapis schematu).
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Lexical categories in BlokScript source.</summary>
// Wyliczenie: rodzaj kawałka tekstu (tokenu).
public enum ScriptTokenKind
{
    /// <summary>A canonicalized language keyword.</summary>
    // Słowo kluczowe.
    Keyword,

    /// <summary>An element or symbol name.</summary>
    // Nazwa.
    Name,

    /// <summary>A bracketed expression, without its square brackets.</summary>
    // Wyrażenie w nawiasach kwadratowych.
    BracketExpression,

    /// <summary>An integer or decimal number.</summary>
    // Liczba.
    Number,

    /// <summary>ASCII or Unicode signal arrow.</summary>
    // Strzałka „->”.
    Arrow,

    /// <summary>Plus sign.</summary>
    // Plus.
    Plus,

    /// <summary>Minus sign, ASCII or Unicode.</summary>
    // Minus.
    Minus,

    /// <summary>Equals sign.</summary>
    // Znak równości.
    Equals,

    /// <summary>Comma.</summary>
    // Przecinek.
    Comma,

    /// <summary>Colon.</summary>
    // Dwukropek.
    Colon,

    /// <summary>At sign before a position.</summary>
    // Małpa „@”.
    At,

    /// <summary>Slash in an expected transfer pair.</summary>
    // Ukośnik.
    Slash,

    /// <summary>Instruction separator.</summary>
    // Średnik.
    Semicolon,

    /// <summary>End of source line.</summary>
    // Koniec linii.
    NewLine,

    /// <summary>End of input.</summary>
    // Koniec tekstu.
    End,

    /// <summary>A character reserved for statement text or expression syntax.</summary>
    // Inny znak.
    Other,
}
