using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Splits a Laplace task written "like on paper" (docs/DSL.md §10, D24) into <see cref="TaskToken"/>s with positions
/// (0-based character indexes). It recognizes numbers, <c>t</c> and <c>s</c>, names of unknown functions, functions,
/// <c>1(t)</c>/<c>u(t)</c>/<c>δ(t)</c>, primes, Leibniz derivatives, <c>0+</c>/<c>0-</c> and the transform operators.
/// It does not interpret the tokens (that is the parser's work).
/// </summary>
public static class TaskTokenizer
{
    private const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    // Longest first, so "sinh" wins over "sin" and "arctan" over "tan".
    private static readonly string[] Words =
    [
        "arctan", "sinh", "cosh", "sqrt", "delta", "sin", "cos", "exp", "tan", "cot", "log", "ln", "pi",
    ];

    /// <summary>Tokenizes <paramref name="text"/>; on failure returns the first error (Polish message with a hint).</summary>
    public static bool TryTokenize(
        string text,
        [NotNullWhen(true)] out IReadOnlyList<TaskToken>? tokens,
        [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = ExponentBraces(text);
        var result = new List<TaskToken>();
        tokens = null;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c is '\r' or '\n')
            {
                int start = i;
                i += c == '\r' && i + 1 < text.Length && text[i + 1] == '\n' ? 2 : 1;
                result.Add(new TaskToken(TaskTokenKind.NewLine, start, text[start..i]));
            }
            else if (char.IsWhiteSpace(c))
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
            else if (VulgarFraction(c) is { } fraction)
            {
                result.Add(new TaskToken(TaskTokenKind.Number, i, c.ToString(), fraction));
                i++;
            }
            else if (SuperscriptDigits.Contains(c, StringComparison.Ordinal))
            {
                ReadSuperscript(text, ref i, result);
            }
            else if (c is '\'' or '′' or '’' or '″' or '‴')
            {
                ReadPrimes(text, ref i, result);
            }
            else if (char.IsLetter(c))
            {
                if (!TryReadLetters(text, ref i, result, out error))
                {
                    return false;
                }
            }
            else if (c == '*' && i + 1 < text.Length && text[i + 1] == '*')
            {
                result.Add(new TaskToken(TaskTokenKind.Caret, i, "**"));
                i += 2;
            }
            else if (c == '(' && TryReadWrittenFraction(text, ref i, result, out ParseError? fractionError) is var read && (read || fractionError is not null))
            {
                if (!read)
                {
                    error = fractionError!;
                    return false;
                }
            }
            else if (SingleCharacterKind(c) is TaskTokenKind kind)
            {
                result.Add(new TaskToken(kind, i, c.ToString()));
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

    // e^{-2t}, t^{2} as in LaTeX: the braces of an exponent are its parentheses (same length, so the positions stay).
    private static string ExponentBraces(string text)
    {
        if (!text.Contains("^{", StringComparison.Ordinal))
        {
            return text;
        }

        char[] chars = text.ToCharArray();
        for (int i = 0; i + 1 < chars.Length; i++)
        {
            if (chars[i] != '^' || chars[i + 1] != '{')
            {
                continue;
            }

            int depth = 0;
            for (int j = i + 1; j < chars.Length; j++)
            {
                depth += chars[j] switch { '{' => 1, '}' => -1, _ => 0 };
                if (depth == 0)
                {
                    chars[i + 1] = '(';
                    chars[j] = ')';
                    break;
                }
            }
        }

        return new string(chars);
    }

    // ½, ⅓, ⅔, ¼, ¾, ⅕, ⅙, ⅛ as numbers.
    private static BigRational? VulgarFraction(char c) => c switch
    {
        '½' => new BigRational(1, 2),
        '⅓' => new BigRational(1, 3),
        '⅔' => new BigRational(2, 3),
        '¼' => new BigRational(1, 4),
        '¾' => new BigRational(3, 4),
        '⅕' => new BigRational(1, 5),
        '⅙' => new BigRational(1, 6),
        '⅛' => new BigRational(1, 8),
        _ => null,
    };

    private static TaskTokenKind? SingleCharacterKind(char c) => c switch
    {
        '+' => TaskTokenKind.Plus,
        '-' or '−' => TaskTokenKind.Minus,
        '*' or '·' or '×' or '∗' => TaskTokenKind.Times,
        '/' => TaskTokenKind.Divide,
        '^' => TaskTokenKind.Caret,
        '(' => TaskTokenKind.LeftParenthesis,
        ')' => TaskTokenKind.RightParenthesis,
        '{' or '[' => TaskTokenKind.LeftBracket,
        '}' or ']' => TaskTokenKind.RightBracket,
        '=' => TaskTokenKind.Equals,
        ',' => TaskTokenKind.Comma,
        ';' => TaskTokenKind.Semicolon,
        _ => null,
    };

    private static bool TryReadNumber(string text, ref int i, List<TaskToken> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        error = null;
        int start = i;
        if (StepAt(text, i, 1) && text[i] == '1')
        {
            tokens.Add(new TaskToken(TaskTokenKind.UnitStep, i, "1"));
            i++;
            return true;
        }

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
        if (number == "0" && ZeroSignAt(text, i) is { } sign)
        {
            tokens.Add(new TaskToken(sign.Kind, start, text[start..(i + sign.Length)]));
            i += sign.Length;
            return true;
        }

        tokens.Add(new TaskToken(TaskTokenKind.Number, start, number, BigRational.Parse(number)));
        return true;
    }

    // "+", "-", "⁺", "⁻" right after a 0 and followed (after spaces) by ")": the time 0+ / 0-.
    private static (TaskTokenKind Kind, int Length)? ZeroSignAt(string text, int i)
    {
        if (i >= text.Length)
        {
            return null;
        }

        TaskTokenKind? kind = text[i] switch
        {
            '+' or '⁺' => TaskTokenKind.ZeroPlus,
            '-' or '−' or '⁻' => TaskTokenKind.ZeroMinus,
            _ => null,
        };
        if (kind is null)
        {
            return null;
        }

        int j = i + 1;
        while (j < text.Length && text[j] is ' ' or '\t')
        {
            j++;
        }

        return j < text.Length && text[j] == ')' ? (kind.Value, 1) : null;
    }

    private static void ReadSuperscript(string text, ref int i, List<TaskToken> tokens)
    {
        int start = i;
        while (i < text.Length && SuperscriptDigits.Contains(text[i], StringComparison.Ordinal))
        {
            i++;
        }

        string superscript = text[start..i];
        string digits = string.Concat(superscript.Select(d => (char)('0' + SuperscriptDigits.IndexOf(d, StringComparison.Ordinal))));
        tokens.Add(new TaskToken(TaskTokenKind.Caret, start, superscript));
        tokens.Add(new TaskToken(TaskTokenKind.Number, start, superscript, BigRational.Parse(digits)));
    }

    private static void ReadPrimes(string text, ref int i, List<TaskToken> tokens)
    {
        int start = i;
        int order = 0;
        while (i < text.Length && text[i] is '\'' or '′' or '’' or '″' or '‴')
        {
            order += text[i] switch { '″' => 2, '‴' => 3, _ => 1 };
            i++;
        }

        tokens.Add(new TaskToken(TaskTokenKind.Prime, start, text[start..i], Order: order));
    }

    private static bool TryReadLetters(string text, ref int i, List<TaskToken> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        error = null;
        char c = text[i];
        if (c == 'd')
        {
            if (TryReadLeibniz(text, ref i, tokens, out error))
            {
                return true;
            }

            if (error is not null)
            {
                return false;
            }
        }

        if (c is 'L' or 'ℒ' && TryReadOperator(text, ref i, tokens))
        {
            return true;
        }

        if (c == 'δ' || c == 'd' && StepAt(text, i, 1))
        {
            tokens.Add(new TaskToken(TaskTokenKind.Delta, i, c.ToString()));
            i++;
            return true;
        }

        if (c is 'u' or 'h' && StepAt(text, i, 1))
        {
            tokens.Add(new TaskToken(TaskTokenKind.UnitStep, i, c.ToString()));
            i++;
            return true;
        }

        foreach (string word in Words)
        {
            if (string.CompareOrdinal(text, i, word, 0, word.Length) != 0)
            {
                continue;
            }

            TaskTokenKind kind = word switch
            {
                "pi" => TaskTokenKind.Pi,
                "delta" => TaskTokenKind.Delta,
                _ => TaskTokenKind.Function,
            };
            tokens.Add(new TaskToken(kind, i, word, Name: word));
            i += word.Length;
            return true;
        }

        if (c == 'π')
        {
            tokens.Add(new TaskToken(TaskTokenKind.Pi, i, "π", Name: "pi"));
            i++;
            return true;
        }

        if (c == 'e')
        {
            tokens.Add(new TaskToken(TaskTokenKind.Function, i, "e", Name: "e"));
            i++;
            return true;
        }

        return TryReadName(text, ref i, tokens, out error);
    }

    // Is there "(t" followed by ")", "-" or "−" right after the character at index + length - 1 (a step or impulse argument)?
    private static bool StepAt(string text, int index, int length)
    {
        // 1(t), 1(t − 3), also with spaces: 1( t - 3 ) is the step, not 1·(t − 3).
        int j = index + length;
        if (j >= text.Length || text[j] != '(')
        {
            return false;
        }

        j = SkipSpaces(text, j + 1);
        if (j >= text.Length || text[j] != 't')
        {
            return false;
        }

        j = SkipSpaces(text, j + 1);
        return j < text.Length && text[j] is ')' or '-' or '−';
    }

    private static int SkipSpaces(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    private static bool TryReadOperator(string text, ref int i, List<TaskToken> tokens)
    {
        int start = i;
        int j = i + 1;
        if (j < text.Length && text[j] is '^')
        {
            j++;
        }

        int inverseEnd = j;
        bool inverse = false;
        if (j < text.Length && text[j] is '-' or '−' or '⁻')
        {
            j++;
            if (j < text.Length && text[j] is '1' or '¹')
            {
                inverse = true;
                inverseEnd = j + 1;
            }
        }

        if (inverse)
        {
            tokens.Add(new TaskToken(TaskTokenKind.InverseLaplace, start, text[start..inverseEnd]));
            i = inverseEnd;
            return true;
        }

        if (start + 1 < text.Length && text[start + 1] is '{' or '[')
        {
            tokens.Add(new TaskToken(TaskTokenKind.Laplace, start, text[start].ToString()));
            i++;
            return true;
        }

        return false;
    }

    // The editor's fraction around a Leibniz derivative: (d)/(dt), (d)/dt, (d^(2))/(dt^(2)), (dx)/(dt). Returns false (error null) otherwise.
    private static bool TryReadWrittenFraction(string text, ref int i, List<TaskToken> tokens, out ParseError? error)
    {
        error = null;
        int close = Closing(text, i);
        if (i + 1 >= text.Length || text[i + 1] != 'd' || close < 0 || close + 1 >= text.Length || text[close + 1] != '/')
        {
            return false;
        }

        string top = text[(i + 1)..close];
        int k = close + 2;
        string bottom;
        if (k < text.Length && text[k] == '(')
        {
            int end = Closing(text, k);
            if (end < 0)
            {
                return false;
            }

            bottom = text[(k + 1)..end];
            k = end + 1;
        }
        else
        {
            int j = k;
            if (j + 1 >= text.Length || text[j] != 'd' || text[j + 1] != 't')
            {
                return false;
            }

            j += 2;
            ReadOrder(text, ref j);
            bottom = text[k..j];
            k = j;
        }

        string joined = top + "/" + bottom;
        var single = new List<TaskToken>();
        int at = 0;
        if (!TryReadLeibniz(joined, ref at, single, out ParseError? inner))
        {
            if (inner is not null)
            {
                error = new ParseError(i, inner.Message);
            }

            return false;
        }

        if (at != joined.Length)
        {
            return false;
        }

        TaskToken derivative = single[0];
        tokens.Add(derivative with { Position = i, Text = text[i..k] });
        i = k;
        return true;
    }

    // The index of the parenthesis closing the one at open; −1 when it is not closed.
    private static int Closing(string text, int open)
    {
        int depth = 0;
        for (int j = open; j < text.Length; j++)
        {
            depth += text[j] switch { '(' => 1, ')' => -1, _ => 0 };
            if (depth == 0)
            {
                return j;
            }
        }

        return -1;
    }

    // dx/dt, d2x/dt2, d^2x/dt^2, d/dt. Returns false (error null) when the text is not a Leibniz derivative at all.
    private static bool TryReadLeibniz(string text, ref int i, List<TaskToken> tokens, out ParseError? error)
    {
        error = null;
        int j = i + 1;
        int numeratorOrder = ReadOrder(text, ref j);
        int nameStart = j;
        if (j < text.Length && char.IsLetter(text[j]))
        {
            j++;
            SkipDigits(text, ref j);
            if (j < text.Length && text[j] == '_')
            {
                j++;
                while (j < text.Length && char.IsLetterOrDigit(text[j]))
                {
                    j++;
                }
            }
        }

        string name = text[nameStart..j];
        if (j + 2 >= text.Length || text[j] != '/' || text[j + 1] != 'd' || text[j + 2] != 't')
        {
            return false;
        }

        int k = j + 3;
        int denominatorOrder = ReadOrder(text, ref k);
        if (k < text.Length && (char.IsLetter(text[k]) || text[k] == '_'))
        {
            return false;
        }

        int order = numeratorOrder == 0 ? 1 : numeratorOrder;
        if (denominatorOrder != 0 && denominatorOrder != order)
        {
            error = new ParseError(i, $"Pochodna „{text[i..k]}” ma różne rzędy w liczniku ({order}) i w mianowniku ({denominatorOrder}). Wpisz np. d2x/dt2.");
            return false;
        }

        tokens.Add(new TaskToken(TaskTokenKind.Derivative, i, text[i..k], Name: name, Order: order));
        i = k;
        return true;
    }

    // Order after "d" or "dt": digits, ^digits, ^(digits) or superscript digits; zero when absent.
    private static int ReadOrder(string text, ref int j)
    {
        int p = j;
        if (p < text.Length && text[p] == '^')
        {
            p++;
            bool parenthesis = p < text.Length && text[p] == '(';
            if (parenthesis)
            {
                p++;
            }

            int digitsStart = p;
            SkipDigits(text, ref p);
            if (p == digitsStart || parenthesis && (p >= text.Length || text[p] != ')'))
            {
                return 0;
            }

            int value = int.Parse(text[digitsStart..p], System.Globalization.CultureInfo.InvariantCulture);
            j = parenthesis ? p + 1 : p;
            return value;
        }

        if (p < text.Length && char.IsAsciiDigit(text[p]))
        {
            int digitsStart = p;
            SkipDigits(text, ref p);
            j = p;
            return int.Parse(text[digitsStart..p], System.Globalization.CultureInfo.InvariantCulture);
        }

        if (p < text.Length && SuperscriptDigits.Contains(text[p], StringComparison.Ordinal))
        {
            int digitsStart = p;
            while (p < text.Length && SuperscriptDigits.Contains(text[p], StringComparison.Ordinal))
            {
                p++;
            }

            j = p;
            return int.Parse(string.Concat(text[digitsStart..p].Select(d => (char)('0' + SuperscriptDigits.IndexOf(d, StringComparison.Ordinal)))), System.Globalization.CultureInfo.InvariantCulture);
        }

        return 0;
    }

    // t and s alone are variables; any other letter (with digits and a subscript) is the name of an unknown function or parameter.
    private static bool TryReadName(string text, ref int i, List<TaskToken> tokens, [NotNullWhen(false)] out ParseError? error)
    {
        int start = i;
        char letter = text[i];
        i++;
        SkipDigits(text, ref i);
        if (i < text.Length && text[i] == '_')
        {
            i++;
            int subscriptStart = i;
            while (i < text.Length && char.IsLetterOrDigit(text[i]))
            {
                i++;
            }

            if (i == subscriptStart)
            {
                error = new ParseError(i - 1, $"Po znaku „_” w nazwie „{text[start..i]}” musi stać indeks z liter lub cyfr, np. i_L.");
                return false;
            }
        }

        string name = text[start..i];
        bool variable = name.Length == 1 && letter is 't' or 's';
        tokens.Add(new TaskToken(variable ? TaskTokenKind.Variable : TaskTokenKind.Name, start, name, Name: name));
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
        '_' => "Znak „_” może stać tylko w nazwie, przed indeksem, np. i_L.",
        _ => $"Nieoczekiwany znak „{c}”. W zadaniu mogą być liczby, litery, działania + − * / ^, nawiasy, = , ; i znak ' przy pochodnej.",
    };
}
