using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// A function given by intervals (LTR-008): „2 dla 0 ≤ t &lt; 3, 0 dla t ≥ 3” becomes Σ gᵢ(t)·[1(t − aᵢ) − 1(t − aᵢ₊₁)], a sum of
/// terms switched on at the ends of the intervals. Polynomials are moved exactly; other functions must be written with (t − aᵢ).
/// </summary>
internal static partial class Pieces
{
    /// <summary>True when the text gives the function by intervals (the word „dla”).</summary>
    public static bool IsPiecewise(string text) => Word().IsMatch(text);

    public static bool TryParse(string text, [NotNullWhen(true)] out TimeExpr? function, out string name, [NotNullWhen(false)] out ParseError? error)
    {
        function = null;
        name = "f";
        int offset = 0;
        if (Name().Match(text) is { Success: true } named)
        {
            name = named.Groups[1].Value;
            offset = named.Length;
        }

        var pieces = new List<(TimeExpr Function, BigRational Start, BigRational? End, int Position)>();
        foreach ((string piece, int position) in Split(text, offset))
        {
            Match parts = Word().Match(piece);
            if (!parts.Success)
            {
                error = new ParseError(position, "Każdy przedział zapisz jako „funkcja dla warunek”, np. 2 dla 0 ≤ t < 3, 0 dla t ≥ 3.");
                return false;
            }

            string expression = piece[..parts.Index];
            if (!TimeExprParser.TryParsePiece(expression, out TimeExpr? g, out ParseError? inner))
            {
                error = new ParseError(position + inner.Position, inner.Message);
                return false;
            }

            int conditionAt = position + parts.Index + parts.Length;
            if (!TryCondition(piece[(parts.Index + parts.Length)..], out BigRational start, out BigRational? end))
            {
                error = new ParseError(conditionAt, "Warunek przedziału zapisz np. 0 ≤ t < 3 albo t ≥ 3 (granice to liczby).");
                return false;
            }

            pieces.Add((g, start, end, position));
        }

        TimeExpr sum = TimeExpr.Zero;
        for (int i = 0; i < pieces.Count; i++)
        {
            (TimeExpr g, BigRational start, BigRational? end, int position) = pieces[i];
            BigRational? next = i + 1 < pieces.Count ? pieces[i + 1].Start : null;
            if (next is { } following && (following <= start || end is { } given && given != following))
            {
                error = new ParseError(pieces[i + 1].Position, "Przedziały muszą iść po kolei i się stykać: koniec jednego to początek następnego, np. 0 ≤ t < 3, potem t ≥ 3.");
                return false;
            }

            TimeExpr? on = Step(start).TryMultiply(g);
            BigRational? stop = next ?? end;
            TimeExpr? off = stop is { } at ? Step(at).TryMultiply(g) : TimeExpr.Zero;
            if (on is null || off is null)
            {
                error = new ParseError(position, $"Na przedziale od {start} program przesuwa dokładnie tylko wielomiany. Inną funkcję zapisz z argumentem (t − {start}), np. e^(-(t-{start})).");
                return false;
            }

            sum = sum + on - off;
        }

        function = sum;
        error = null;
        return true;
    }

    private static TimeExpr Step(BigRational delay) => TimeExpr.Of(new TimeWave(RationalFunction.One, 0, RationalFunction.Zero, delay: delay));

    // The pieces are separated by „;” or by „,” before the next „… dla …”.
    private static IEnumerable<(string Piece, int Position)> Split(string text, int offset)
    {
        var cuts = new List<int>();
        for (int i = offset; i < text.Length; i++)
        {
            if (text[i] == ';' || (text[i] == ',' && Word().IsMatch(NextPiece(text, i + 1))))
            {
                cuts.Add(i);
            }
        }

        int start = offset;
        foreach (int cut in cuts.Append(text.Length))
        {
            yield return (text[start..cut], start);
            start = cut + 1;
        }
    }

    private static string NextPiece(string text, int from)
    {
        int end = text.IndexOfAny([',', ';'], from);
        return end < 0 ? text[from..] : text[from..end];
    }

    // a ≤ t < b, a < t ≤ b, t ≥ a, t > a, t < b (then a = 0).
    private static bool TryCondition(string condition, out BigRational start, out BigRational? end)
    {
        string c = condition.Replace("<=", "≤", StringComparison.Ordinal).Replace(">=", "≥", StringComparison.Ordinal).Trim();
        start = BigRational.Zero;
        end = null;
        if (Between().Match(c) is { Success: true } between)
        {
            return TryNumber(between.Groups["a"].Value, out start) && (between.Groups["b"].Success ? TryNumber(between.Groups["b"].Value, out BigRational b) && Set(out end, b) : true);
        }

        if (After().Match(c) is { Success: true } after)
        {
            return TryNumber(after.Groups["a"].Value, out start);
        }

        return Before().Match(c) is { Success: true } before && TryNumber(before.Groups["b"].Value, out BigRational last) && Set(out end, last);
    }

    private static bool Set(out BigRational? target, BigRational value)
    {
        target = value;
        return true;
    }

    private static bool TryNumber(string text, out BigRational value)
    {
        value = BigRational.Zero;
        if (!TimeExprParser.TryParse(text, out TimeExpr? number, out _) || !number.IsConstant(out RationalFunction constant)
            || ParamValue.AsNumber(constant) is not { Sign: >= 0 } found)
        {
            return false;
        }

        value = found;
        return true;
    }

    [GeneratedRegex(@"\s+dla\s+")]
    private static partial Regex Word();

    [GeneratedRegex(@"^\s*(\p{L})\s*\(\s*t\s*\)\s*=")]
    private static partial Regex Name();

    [GeneratedRegex(@"^(?<a>[^<≤]+?)\s*[<≤]\s*t\s*(?:[<≤]\s*(?<b>.+?))?$")]
    private static partial Regex Between();

    [GeneratedRegex(@"^t\s*[>≥]\s*(?<a>.+)$")]
    private static partial Regex After();

    [GeneratedRegex(@"^t\s*[<≤]\s*(?<b>.+)$")]
    private static partial Regex Before();
}
