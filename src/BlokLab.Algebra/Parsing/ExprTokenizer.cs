using System.Diagnostics.CodeAnalysis;

namespace BlokLab.Algebra.Parsing;

/// <summary>
/// Splits a formula into <see cref="Token"/>s: numbers (decimal point or comma between digits), symbols by the name rules
/// of docs/DSL.md §3 (one letter per symbol, so <c>Gp</c> is <c>G</c>, <c>p</c> and <c>G1G2</c> is <c>G1</c>, <c>G2</c>),
/// operators <c>+ - * / ^</c> with their Unicode forms (<c>−</c>, <c>·</c>, <c>×</c>), superscript exponents (<c>²</c>, <c>³</c>, …)
/// and parentheses. Whitespace separates tokens and is otherwise ignored.
/// </summary>
public static class ExprTokenizer
{
    private const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    /// <summary>Tokenizes <paramref name="text"/>; on failure returns the first error (Polish message with a hint).</summary>
    public static bool TryTokenize(
        string text,
        [NotNullWhen(true)] out IReadOnlyList<Token>? tokens,
        [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        var result = new List<Token>();
        tokens = null;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (char.IsAsciiDigit(c))
            {
                if (!TryReadNumber(text, ref i, result, out error))
                {
                    return false;
                }
            }
            else if (Symbol.IsLetter(c))
            {
                if (!TryReadSymbol(text, ref i, result, out error))
                {
                    return false;
                }
            }
            else if (SuperscriptDigits.Contains(c, StringComparison.Ordinal))
            {
                int start = i;
                while (i < text.Length && SuperscriptDigits.Contains(text[i], StringComparison.Ordinal))
                {
                    i++;
                }

                string superscript = text[start..i];
                string digits = string.Concat(superscript.Select(d => (char)('0' + SuperscriptDigits.IndexOf(d, StringComparison.Ordinal))));
                result.Add(new Token(TokenKind.Caret, start, superscript));
                result.Add(new Token(TokenKind.Number, start, superscript, BigRational.Parse(digits)));
            }
            else if (OperatorKind(c) is TokenKind kind)
            {
                result.Add(new Token(kind, i, c.ToString()));
                i++;
            }
            else
            {
                error = new ParseError(i, UnexpectedCharacterMessage(c));
                return false;
            }
        }

        tokens = result;
        error = null;
        return true;
    }

    private static TokenKind? OperatorKind(char c) => c switch
    {
        '+' => TokenKind.Plus,
        '-' or '−' => TokenKind.Minus,
        '*' or '·' or '×' => TokenKind.Times,
        '/' => TokenKind.Divide,
        '^' => TokenKind.Caret,
        '(' => TokenKind.LeftParenthesis,
        ')' => TokenKind.RightParenthesis,
        _ => null,
    };

    // Digits, optionally one decimal separator ('.' or ',') followed by digits.
    private static bool TryReadNumber(string text, ref int i, List<Token> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        int start = i;
        SkipDigits(text, ref i);
        if (IsSeparatorBeforeDigit(text, i))
        {
            i++;
            SkipDigits(text, ref i);
            if (IsSeparatorBeforeDigit(text, i))
            {
                error = new ParseError(i, $"Liczba „{text[start..FindNumberEnd(text, i)]}” ma więcej niż jeden przecinek dziesiętny.");
                return false;
            }
        }

        string number = text[start..i];
        tokens.Add(new Token(TokenKind.Number, start, number, BigRational.Parse(number)));
        error = null;
        return true;
    }

    // A letter, digits, optionally '_' and a subscript of letters and digits (docs/DSL.md §3).
    private static bool TryReadSymbol(string text, ref int i, List<Token> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        int start = i;
        i++;
        SkipDigits(text, ref i);
        if (i < text.Length && text[i] == '_')
        {
            i++;
            int subscriptStart = i;
            while (i < text.Length && (Symbol.IsLetter(text[i]) || char.IsAsciiDigit(text[i])))
            {
                i++;
            }

            if (i == subscriptStart)
            {
                error = new ParseError(i - 1, $"Po znaku „_” w nazwie „{text[start..i]}” musi stać indeks z liter lub cyfr, np. K_p.");
                return false;
            }
        }

        string name = text[start..i];
        if (!Symbol.TryCreate(name, out Symbol? symbol, out string? message))
        {
            error = new ParseError(start, message);
            return false;
        }

        tokens.Add(new Token(TokenKind.Symbol, start, name, Symbol: symbol));
        error = null;
        return true;
    }

    private static void SkipDigits(string text, ref int i)
    {
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            i++;
        }
    }

    private static bool IsSeparatorBeforeDigit(string text, int i) =>
        i + 1 < text.Length && text[i] is '.' or ',' && char.IsAsciiDigit(text[i + 1]);

    private static int FindNumberEnd(string text, int i)
    {
        while (i < text.Length && (char.IsAsciiDigit(text[i]) || text[i] is '.' or ','))
        {
            i++;
        }

        return i;
    }

    private static string UnexpectedCharacterMessage(char c) => c switch
    {
        '.' or ',' => $"Znak „{c}” może stać tylko między cyframi liczby, np. 0,5 albo 2.75.",
        '_' => "Znak „_” może stać tylko w nazwie, przed indeksem, np. K_p.",
        _ when char.IsLetter(c) => $"Litera „{c}” nie może być w nazwie. Używaj liter łacińskich bez polskich znaków albo greckich, np. G1, K_p, ω_n.",
        _ => $"Nieoczekiwany znak „{c}”. We wzorze mogą być liczby, nazwy (np. G1, K_p), działania + − * / ^ i nawiasy.",
    };
}
