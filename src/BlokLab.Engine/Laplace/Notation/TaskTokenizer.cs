// Atrybuty null i wyrażenia regularne; potem przestrzenie nazw algebry.
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Splits a Laplace task written "like on paper" (docs/DSL.md §10, D24) into <see cref="TaskToken"/>s with positions
/// (0-based character indexes). It recognizes numbers, <c>t</c> and <c>s</c>, names of unknown functions, functions,
/// <c>1(t)</c>/<c>u(t)</c>/<c>δ(t)</c>, primes, Leibniz derivatives, <c>0+</c>/<c>0-</c> and the transform operators.
/// It does not interpret the tokens (that is the parser's work).
/// </summary>
// Podział tekstu zadania na tokeny; klasa statyczna.
public static partial class TaskTokenizer
{
    // ∫ z granicami 0 i t (opcjonalnie), nazwa funkcji, (t) albo (τ), dt albo dτ.
    [GeneratedRegex(@"\G∫\s*(?:(?:_\{?0\}?|₀)\s*(?:\^\{?t\}?|ᵗ))?\s*([A-Za-z](?:_[A-Za-z0-9]+)?)\s*(?:\(\s*[tτ]\s*\))?\s*(?:d[tτ](?![A-Za-z0-9]))?")]
    private static partial Regex IntegralPattern();

    // Cyfry w indeksie górnym.
    private const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    // Longest first, so "sinh" wins over "sin" and "arctan" over "tan".
    private static readonly string[] Words =
    [
        "arctan", "sinh", "cosh", "sqrt", "delta", "sin", "cos", "exp", "tan", "cot", "log", "ln", "pi",
    ];

    /// <summary>Tokenizes <paramref name="text"/>; on failure returns the first error (Polish message with a hint).</summary>
    // Dzieli tekst na tokeny; przy błędzie zwraca opis z pozycją.
    public static bool TryTokenize(
        string text,
        [NotNullWhen(true)] out IReadOnlyList<TaskToken>? tokens,
        [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Klamry wykładnika jako nawiasy.
        text = ExponentBraces(text);
        // Wynik.
        var result = new List<TaskToken>();
        // Na razie brak.
        tokens = null;
        // Pozycja.
        int i = 0;
        // Dopóki są znaki…
        while (i < text.Length)
        {
            // …znak…
            char c = text[i];
            // …koniec linii…
            if (c is '\r' or '\n')
            {
                // …początek…
                int start = i;
                // …\r\n albo \n…
                i += c == '\r' && i + 1 < text.Length && text[i + 1] == '\n' ? 2 : 1;
                // …token.
                result.Add(new TaskToken(TaskTokenKind.NewLine, start, text[start..i]));
            }
            // …biały znak…
            else if (char.IsWhiteSpace(c))
            {
                // …pomijamy.
                i++;
            }
            // …cyfra…
            else if (char.IsAsciiDigit(c))
            {
                // …liczba; błąd…
                if (!TryReadNumber(text, ref i, result, out error))
                {
                    // …porażka.
                    return false;
                }
            }
            // …ułamek ½…
            else if (VulgarFraction(c) is { } fraction)
            {
                // …liczba…
                result.Add(new TaskToken(TaskTokenKind.Number, i, c.ToString(), fraction));
                // …dalej.
                i++;
            }
            // …indeks górny…
            else if (SuperscriptDigits.Contains(c, StringComparison.Ordinal))
            {
                // …potęga.
                ReadSuperscript(text, ref i, result);
            }
            // …prim…
            else if (c is '\'' or '′' or '’' or '″' or '‴')
            {
                // …primy.
                ReadPrimes(text, ref i, result);
            }
            // …całka ∫x dt…
            else if (c == '∫')
            {
                // …dopasowanie…
                Match integral = IntegralPattern().Match(text, i);
                // …bez nazwy funkcji…
                if (!integral.Success)
                {
                    // …błąd…
                    error = new ParseError(i, "Po znaku ∫ wpisz niewiadomą funkcję, np. ∫x dt albo ∫₀ᵗ x(τ)dτ: program liczy całkę od 0 do t.");
                    // …porażka.
                    return false;
                }

                // …token z nazwą…
                result.Add(new TaskToken(TaskTokenKind.Integral, i, integral.Value.TrimEnd(), Name: integral.Groups[1].Value));
                // …dalej.
                i += integral.Length;
            }
            // …litera…
            else if (char.IsLetter(c))
            {
                // …nazwa; błąd…
                if (!TryReadLetters(text, ref i, result, out error))
                {
                    // …porażka.
                    return false;
                }
            }
            // …„**”…
            else if (c == '*' && i + 1 < text.Length && text[i + 1] == '*')
            {
                // …potęga…
                result.Add(new TaskToken(TaskTokenKind.Caret, i, "**"));
                // …dalej.
                i += 2;
            }
            // …ułamek z edytora (d)/(dt)…
            else if (c == '(' && TryReadWrittenFraction(text, ref i, result, out ParseError? fractionError) is var read && (read || fractionError is not null))
            {
                // …błąd…
                if (!read)
                {
                    // …opis…
                    error = fractionError!;
                    // …porażka.
                    return false;
                }
            }
            // …znak jednoznakowy…
            else if (SingleCharacterKind(c) is TaskTokenKind kind)
            {
                // …token…
                result.Add(new TaskToken(kind, i, c.ToString()));
                // …dalej.
                i++;
            }
            // …inny…
            else
            {
                // …błąd…
                error = new ParseError(i, UnexpectedCharacterMessage(c));
                // …porażka.
                return false;
            }
        }

        // Tokeny.
        tokens = result;
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // e^{-2t}, t^{2} as in LaTeX: the braces of an exponent are its parentheses (same length, so the positions stay).
    private static string ExponentBraces(string text)
    {
        // Brak „^{”…
        if (!text.Contains("^{", StringComparison.Ordinal))
        {
            // …bez zmian.
            return text;
        }

        // Znaki.
        char[] chars = text.ToCharArray();
        // Dla każdego znaku…
        for (int i = 0; i + 1 < chars.Length; i++)
        {
            // …nie „^{”…
            if (chars[i] != '^' || chars[i + 1] != '{')
            {
                // …pomijamy.
                continue;
            }

            // …głębokość…
            int depth = 0;
            // …szukamy pary…
            for (int j = i + 1; j < chars.Length; j++)
            {
                // …liczymy…
                depth += chars[j] switch { '{' => 1, '}' => -1, _ => 0 };
                // …para…
                if (depth == 0)
                {
                    // …„(”…
                    chars[i + 1] = '(';
                    // …„)”…
                    chars[j] = ')';
                    // …koniec.
                    break;
                }
            }
        }

        // Wynik.
        return new string(chars);
    }

    // ½, ⅓, ⅔, ¼, ¾, ⅕, ⅙, ⅛ as numbers.
    private static BigRational? VulgarFraction(char c) => c switch
    {
        // ½.
        '½' => new BigRational(1, 2),
        // ⅓.
        '⅓' => new BigRational(1, 3),
        // ⅔.
        '⅔' => new BigRational(2, 3),
        // ¼.
        '¼' => new BigRational(1, 4),
        // ¾.
        '¾' => new BigRational(3, 4),
        // ⅕.
        '⅕' => new BigRational(1, 5),
        // ⅙.
        '⅙' => new BigRational(1, 6),
        // ⅛.
        '⅛' => new BigRational(1, 8),
        // Inne: brak.
        _ => null,
    };

    // Rodzaj tokenu jednoznakowego…
    private static TaskTokenKind? SingleCharacterKind(char c) => c switch
    {
        // …plus…
        '+' => TaskTokenKind.Plus,
        // …minus…
        '-' or '−' => TaskTokenKind.Minus,
        // …razy…
        '*' or '·' or '×' or '∗' => TaskTokenKind.Times,
        // …dzielenie…
        '/' => TaskTokenKind.Divide,
        // …potęga…
        '^' => TaskTokenKind.Caret,
        // …„(”…
        '(' => TaskTokenKind.LeftParenthesis,
        // …„)”…
        ')' => TaskTokenKind.RightParenthesis,
        // …„[”…
        '{' or '[' => TaskTokenKind.LeftBracket,
        // …„]”…
        '}' or ']' => TaskTokenKind.RightBracket,
        // …„=”…
        '=' => TaskTokenKind.Equals,
        // …przecinek…
        ',' => TaskTokenKind.Comma,
        // …średnik…
        ';' => TaskTokenKind.Semicolon,
        // …inne: brak.
        _ => null,
    };

    // Czyta liczbę (albo skok 1(t), albo 0⁺).
    private static bool TryReadNumber(string text, ref int i, List<TaskToken> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        // Bez błędu.
        error = null;
        // Początek.
        int start = i;
        // 1(t)…
        if (StepAt(text, i, 1) && text[i] == '1')
        {
            // …skok…
            tokens.Add(new TaskToken(TaskTokenKind.UnitStep, i, "1"));
            // …dalej…
            i++;
            // …sukces.
            return true;
        }

        // Cyfry.
        SkipDigits(text, ref i);
        // Przecinek przed cyfrą…
        if (IsSeparatorBeforeDigit(text, i))
        {
            // …pomijamy…
            i++;
            // …cyfry…
            SkipDigits(text, ref i);
            // …drugi przecinek…
            if (IsSeparatorBeforeDigit(text, i))
            {
                // …błąd…
                error = new ParseError(i, $"Liczba „{text[start..FindNumberEnd(text, i)]}” ma więcej niż jeden przecinek dziesiętny.");
                // …porażka.
                return false;
            }
        }

        // Tekst liczby.
        string number = text[start..i];
        // 0 z plusem albo minusem…
        if (number == "0" && ZeroSignAt(text, i) is { } sign)
        {
            // …0⁺ albo 0⁻…
            tokens.Add(new TaskToken(sign.Kind, start, text[start..(i + sign.Length)]));
            // …dalej…
            i += sign.Length;
            // …sukces.
            return true;
        }

        // Liczba.
        tokens.Add(new TaskToken(TaskTokenKind.Number, start, number, BigRational.Parse(number)));
        // Sukces.
        return true;
    }

    // "+", "-", "⁺", "⁻" right after a 0 and followed (after spaces) by ")": the time 0+ / 0-.
    private static (TaskTokenKind Kind, int Length)? ZeroSignAt(string text, int i)
    {
        // Koniec tekstu…
        if (i >= text.Length)
        {
            // …nie.
            return null;
        }

        // Rodzaj…
        TaskTokenKind? kind = text[i] switch
        {
            // …plus…
            '+' or '⁺' => TaskTokenKind.ZeroPlus,
            // …minus…
            '-' or '−' or '⁻' => TaskTokenKind.ZeroMinus,
            // …inne: brak.
            _ => null,
        };
        // Brak…
        if (kind is null)
        {
            // …nie.
            return null;
        }

        // Za znakiem.
        int j = i + 1;
        // Spacje…
        while (j < text.Length && text[j] is ' ' or '\t')
        {
            // …pomijamy.
            j++;
        }

        // Dalej „)”: tak.
        return j < text.Length && text[j] == ')' ? (kind.Value, 1) : null;
    }

    // Czyta wykładnik z indeksu górnego (x² → ^2).
    private static void ReadSuperscript(string text, ref int i, List<TaskToken> tokens)
    {
        // Początek.
        int start = i;
        // Cyfry górne…
        while (i < text.Length && SuperscriptDigits.Contains(text[i], StringComparison.Ordinal))
        {
            // …dalej.
            i++;
        }

        // Tekst.
        string superscript = text[start..i];
        // Zwykłe cyfry.
        string digits = string.Concat(superscript.Select(d => (char)('0' + SuperscriptDigits.IndexOf(d, StringComparison.Ordinal))));
        // Potęga.
        tokens.Add(new TaskToken(TaskTokenKind.Caret, start, superscript));
        // Liczba.
        tokens.Add(new TaskToken(TaskTokenKind.Number, start, superscript, BigRational.Parse(digits)));
    }

    // Czyta primy (x″ → rząd 2).
    private static void ReadPrimes(string text, ref int i, List<TaskToken> tokens)
    {
        // Początek.
        int start = i;
        // Rząd.
        int order = 0;
        // Primy…
        while (i < text.Length && text[i] is '\'' or '′' or '’' or '″' or '‴')
        {
            // …liczymy…
            order += text[i] switch { '″' => 2, '‴' => 3, _ => 1 };
            // …dalej.
            i++;
        }

        // Token.
        tokens.Add(new TaskToken(TaskTokenKind.Prime, start, text[start..i], Order: order));
    }

    // Czyta litery: pochodną, ℒ, δ, skok, funkcję, π, e albo nazwę.
    private static bool TryReadLetters(string text, ref int i, List<TaskToken> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        // Bez błędu.
        error = null;
        // Znak.
        char c = text[i];
        // d…
        if (c == 'd')
        {
            // …dx/dt…
            if (TryReadLeibniz(text, ref i, tokens, out error))
            {
                // …sukces.
                return true;
            }

            // …błąd…
            if (error is not null)
            {
                // …porażka.
                return false;
            }
        }

        // ℒ…
        if (c is 'L' or 'ℒ' && TryReadOperator(text, ref i, tokens))
        {
            // …sukces.
            return true;
        }

        // δ(t) albo d(t)…
        if (c == 'δ' || c == 'd' && StepAt(text, i, 1))
        {
            // …impuls…
            tokens.Add(new TaskToken(TaskTokenKind.Delta, i, c.ToString()));
            // …dalej…
            i++;
            // …sukces.
            return true;
        }

        // u(t) albo h(t)…
        if (c is 'u' or 'h' && StepAt(text, i, 1))
        {
            // …skok…
            tokens.Add(new TaskToken(TaskTokenKind.UnitStep, i, c.ToString()));
            // …dalej…
            i++;
            // …sukces.
            return true;
        }

        // Dla każdego słowa…
        foreach (string word in Words)
        {
            // …nie pasuje…
            if (string.CompareOrdinal(text, i, word, 0, word.Length) != 0)
            {
                // …pomijamy.
                continue;
            }

            // …rodzaj…
            TaskTokenKind kind = word switch
            {
                // …π…
                "pi" => TaskTokenKind.Pi,
                // …delta…
                "delta" => TaskTokenKind.Delta,
                // …funkcja.
                _ => TaskTokenKind.Function,
            };
            // …token…
            tokens.Add(new TaskToken(kind, i, word, Name: word));
            // …dalej…
            i += word.Length;
            // …sukces.
            return true;
        }

        // π…
        if (c == 'π')
        {
            // …token…
            tokens.Add(new TaskToken(TaskTokenKind.Pi, i, "π", Name: "pi"));
            // …dalej…
            i++;
            // …sukces.
            return true;
        }

        // e…
        if (c == 'e')
        {
            // …funkcja e…
            tokens.Add(new TaskToken(TaskTokenKind.Function, i, "e", Name: "e"));
            // …dalej…
            i++;
            // …sukces.
            return true;
        }

        // Inaczej nazwa.
        return TryReadName(text, ref i, tokens, out error);
    }

    // Is there "(t" followed by ")", "-" or "−" right after the character at index + length - 1 (a step or impulse argument)?
    private static bool StepAt(string text, int index, int length)
    {
        // 1(t), 1(t − 3), also with spaces: 1( t - 3 ) is the step, not 1·(t − 3).
        int j = index + length;
        // Brak „(”…
        if (j >= text.Length || text[j] != '(')
        {
            // …nie.
            return false;
        }

        // Spacje.
        j = SkipSpaces(text, j + 1);
        // Brak t…
        if (j >= text.Length || text[j] != 't')
        {
            // …nie.
            return false;
        }

        // Spacje.
        j = SkipSpaces(text, j + 1);
        // Dalej „)”, „-” albo „−”.
        return j < text.Length && text[j] is ')' or '-' or '−';
    }

    // Pomija spacje.
    private static int SkipSpaces(string text, int index)
    {
        // Spacje…
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            // …dalej.
            index++;
        }

        // Pozycja.
        return index;
    }

    // Czyta ℒ albo ℒ⁻¹.
    private static bool TryReadOperator(string text, ref int i, List<TaskToken> tokens)
    {
        // Początek.
        int start = i;
        // Za literą.
        int j = i + 1;
        // „^”…
        if (j < text.Length && text[j] is '^')
        {
            // …pomijamy.
            j++;
        }

        // Koniec ℒ⁻¹.
        int inverseEnd = j;
        // Czy odwrotna.
        bool inverse = false;
        // Minus…
        if (j < text.Length && text[j] is '-' or '−' or '⁻')
        {
            // …dalej…
            j++;
            // …jedynka…
            if (j < text.Length && text[j] is '1' or '¹')
            {
                // …odwrotna…
                inverse = true;
                // …koniec.
                inverseEnd = j + 1;
            }
        }

        // Odwrotna…
        if (inverse)
        {
            // …token…
            tokens.Add(new TaskToken(TaskTokenKind.InverseLaplace, start, text[start..inverseEnd]));
            // …dalej…
            i = inverseEnd;
            // …sukces.
            return true;
        }

        // ℒ z nawiasem…
        if (start + 1 < text.Length && text[start + 1] is '{' or '[')
        {
            // …token…
            tokens.Add(new TaskToken(TaskTokenKind.Laplace, start, text[start].ToString()));
            // …dalej…
            i++;
            // …sukces.
            return true;
        }

        // Inaczej nie.
        return false;
    }

    // The editor's fraction around a Leibniz derivative: (d)/(dt), (d)/dt, (d^(2))/(dt^(2)), (dx)/(dt). Returns false (error null) otherwise.
    private static bool TryReadWrittenFraction(string text, ref int i, List<TaskToken> tokens, out ParseError? error)
    {
        // Bez błędu.
        error = null;
        // Nawias zamykający.
        int close = Closing(text, i);
        // Nie ułamek z d…
        if (i + 1 >= text.Length || text[i + 1] != 'd' || close < 0 || close + 1 >= text.Length || text[close + 1] != '/')
        {
            // …nie.
            return false;
        }

        // Licznik.
        string top = text[(i + 1)..close];
        // Pozycja mianownika.
        int k = close + 2;
        // Mianownik.
        string bottom;
        // W nawiasie…
        if (k < text.Length && text[k] == '(')
        {
            // …koniec…
            int end = Closing(text, k);
            // …brak…
            if (end < 0)
            {
                // …nie.
                return false;
            }

            // …mianownik…
            bottom = text[(k + 1)..end];
            // …dalej.
            k = end + 1;
        }
        // …bez nawiasu…
        else
        {
            // …pozycja…
            int j = k;
            // …brak dt…
            if (j + 1 >= text.Length || text[j] != 'd' || text[j + 1] != 't')
            {
                // …nie.
                return false;
            }

            // …za dt…
            j += 2;
            // …rząd…
            ReadOrder(text, ref j);
            // …mianownik…
            bottom = text[k..j];
            // …dalej.
            k = j;
        }

        // Złączony tekst dx/dt.
        string joined = top + "/" + bottom;
        // Tokeny.
        var single = new List<TaskToken>();
        // Pozycja.
        int at = 0;
        // Nie pochodna…
        if (!TryReadLeibniz(joined, ref at, single, out ParseError? inner))
        {
            // …błąd…
            if (inner is not null)
            {
                // …przesunięty.
                error = new ParseError(i, inner.Message);
            }

            // Nie.
            return false;
        }

        // Coś zostało…
        if (at != joined.Length)
        {
            // …nie.
            return false;
        }

        // Token pochodnej.
        TaskToken derivative = single[0];
        // Z pozycją i tekstem z oryginału.
        tokens.Add(derivative with { Position = i, Text = text[i..k] });
        // Dalej.
        i = k;
        // Sukces.
        return true;
    }

    // The index of the parenthesis closing the one at open; −1 when it is not closed.
    private static int Closing(string text, int open)
    {
        // Głębokość.
        int depth = 0;
        // Od nawiasu…
        for (int j = open; j < text.Length; j++)
        {
            // …liczymy…
            depth += text[j] switch { '(' => 1, ')' => -1, _ => 0 };
            // …para…
            if (depth == 0)
            {
                // …pozycja.
                return j;
            }
        }

        // Brak.
        return -1;
    }

    // dx/dt, d2x/dt2, d^2x/dt^2, d/dt. Returns false (error null) when the text is not a Leibniz derivative at all.
    private static bool TryReadLeibniz(string text, ref int i, List<TaskToken> tokens, out ParseError? error)
    {
        // Bez błędu.
        error = null;
        // Za d.
        int j = i + 1;
        // Rząd w liczniku.
        int numeratorOrder = ReadOrder(text, ref j);
        // Początek nazwy.
        int nameStart = j;
        // Litera…
        if (j < text.Length && char.IsLetter(text[j]))
        {
            // …dalej…
            j++;
            // …cyfry…
            SkipDigits(text, ref j);
            // …indeks…
            if (j < text.Length && text[j] == '_')
            {
                // …dalej…
                j++;
                // …litery i cyfry…
                while (j < text.Length && char.IsLetterOrDigit(text[j]))
                {
                    // …dalej.
                    j++;
                }
            }
        }

        // Nazwa.
        string name = text[nameStart..j];
        // Brak „/dt”…
        if (j + 2 >= text.Length || text[j] != '/' || text[j + 1] != 'd' || text[j + 2] != 't')
        {
            // …nie.
            return false;
        }

        // Za dt.
        int k = j + 3;
        // Rząd w mianowniku.
        int denominatorOrder = ReadOrder(text, ref k);
        // Litera dalej…
        if (k < text.Length && (char.IsLetter(text[k]) || text[k] == '_'))
        {
            // …nie.
            return false;
        }

        // Rząd.
        int order = numeratorOrder == 0 ? 1 : numeratorOrder;
        // Różne rzędy…
        if (denominatorOrder != 0 && denominatorOrder != order)
        {
            // …błąd…
            error = new ParseError(i, $"Pochodna „{text[i..k]}” ma różne rzędy w liczniku ({order}) i w mianowniku ({denominatorOrder}). Wpisz np. d2x/dt2.");
            // …porażka.
            return false;
        }

        // Token.
        tokens.Add(new TaskToken(TaskTokenKind.Derivative, i, text[i..k], Name: name, Order: order));
        // Dalej.
        i = k;
        // Sukces.
        return true;
    }

    // Order after "d" or "dt": digits, ^digits, ^(digits) or superscript digits; zero when absent.
    private static int ReadOrder(string text, ref int j)
    {
        // Pozycja.
        int p = j;
        // „^”…
        if (p < text.Length && text[p] == '^')
        {
            // …dalej…
            p++;
            // …nawias…
            bool parenthesis = p < text.Length && text[p] == '(';
            // …jest…
            if (parenthesis)
            {
                // …dalej.
                p++;
            }

            // …cyfry…
            int digitsStart = p;
            // …pomijamy…
            SkipDigits(text, ref p);
            // …brak cyfr albo „)”…
            if (p == digitsStart || parenthesis && (p >= text.Length || text[p] != ')'))
            {
                // …brak rzędu.
                return 0;
            }

            // …wartość…
            int value = int.Parse(text[digitsStart..p], System.Globalization.CultureInfo.InvariantCulture);
            // …dalej…
            j = parenthesis ? p + 1 : p;
            // …wynik.
            return value;
        }

        // Cyfry…
        if (p < text.Length && char.IsAsciiDigit(text[p]))
        {
            // …początek…
            int digitsStart = p;
            // …pomijamy…
            SkipDigits(text, ref p);
            // …dalej…
            j = p;
            // …wartość.
            return int.Parse(text[digitsStart..p], System.Globalization.CultureInfo.InvariantCulture);
        }

        // Cyfry górne…
        if (p < text.Length && SuperscriptDigits.Contains(text[p], StringComparison.Ordinal))
        {
            // …początek…
            int digitsStart = p;
            // …dalej…
            while (p < text.Length && SuperscriptDigits.Contains(text[p], StringComparison.Ordinal))
            {
                // …znak.
                p++;
            }

            // …dalej…
            j = p;
            // …wartość.
            return int.Parse(string.Concat(text[digitsStart..p].Select(d => (char)('0' + SuperscriptDigits.IndexOf(d, StringComparison.Ordinal)))), System.Globalization.CultureInfo.InvariantCulture);
        }

        // Brak rzędu.
        return 0;
    }

    // t and s alone are variables; any other letter (with digits and a subscript) is the name of an unknown function or parameter.
    private static bool TryReadName(string text, ref int i, List<TaskToken> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        // Początek.
        int start = i;
        // Litera.
        char letter = text[i];
        // Dalej.
        i++;
        // Cyfry.
        SkipDigits(text, ref i);
        // Indeks…
        if (i < text.Length && text[i] == '_')
        {
            // …dalej…
            i++;
            // …początek…
            int subscriptStart = i;
            // …litery i cyfry…
            while (i < text.Length && char.IsLetterOrDigit(text[i]))
            {
                // …dalej.
                i++;
            }

            // …pusty…
            if (i == subscriptStart)
            {
                // …błąd…
                error = new ParseError(i - 1, $"Po znaku „_” w nazwie „{text[start..i]}” musi stać indeks z liter lub cyfr, np. i_L.");
                // …porażka.
                return false;
            }
        }

        // Nazwa.
        string name = text[start..i];
        // t albo s to zmienna.
        bool variable = name.Length == 1 && letter is 't' or 's';
        // Token.
        tokens.Add(new TaskToken(variable ? TaskTokenKind.Variable : TaskTokenKind.Name, start, name, Name: name));
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Pomija cyfry.
    private static void SkipDigits(string text, ref int i)
    {
        // Cyfry…
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            // …dalej.
            i++;
        }
    }

    // Czy przecinek przed cyfrą.
    private static bool IsSeparatorBeforeDigit(string text, int i) =>
        i + 1 < text.Length && text[i] is '.' or ',' && char.IsAsciiDigit(text[i + 1]);

    // Koniec liczby.
    private static int FindNumberEnd(string text, int i)
    {
        // Cyfry i przecinki…
        while (i < text.Length && (char.IsAsciiDigit(text[i]) || text[i] is '.' or ','))
        {
            // …dalej.
            i++;
        }

        // Pozycja.
        return i;
    }

    // Komunikat o złym znaku…
    private static string UnexpectedCharacterMessage(char c) => c switch
    {
        // …przecinek…
        '.' or ',' => $"Znak „{c}” może stać tylko między cyframi liczby, np. 0,5 albo 2.75.",
        // …podkreślnik…
        '_' => "Znak „_” może stać tylko w nazwie, przed indeksem, np. i_L.",
        // …inny.
        _ => $"Nieoczekiwany znak „{c}”. W zadaniu mogą być liczby, litery, działania + − * / ^, nawiasy, = , ; i znak ' przy pochodnej.",
    };
}
