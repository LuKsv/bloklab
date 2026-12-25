// Atrybuty null, wyrażenia regularne; potem przestrzenie nazw projektu.
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// A function given by intervals (LTR-008): „2 dla 0 ≤ t &lt; 3, 0 dla t ≥ 3” becomes Σ gᵢ(t)·[1(t − aᵢ) − 1(t − aᵢ₊₁)], a sum of
/// terms switched on at the ends of the intervals. Polynomials are moved exactly; other functions must be written with (t − aᵢ).
/// </summary>
// Funkcja przedziałami („2 dla 0 ≤ t < 3; 0 dla t ≥ 3”) jako suma przesuniętych skoków; klasa statyczna.
internal static partial class Pieces
{
    /// <summary>True when the text gives the function by intervals (the word „dla”).</summary>
    // Czy tekst zawiera „dla”.
    public static bool IsPiecewise(string text) => Word().IsMatch(text);

    // Czyta funkcję przedziałami.
    public static bool TryParse(string text, [NotNullWhen(true)] out TimeExpr? function, out string name, [NotNullWhen(false)] out ParseError? error)
    {
        // Na razie brak.
        function = null;
        // Domyślna nazwa.
        name = "f";
        // Początek treści.
        int offset = 0;
        // Jest „f(t) =”…
        if (Name().Match(text) is { Success: true } named)
        {
            // …nazwa…
            name = named.Groups[1].Value;
            // …treść za nią.
            offset = named.Length;
        }

        // Przedziały.
        var pieces = new List<(TimeExpr Function, BigRational Start, BigRational? End, int Position)>();
        // Dla każdego przedziału…
        foreach ((string piece, int position) in Split(text, offset))
        {
            // …„funkcja dla warunek”…
            Match parts = Word().Match(piece);
            // …brak…
            if (!parts.Success)
            {
                // …błąd…
                error = new ParseError(position, "Każdy przedział zapisz jako „funkcja dla warunek”, np. 2 dla 0 ≤ t < 3, 0 dla t ≥ 3.");
                // …porażka.
                return false;
            }

            // …funkcja…
            string expression = piece[..parts.Index];
            // …czytamy; błąd…
            if (!TimeExprParser.TryParsePiece(expression, out TimeExpr? g, out ParseError? inner))
            {
                // …przesunięty o pozycję…
                error = new ParseError(position + inner.Position, inner.Message);
                // …porażka.
                return false;
            }

            // …pozycja warunku…
            int conditionAt = position + parts.Index + parts.Length;
            // …czytamy warunek; błąd…
            if (!TryCondition(piece[(parts.Index + parts.Length)..], out BigRational start, out BigRational? end))
            {
                // …komunikat…
                error = new ParseError(conditionAt, "Warunek przedziału zapisz np. 0 ≤ t < 3 albo t ≥ 3 (granice to liczby).");
                // …porażka.
                return false;
            }

            // …dodajemy przedział.
            pieces.Add((g, start, end, position));
        }

        // Suma.
        TimeExpr sum = TimeExpr.Zero;
        // Dla każdego przedziału…
        for (int i = 0; i < pieces.Count; i++)
        {
            // …dane…
            (TimeExpr g, BigRational start, BigRational? end, int position) = pieces[i];
            // …początek następnego…
            BigRational? next = i + 1 < pieces.Count ? pieces[i + 1].Start : null;
            // …nie po kolei albo się nie stykają…
            if (next is { } following && (following <= start || end is { } given && given != following))
            {
                // …błąd…
                error = new ParseError(pieces[i + 1].Position, "Przedziały muszą iść po kolei i się stykać: koniec jednego to początek następnego, np. 0 ≤ t < 3, potem t ≥ 3.");
                // …porażka.
                return false;
            }

            // …g·1(t − a)…
            TimeExpr? on = Step(start).TryMultiply(g);
            // …koniec…
            BigRational? stop = next ?? end;
            // …g·1(t − b)…
            TimeExpr? off = stop is { } at ? Step(at).TryMultiply(g) : TimeExpr.Zero;
            // …nie da się przesunąć…
            if (on is null || off is null)
            {
                // …błąd…
                error = new ParseError(position, $"Na przedziale od {start} program przesuwa dokładnie tylko wielomiany. Inną funkcję zapisz z argumentem (t − {start}), np. e^(-(t-{start})).");
                // …porażka.
                return false;
            }

            // …dodajemy włączenie, odejmujemy wyłączenie.
            sum = sum + on - off;
        }

        // Wynik.
        function = sum;
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Skok 1(t − τ).
    private static TimeExpr Step(BigRational delay) => TimeExpr.Of(new TimeWave(RationalFunction.One, 0, RationalFunction.Zero, delay: delay));

    // The pieces are separated by „;” or by „,” before the next „… dla …”.
    private static IEnumerable<(string Piece, int Position)> Split(string text, int offset)
    {
        // Miejsca cięcia.
        var cuts = new List<int>();
        // Dla każdego znaku…
        for (int i = offset; i < text.Length; i++)
        {
            // …średnik albo przecinek przed „… dla …”…
            if (text[i] == ';' || (text[i] == ',' && Word().IsMatch(NextPiece(text, i + 1))))
            {
                // …cięcie.
                cuts.Add(i);
            }
        }

        // Początek.
        int start = offset;
        // Dla każdego cięcia…
        foreach (int cut in cuts.Append(text.Length))
        {
            // …kawałek…
            yield return (text[start..cut], start);
            // …dalej.
            start = cut + 1;
        }
    }

    // Tekst do następnego separatora.
    private static string NextPiece(string text, int from)
    {
        // Koniec.
        int end = text.IndexOfAny([',', ';'], from);
        // Kawałek.
        return end < 0 ? text[from..] : text[from..end];
    }

    // a ≤ t < b, a < t ≤ b, t ≥ a, t > a, t < b (then a = 0).
    private static bool TryCondition(string condition, out BigRational start, out BigRational? end)
    {
        // Zamiana <= i >=.
        string c = condition.Replace("<=", "≤", StringComparison.Ordinal).Replace(">=", "≥", StringComparison.Ordinal).Trim();
        // Domyślnie od 0.
        start = BigRational.Zero;
        // Bez końca.
        end = null;
        // a ≤ t < b…
        if (Between().Match(c) is { Success: true } between)
        {
            // …liczby.
            return TryNumber(between.Groups["a"].Value, out start) && (between.Groups["b"].Success ? TryNumber(between.Groups["b"].Value, out BigRational b) && Set(out end, b) : true);
        }

        // t ≥ a…
        if (After().Match(c) is { Success: true } after)
        {
            // …liczba.
            return TryNumber(after.Groups["a"].Value, out start);
        }

        // t < b (od 0).
        return Before().Match(c) is { Success: true } before && TryNumber(before.Groups["b"].Value, out BigRational last) && Set(out end, last);
    }

    // Ustawia wartość; zwraca true.
    private static bool Set(out BigRational? target, BigRational value)
    {
        // Wartość.
        target = value;
        // Sukces.
        return true;
    }

    // Czyta liczbę nieujemną.
    private static bool TryNumber(string text, out BigRational value)
    {
        // Domyślnie 0.
        value = BigRational.Zero;
        // Nie liczba nieujemna…
        if (!TimeExprParser.TryParse(text, out TimeExpr? number, out _) || !number.IsConstant(out RationalFunction constant)
            || ParamValue.AsNumber(constant) is not { Sign: >= 0 } found)
        {
            // …porażka.
            return false;
        }

        // Wartość.
        value = found;
        // Sukces.
        return true;
    }

    // Wzorzec „ dla ”.
    [GeneratedRegex(@"\s+dla\s+")]
    private static partial Regex Word();

    // Wzorzec „f(t) =”.
    [GeneratedRegex(@"^\s*(\p{L})\s*\(\s*t\s*\)\s*=")]
    private static partial Regex Name();

    // Wzorzec a ≤ t < b.
    [GeneratedRegex(@"^(?<a>[^<≤]+?)\s*[<≤]\s*t\s*(?:[<≤]\s*(?<b>.+?))?$")]
    private static partial Regex Between();

    // Wzorzec t ≥ a.
    [GeneratedRegex(@"^t\s*[>≥]\s*(?<a>.+)$")]
    private static partial Regex After();

    // Wzorzec t < b.
    [GeneratedRegex(@"^t\s*[<≤]\s*(?<b>.+)$")]
    private static partial Regex Before();
}
