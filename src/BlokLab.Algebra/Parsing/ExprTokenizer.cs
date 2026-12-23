// Biblioteka z atrybutami dla analizy null.
using System.Diagnostics.CodeAnalysis;

// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>
/// Splits a formula into <see cref="Token"/>s: numbers (decimal point or comma between digits), symbols by the name rules
/// of docs/DSL.md §3 (one letter per symbol, so <c>Gp</c> is <c>G</c>, <c>p</c> and <c>G1G2</c> is <c>G1</c>, <c>G2</c>),
/// operators <c>+ - * / ^</c> with their Unicode forms (<c>−</c>, <c>·</c>, <c>×</c>), superscript exponents (<c>²</c>, <c>³</c>, …)
/// and parentheses. Whitespace separates tokens and is otherwise ignored.
/// </summary>
// Dzieli wzór na tokeny: liczby, symbole (jedna litera na symbol), działania, indeksy górne potęg i nawiasy.
public static class ExprTokenizer
{
    // Cyfry w indeksie górnym, od 0 do 9 (indeks w napisie = wartość cyfry).
    private const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    /// <summary>Tokenizes <paramref name="text"/>; on failure returns the first error (Polish message with a hint).</summary>
    // Próbuje podzielić tekst na tokeny; przy błędzie zwraca pierwszy błąd z polskim komunikatem.
    public static bool TryTokenize(
        string text,
        [NotNullWhen(true)] out IReadOnlyList<Token>? tokens,
        [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Lista tokenów.
        var result = new List<Token>();
        // Na razie brak wyniku.
        tokens = null;
        // Pozycja w tekście.
        int i = 0;
        // Przechodzimy po znakach.
        while (i < text.Length)
        {
            // Bieżący znak.
            char c = text[i];
            // Odstęp…
            if (char.IsWhiteSpace(c))
            {
                // …pomijamy.
                i++;
            }
            // Cyfra…
            else if (char.IsAsciiDigit(c))
            {
                // …czytamy liczbę; błąd przerywa…
                if (!TryReadNumber(text, ref i, result, out error))
                {
                    // …i zwraca fałsz.
                    return false;
                }
            }
            // Litera…
            else if (Symbol.IsLetter(c))
            {
                // …czytamy symbol; błąd przerywa…
                if (!TryReadSymbol(text, ref i, result, out error))
                {
                    // …i zwraca fałsz.
                    return false;
                }
            }
            // Cyfra w indeksie górnym (s²)…
            else if (SuperscriptDigits.Contains(c, StringComparison.Ordinal))
            {
                // …początek…
                int start = i;
                // …idziemy do końca cyfr górnych…
                while (i < text.Length && SuperscriptDigits.Contains(text[i], StringComparison.Ordinal))
                {
                    // …następny znak.
                    i++;
                }

                // Napis z cyframi górnymi.
                string superscript = text[start..i];
                // Zamieniamy na zwykłe cyfry (pozycja w SuperscriptDigits to wartość).
                string digits = string.Concat(superscript.Select(d => (char)('0' + SuperscriptDigits.IndexOf(d, StringComparison.Ordinal))));
                // Token daszka potęgi…
                result.Add(new Token(TokenKind.Caret, start, superscript));
                // …i token liczby wykładnika.
                result.Add(new Token(TokenKind.Number, start, superscript, BigRational.Parse(digits)));
            }
            // Znak działania albo nawias…
            else if (OperatorKind(c) is TokenKind kind)
            {
                // …dodajemy token…
                result.Add(new Token(kind, i, c.ToString()));
                // …następny znak.
                i++;
            }
            // Inny znak…
            else
            {
                // …błąd z opisem…
                error = new ParseError(i, UnexpectedCharacterMessage(c));
                // …i fałsz.
                return false;
            }
        }

        // Gotowa lista.
        tokens = result;
        // Brak błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Rodzaj tokenu dla znaku działania albo nawiasu (null dla innych znaków).
    private static TokenKind? OperatorKind(char c) => c switch
    {
        // Plus.
        '+' => TokenKind.Plus,
        // Minus (zwykły i typograficzny).
        '-' or '−' => TokenKind.Minus,
        // Razy (gwiazdka, kropka, krzyżyk).
        '*' or '·' or '×' => TokenKind.Times,
        // Dzielenie.
        '/' => TokenKind.Divide,
        // Potęga.
        '^' => TokenKind.Caret,
        // Nawias otwierający.
        '(' => TokenKind.LeftParenthesis,
        // Nawias zamykający.
        ')' => TokenKind.RightParenthesis,
        // Inne znaki.
        _ => null,
    };

    // Digits, optionally one decimal separator ('.' or ',') followed by digits.
    // Czyta liczbę: cyfry, opcjonalnie jeden przecinek albo kropka i cyfry.
    private static bool TryReadNumber(string text, ref int i, List<Token> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        // Początek liczby.
        int start = i;
        // Cyfry przed przecinkiem.
        SkipDigits(text, ref i);
        // Przecinek przed cyfrą…
        if (IsSeparatorBeforeDigit(text, i))
        {
            // …pomijamy go…
            i++;
            // …cyfry po przecinku…
            SkipDigits(text, ref i);
            // …drugi przecinek…
            if (IsSeparatorBeforeDigit(text, i))
            {
                // …to błąd…
                error = new ParseError(i, $"Liczba „{text[start..FindNumberEnd(text, i)]}” ma więcej niż jeden przecinek dziesiętny.");
                // …więc fałsz.
                return false;
            }
        }

        // Tekst liczby.
        string number = text[start..i];
        // Token liczby z dokładną wartością.
        tokens.Add(new Token(TokenKind.Number, start, number, BigRational.Parse(number)));
        // Brak błędu.
        error = null;
        // Sukces.
        return true;
    }

    // A letter, digits, optionally '_' and a subscript of letters and digits (docs/DSL.md §3).
    // Czyta symbol: litera, cyfry, opcjonalnie „_” i indeks z liter i cyfr.
    private static bool TryReadSymbol(string text, ref int i, List<Token> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        // Początek nazwy.
        int start = i;
        // Litera.
        i++;
        // Cyfry po literze (G12).
        SkipDigits(text, ref i);
        // Podkreślenie…
        if (i < text.Length && text[i] == '_')
        {
            // …pomijamy je…
            i++;
            // …początek indeksu…
            int subscriptStart = i;
            // …czytamy litery i cyfry indeksu…
            while (i < text.Length && (Symbol.IsLetter(text[i]) || char.IsAsciiDigit(text[i])))
            {
                // …następny znak.
                i++;
            }

            // Pusty indeks po „_”…
            if (i == subscriptStart)
            {
                // …to błąd…
                error = new ParseError(i - 1, $"Po znaku „_” w nazwie „{text[start..i]}” musi stać indeks z liter lub cyfr, np. K_p.");
                // …więc fałsz.
                return false;
            }
        }

        // Nazwa symbolu.
        string name = text[start..i];
        // Sprawdzamy nazwę według zasad symboli…
        if (!Symbol.TryCreate(name, out Symbol? symbol, out string? message))
        {
            // …zła nazwa to błąd…
            error = new ParseError(start, message);
            // …więc fałsz.
            return false;
        }

        // Token symbolu.
        tokens.Add(new Token(TokenKind.Symbol, start, name, Symbol: symbol));
        // Brak błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Pomija ciąg cyfr.
    private static void SkipDigits(string text, ref int i)
    {
        // Dopóki cyfra…
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            // …następny znak.
            i++;
        }
    }

    // Czy na pozycji jest przecinek albo kropka, po którym stoi cyfra.
    private static bool IsSeparatorBeforeDigit(string text, int i) =>
        i + 1 < text.Length && text[i] is '.' or ',' && char.IsAsciiDigit(text[i + 1]);

    // Koniec ciągu cyfr i przecinków (do komunikatu o błędzie).
    private static int FindNumberEnd(string text, int i)
    {
        // Dopóki cyfra, kropka albo przecinek…
        while (i < text.Length && (char.IsAsciiDigit(text[i]) || text[i] is '.' or ','))
        {
            // …następny znak.
            i++;
        }

        // Pozycja końca.
        return i;
    }

    // Komunikat o nieoczekiwanym znaku z podpowiedzią.
    private static string UnexpectedCharacterMessage(char c) => c switch
    {
        // Przecinek albo kropka poza liczbą.
        '.' or ',' => $"Znak „{c}” może stać tylko między cyframi liczby, np. 0,5 albo 2.75.",
        // Podkreślenie poza nazwą.
        '_' => "Znak „_” może stać tylko w nazwie, przed indeksem, np. K_p.",
        // Litera spoza dozwolonych (np. polska).
        _ when char.IsLetter(c) => $"Litera „{c}” nie może być w nazwie. Używaj liter łacińskich bez polskich znaków albo greckich, np. G1, K_p, ω_n.",
        // Inny znak.
        _ => $"Nieoczekiwany znak „{c}”. We wzorze mogą być liczby, nazwy (np. G1, K_p), działania + − * / ^ i nawiasy.",
    };
}
