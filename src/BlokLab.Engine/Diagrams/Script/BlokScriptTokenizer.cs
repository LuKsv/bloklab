// Kolekcje niezmienne i budowanie napisów.
using System.Collections.Immutable;
using System.Text;

// Przestrzeń nazw BlokScript.
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Splits BlokScript source into positioned tokens without interpreting statements.</summary>
// Dzielenie tekstu BlokScript na tokeny; klasa statyczna.
public static class BlokScriptTokenizer
{
    // Słowa kluczowe (angielskie; polskie zamienia NormalizeKeyword).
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
    // Dzieli tekst na tokeny.
    public static ImmutableArray<ScriptToken> Tokenize(string source)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Tokeny.
        List<ScriptToken> tokens = [];
        // Pozycja w tekście.
        int index = 0;
        // Linia.
        int line = 1;
        // Kolumna.
        int column = 1;
        // Dopóki jest tekst…
        while (index < source.Length)
        {
            // …znak…
            char current = source[index];
            // …odstęp…
            if (current is ' ' or '\t' or '\f')
            {
                // …pomijamy…
                Advance(source, ref index, ref line, ref column);
                // …dalej.
                continue;
            }

            // …„#” to komentarz…
            if (current == '#')
            {
                // …do końca linii…
                while (index < source.Length && source[index] is not ('\r' or '\n'))
                {
                    // …pomijamy…
                    Advance(source, ref index, ref line, ref column);
                }

                // …dalej.
                continue;
            }

            // …koniec linii…
            if (current is '\r' or '\n')
            {
                // …linia…
                int tokenLine = line;
                // …kolumna…
                int tokenColumn = column;
                // …„\r\n” albo jeden znak…
                string newline = current == '\r' && index + 1 < source.Length && source[index + 1] == '\n' ? "\r\n" : current.ToString();
                // …pomijamy…
                Advance(source, ref index, ref line, ref column);
                // …dwa znaki…
                if (newline.Length == 2)
                {
                    // …drugi też…
                    Advance(source, ref index, ref line, ref column);
                }

                // …token końca linii…
                tokens.Add(new ScriptToken(ScriptTokenKind.NewLine, "", tokenLine, tokenColumn));
                // …dalej.
                continue;
            }

            // …początek tokenu…
            int start = index;
            // …jego linia…
            int startLine = line;
            // …kolumna…
            int startColumn = column;
            // …nawias kwadratowy…
            if (current == '[')
            {
                // …wyrażenie…
                tokens.Add(ReadBracketExpression(source, ref index, ref line, ref column));
                // …dalej.
                continue;
            }

            // …litera…
            if (IsLetter(current) || current == '_')
            {
                // …pierwszy znak…
                Advance(source, ref index, ref line, ref column);
                // …dalej litery, cyfry, „_”…
                while (index < source.Length && (IsLetter(source[index]) || char.IsAsciiDigit(source[index]) || source[index] == '_'))
                {
                    // …czytamy…
                    Advance(source, ref index, ref line, ref column);
                }

                // …tekst…
                string text = source[start..index];
                // …ujednolicony…
                string normalized = NormalizeKeyword(text);
                // …słowo kluczowe albo nazwa…
                tokens.Add(Keywords.TryGetValue(normalized, out string? canonical)
                    ? new ScriptToken(ScriptTokenKind.Keyword, text, startLine, startColumn, canonical)
                    : new ScriptToken(ScriptTokenKind.Name, text, startLine, startColumn));
                // …dalej.
                continue;
            }

            // …cyfra…
            if (char.IsAsciiDigit(current))
            {
                // …pierwsza…
                Advance(source, ref index, ref line, ref column);
                // …dalsze cyfry…
                while (index < source.Length && char.IsAsciiDigit(source[index]))
                {
                    // …czytamy…
                    Advance(source, ref index, ref line, ref column);
                }

                // …część ułamkowa…
                if (index + 1 < source.Length && source[index] == '.' && char.IsAsciiDigit(source[index + 1]))
                {
                    // …kropka…
                    Advance(source, ref index, ref line, ref column);
                    // …cyfry…
                    while (index < source.Length && char.IsAsciiDigit(source[index]))
                    {
                        // …czytamy…
                        Advance(source, ref index, ref line, ref column);
                    }
                }

                // …liczba…
                tokens.Add(new ScriptToken(ScriptTokenKind.Number, source[start..index], startLine, startColumn));
                // …dalej.
                continue;
            }

            // …strzałka „->”…
            if (current == '-' && index + 1 < source.Length && source[index + 1] == '>')
            {
                // …„-”…
                Advance(source, ref index, ref line, ref column);
                // …„>”…
                Advance(source, ref index, ref line, ref column);
                // …token…
                tokens.Add(new ScriptToken(ScriptTokenKind.Arrow, "->", startLine, startColumn));
                // …dalej.
                continue;
            }

            // …rodzaj pojedynczego znaku…
            ScriptTokenKind? kind = current switch
            {
                // …strzałka…
                '→' => ScriptTokenKind.Arrow,
                // …plus…
                '+' => ScriptTokenKind.Plus,
                // …minus…
                '-' or '−' => ScriptTokenKind.Minus,
                // …równa się…
                '=' => ScriptTokenKind.Equals,
                // …przecinek…
                ',' => ScriptTokenKind.Comma,
                // …dwukropek…
                ':' => ScriptTokenKind.Colon,
                // …małpa…
                '@' => ScriptTokenKind.At,
                // …ukośnik…
                '/' => ScriptTokenKind.Slash,
                // …średnik…
                ';' => ScriptTokenKind.Semicolon,
                // …znaki wzorów…
                '*' or '^' or '(' or ')' or '.' or '·' or '×' => ScriptTokenKind.Other,
                // …nieznany.
                _ => null,
            };
            // …nieznany…
            if (kind is null)
            {
                // …inny.
                kind = ScriptTokenKind.Other;
            }

            // …czytamy…
            Advance(source, ref index, ref line, ref column);
            // …token.
            tokens.Add(new ScriptToken(kind.Value, source[start..index], startLine, startColumn));
        }

        // Token końca.
        tokens.Add(new ScriptToken(ScriptTokenKind.End, "", line, column));
        // Tokeny.
        return [.. tokens];
    }

    // Czyta wyrażenie w nawiasie kwadratowym.
    private static ScriptToken ReadBracketExpression(string source, ref int index, ref int line, ref int column)
    {
        // Linia.
        int startLine = line;
        // Kolumna.
        int startColumn = column;
        // Początek treści.
        int contentStart = index + 1;
        // Głębokość nawiasów okrągłych.
        int parentheses = 0;
        // Pomijamy „[”.
        Advance(source, ref index, ref line, ref column);
        // Do końca linii…
        while (index < source.Length && source[index] is not ('\r' or '\n'))
        {
            // …znak…
            char current = source[index];
            // …„(”…
            if (current == '(')
            {
                // …głębiej.
                parentheses++;
            }
            // …„)”…
            else if (current == ')')
            {
                // …płycej.
                parentheses = Math.Max(0, parentheses - 1);
            }
            // …„]” poza nawiasami…
            else if (current == ']' && parentheses == 0)
            {
                // …treść…
                string expression = source[contentStart..index];
                // …pomijamy „]”…
                Advance(source, ref index, ref line, ref column);
                // …token.
                return new ScriptToken(ScriptTokenKind.BracketExpression, expression, startLine, startColumn);
            }

            // …dalej.
            Advance(source, ref index, ref line, ref column);
        }

        // Brak „]”: błąd z miejscem.
        throw new FormatException($"Linia {startLine}, kolumna {startColumn}: brakuje zamykającego nawiasu kwadratowego „]” dla wartości bloku.");
    }

    // Ujednolica słowo kluczowe (polskie na angielskie).
    private static string NormalizeKeyword(string text)
    {
        // Explicit Polish folding instead of Unicode decomposition: with InvariantGlobalization
        // (Blazor WebAssembly, CLI) string.Normalize does not decompose letters such as "ś".
        StringBuilder plain = new(text.Length);
        // Dla każdego znaku (małe litery)…
        foreach (char character in text.ToLowerInvariant())
        {
            // …bez polskich znaków.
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

        // Polskie słowa na angielskie.
        return plain.ToString() switch
        {
            // Tytuł.
            "tytul" => "title",
            // Wejścia.
            "wejscia" => "inputs",
            // Wyjścia.
            "wyjscia" => "outputs",
            // Sumatory.
            "sumatory" => "sums",
            // Węzły.
            "wezly" => "branches",
            // Bloki.
            "bloki" => "blocks",
            // Oczekiwane.
            "oczekiwane" => "expect",
            // Odwrócony.
            "odwrocony" => "flip",
            // Inne bez zmian.
            string value => value,
        };
    }

    // Czy litera.
    private static bool IsLetter(char character) => char.IsLetter(character);

    // Przesuwa pozycję o jeden znak.
    private static void Advance(string source, ref int index, ref int line, ref int column)
    {
        // Znak.
        char current = source[index++];
        // Koniec linii…
        if (current is '\r' or '\n')
        {
            // …nie druga część „\r\n”…
            if (current != '\n' || index < 2 || source[index - 2] != '\r')
            {
                // …następna linia…
                line++;
            }

            // …kolumna 1.
            column = 1;
        }
        // Inaczej…
        else
        {
            // …następna kolumna.
            column++;
        }
    }
}
