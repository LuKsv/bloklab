using System.Collections.Immutable;
using System.Text;

namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Splits BlokScript source into positioned tokens without interpreting statements.</summary>
public static class BlokScriptTokenizer
{
    private static readonly IReadOnlyDictionary<string, string> Keywords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["title"] = "title",
        ["inputs"] = "inputs",
        ["outputs"] = "outputs",
        ["sums"] = "sums",
        ["branches"] = "branches",
        ["blocks"] = "blocks",
        ["expect"] = "expect",
        ["flip"] = "flip",
    };

    /// <summary>Tokenizes source, preserving lines, separators, comments' boundaries and one-based positions.</summary>
    /// <exception cref="FormatException">A bracketed expression is not closed before the line ends.</exception>
    public static ImmutableArray<ScriptToken> Tokenize(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        List<ScriptToken> tokens = [];
        int index = 0;
        int line = 1;
        int column = 1;
        while (index < source.Length)
        {
            char current = source[index];
            if (current is ' ' or '\t' or '\f')
            {
                Advance(source, ref index, ref line, ref column);
                continue;
            }

            if (current == '#')
            {
                while (index < source.Length && source[index] is not ('\r' or '\n'))
                {
                    Advance(source, ref index, ref line, ref column);
                }

                continue;
            }

            if (current is '\r' or '\n')
            {
                int tokenLine = line;
                int tokenColumn = column;
                string newline = current == '\r' && index + 1 < source.Length && source[index + 1] == '\n' ? "\r\n" : current.ToString();
                Advance(source, ref index, ref line, ref column);
                if (newline.Length == 2)
                {
                    Advance(source, ref index, ref line, ref column);
                }

                tokens.Add(new ScriptToken(ScriptTokenKind.NewLine, "", tokenLine, tokenColumn));
                continue;
            }

            int start = index;
            int startLine = line;
            int startColumn = column;
            if (current == '[')
            {
                tokens.Add(ReadBracketExpression(source, ref index, ref line, ref column));
                continue;
            }

            if (IsLetter(current) || current == '_')
            {
                Advance(source, ref index, ref line, ref column);
                while (index < source.Length && (IsLetter(source[index]) || char.IsAsciiDigit(source[index]) || source[index] == '_'))
                {
                    Advance(source, ref index, ref line, ref column);
                }

                string text = source[start..index];
                string normalized = NormalizeKeyword(text);
                tokens.Add(Keywords.TryGetValue(normalized, out string? canonical)
                    ? new ScriptToken(ScriptTokenKind.Keyword, text, startLine, startColumn, canonical)
                    : new ScriptToken(ScriptTokenKind.Name, text, startLine, startColumn));
                continue;
            }

            if (char.IsAsciiDigit(current))
            {
                Advance(source, ref index, ref line, ref column);
                while (index < source.Length && char.IsAsciiDigit(source[index]))
                {
                    Advance(source, ref index, ref line, ref column);
                }

                if (index + 1 < source.Length && source[index] == '.' && char.IsAsciiDigit(source[index + 1]))
                {
                    Advance(source, ref index, ref line, ref column);
                    while (index < source.Length && char.IsAsciiDigit(source[index]))
                    {
                        Advance(source, ref index, ref line, ref column);
                    }
                }

                tokens.Add(new ScriptToken(ScriptTokenKind.Number, source[start..index], startLine, startColumn));
                continue;
            }

            if (current == '-' && index + 1 < source.Length && source[index + 1] == '>')
            {
                Advance(source, ref index, ref line, ref column);
                Advance(source, ref index, ref line, ref column);
                tokens.Add(new ScriptToken(ScriptTokenKind.Arrow, "->", startLine, startColumn));
                continue;
            }

            ScriptTokenKind? kind = current switch
            {
                '→' => ScriptTokenKind.Arrow,
                '+' => ScriptTokenKind.Plus,
                '-' or '−' => ScriptTokenKind.Minus,
                '=' => ScriptTokenKind.Equals,
                ',' => ScriptTokenKind.Comma,
                ':' => ScriptTokenKind.Colon,
                '@' => ScriptTokenKind.At,
                '/' => ScriptTokenKind.Slash,
                ';' => ScriptTokenKind.Semicolon,
                '*' or '^' or '(' or ')' or '.' or '·' or '×' => ScriptTokenKind.Other,
                _ => null,
            };
            if (kind is null)
            {
                kind = ScriptTokenKind.Other;
            }

            Advance(source, ref index, ref line, ref column);
            tokens.Add(new ScriptToken(kind.Value, source[start..index], startLine, startColumn));
        }

        tokens.Add(new ScriptToken(ScriptTokenKind.End, "", line, column));
        return [.. tokens];
    }

    private static ScriptToken ReadBracketExpression(string source, ref int index, ref int line, ref int column)
    {
        int startLine = line;
        int startColumn = column;
        int contentStart = index + 1;
        int parentheses = 0;
        Advance(source, ref index, ref line, ref column);
        while (index < source.Length && source[index] is not ('\r' or '\n'))
        {
            char current = source[index];
            if (current == '(')
            {
                parentheses++;
            }
            else if (current == ')')
            {
                parentheses = Math.Max(0, parentheses - 1);
            }
            else if (current == ']' && parentheses == 0)
            {
                string expression = source[contentStart..index];
                Advance(source, ref index, ref line, ref column);
                return new ScriptToken(ScriptTokenKind.BracketExpression, expression, startLine, startColumn);
            }

            Advance(source, ref index, ref line, ref column);
        }

        throw new FormatException($"Linia {startLine}, kolumna {startColumn}: brakuje zamykającego nawiasu kwadratowego „]” dla wartości bloku.");
    }

    private static string NormalizeKeyword(string text)
    {
        // Explicit Polish folding instead of Unicode decomposition: with InvariantGlobalization
        // (Blazor WebAssembly, CLI) string.Normalize does not decompose letters such as "ś".
        StringBuilder plain = new(text.Length);
        foreach (char character in text.ToLowerInvariant())
        {
            plain.Append(character switch
            {
                'ą' => 'a',
                'ć' => 'c',
                'ę' => 'e',
                'ł' => 'l',
                'ń' => 'n',
                'ó' => 'o',
                'ś' => 's',
                'ź' or 'ż' => 'z',
                _ => character,
            });
        }

        return plain.ToString() switch
        {
            "tytul" => "title",
            "wejscia" => "inputs",
            "wyjscia" => "outputs",
            "sumatory" => "sums",
            "wezly" => "branches",
            "bloki" => "blocks",
            "oczekiwane" => "expect",
            "odwrocony" => "flip",
            string value => value,
        };
    }

    private static bool IsLetter(char character) => char.IsLetter(character);

    private static void Advance(string source, ref int index, ref int line, ref int column)
    {
        char current = source[index++];
        if (current is '\r' or '\n')
        {
            if (current != '\n' || index < 2 || source[index - 2] != '\r')
            {
                line++;
            }

            column = 1;
        }
        else
        {
            column++;
        }
    }
}
