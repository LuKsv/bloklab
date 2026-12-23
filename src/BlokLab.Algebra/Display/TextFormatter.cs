// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// Plain text form of a <see cref="MathNode"/>. Algebraic expressions can be read back by <c>ExprParser</c>:
/// <c>G1*G2/(1 + G1*G2*H1)</c>, <c>s^2 + 2*s + 4</c>, <c>K_p</c>, <c>-H1/(1 + G1*G2*H1)</c>.
/// Matrices are rendered as bracketed rows for readability and are not an <c>ExprParser</c> expression.
/// Explicit <c>*</c> between factors, spaces only around <c>+</c>, <c>-</c> and <c>=</c>, ASCII operators and decimal point;
/// Greek letters stay as they are (<c>ω_n</c>), because the parser reads them. Parentheses are added only where the
/// parser's precedence needs them.
/// </summary>
// Zamienia drzewo wzoru na zwykły tekst, który parser umie przeczytać z powrotem, np. G1*G2/(1 + G1*G2*H1).
public static class TextFormatter
{
    // Binding strength of a formatted piece, weakest first; a piece is wrapped in parentheses when its context needs more.
    // Siła wiązania kawałka tekstu, od najsłabszej; słabszy kawałek w mocniejszym miejscu dostaje nawias.
    private enum Level
    {
        // Równanie, wiersz, tekst: nigdy wewnątrz działania.
        Loose,          // equation, row, text: never inside an operation
        // Suma a + b.
        Sum,            // a + b
        // Negacja −a.
        Negation,       // -a
        // Mnożenie i dzielenie.
        Multiplicative, // a*b, a/b, 3/4
        // Potęga.
        Power,          // a^2
        // Atom: liczba, symbol albo nawias.
        Atom,           // 2, 0.5, G1, (…)
    }

    /// <summary>The text of <paramref name="node"/>.</summary>
    // Tekst całego wzoru.
    public static string Format(MathNode node)
    {
        // Węzeł nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Piszemy węzeł i zwracamy sam tekst.
        return Write(node).Text;
    }

    // Tekst i siła wiązania jednego węzła; switch po typie węzła.
    private static (string Text, Level Level) Write(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number n => WriteNumber(n),
        // Symbol: nazwa jak w parserze.
        MathNode.Symbol s => (SymbolName(s), Level.Atom),
        // Suma.
        MathNode.Sum sum => WriteSum(sum),
        // Iloczyn: czynniki z gwiazdką (kolejne w nawiasie, gdy słabsze od potęgi).
        MathNode.Product p => (string.Join("*", p.Factors.Select((f, i) => Wrapped(f, i == 0 ? Level.Multiplicative : Level.Power))), Level.Multiplicative),
        // Ułamek: licznik/mianownik z nawiasami, gdy trzeba.
        MathNode.Fraction f => ($"{Wrapped(f.Numerator, Level.Multiplicative)}/{Wrapped(f.Denominator, Level.Power)}", Level.Multiplicative),
        // Potęga: podstawa^wykładnik.
        MathNode.Power p => ($"{Wrapped(p.Base, Level.Atom)}^{Exponent(p.Exponent)}", Level.Power),
        // Nawias.
        MathNode.Group g => ($"({Write(g.Inner).Text})", Level.Atom),
        // Równanie: strony połączone „ = ”.
        MathNode.Equation e => (string.Join(" = ", e.Sides.Select(side => Write(side).Text)), Level.Loose),
        // Tekst wprost.
        MathNode.Text t => (t.Value, Level.Loose),
        // Wiersz: elementy oddzielone spacją.
        MathNode.Row r => (string.Join(" ", r.Items.Select(item => Write(item).Text)), Level.Loose),
        // Macierz: wiersze w nawiasach kwadratowych.
        MathNode.Matrix m => ("[" + string.Join("; ", m.Rows.Select(row => string.Join(", ", row.Select(cell => Write(cell).Text)))) + "]", Level.Atom),
        // Pierwiastek.
        MathNode.Root r => WriteRoot(r),
        // Funkcja, np. sin(t).
        MathNode.Function f => WriteFunction(f),
        // Pochodna.
        MathNode.Derivative d => WriteDerivative(d),
        // Wartość w punkcie, np. f(0).
        MathNode.Evaluated e => WriteEvaluated(e),
        // Granica jednostronna, np. 0+.
        MathNode.OneSided o => ($"{Wrapped(o.Value, Level.Atom)}{(o.FromRight ? "+" : "-")}", Level.Atom),
        // Skok jednostkowy 1(t).
        MathNode.Step s => ($"1({Write(s.Argument).Text})", Level.Atom),
        // Delta Diraca.
        MathNode.Delta d => ($"delta({Write(d.Argument).Text})", Level.Atom),
        // Wyróżnienie: sam tekst wnętrza.
        MathNode.Highlight h => Write(h.Inner),
        // Skreślenie.
        MathNode.Cancel c => ($"cancel({Write(c.Inner).Text})", Level.Atom),
        // Granica lim.
        MathNode.Limit l => ($"lim({Write(l.Variable).Text} -> {Write(l.Target).Text}) {(l.Expression is MathNode.Row ? Write(l.Expression).Text : Wrapped(l.Expression, Level.Multiplicative))}", Level.Multiplicative),
        // Ramka wokół wyniku.
        MathNode.Boxed b => ($"box({Write(b.Inner).Text})", Level.Atom),
        // Łańcuch równości: każdy wiersz w nowej linii.
        MathNode.AlignedChain a => (string.Join("\n", ChainLines(a)), Level.Loose),
        // Nieznany węzeł to błąd programu.
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    // Rows under each other with the equals signs in one column: the left sides are padded to the width of the first one.
    // Wiersze łańcucha pod sobą: lewe strony dopełnione spacjami do szerokości pierwszej.
    private static IEnumerable<string> ChainLines(MathNode.AlignedChain chain)
    {
        // Szerokość pierwszej lewej strony.
        int width = chain.Rows[0].Left is null ? 0 : Write(chain.Rows[0].Left!).Text.Length;
        // Każdy wiersz: lewa strona (albo puste miejsce), znak = i prawa strona.
        return chain.Rows.Select(row => $"{(row.Left is null ? "" : Write(row.Left).Text).PadRight(width)} = {Write(row.Right).Text}");
    }

    // Pierwiastek: sqrt(x) albo root(n, x).
    private static (string Text, Level Level) WriteRoot(MathNode.Root root) =>
        root.Index is null
            ? ($"sqrt({Write(root.Radicand).Text})", Level.Atom)
            : ($"root({Write(root.Index).Text}, {Write(root.Radicand).Text})", Level.Atom);

    // Funkcja z nazwą i nawiasami.
    private static (string Text, Level Level) WriteFunction(MathNode.Function function)
    {
        // Nazwa w tekście ASCII…
        string name = function.Name switch
        {
            // …ℒ jako L…
            FormulaWords.Laplace => "L",
            // …ℒ⁻¹ jako L^-1…
            FormulaWords.InverseLaplace => "L^-1",
            // …inne nazwy bez zmian.
            _ => function.Name,
        };
        // Nawiasy według rodzaju.
        return function.Brackets switch
        {
            // Okrągłe: sin(t).
            FunctionBrackets.Round => ($"{name}({Write(function.Argument).Text})", Level.Atom),
            // Klamrowe: L{f(t)} (podwójne klamry w napisie to jedna klamra).
            FunctionBrackets.Curly => ($"{name}{{{Write(function.Argument).Text}}}", Level.Atom),
            // Bez nawiasów: sin t.
            _ => ($"{name} {Wrapped(function.Argument, Level.Power)}", Level.Multiplicative),
        };
    }

    // Pochodna: primy albo zapis Leibniza.
    private static (string Text, Level Level) WriteDerivative(MathNode.Derivative derivative)
    {
        // Funkcja różniczkowana (w nawiasie, gdy złożona).
        string subject = Wrapped(derivative.Subject, Level.Atom);
        // Zapis primami…
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            // …do rzędu 3 apostrofy, wyżej x^(n).
            return (derivative.Order <= 3 ? subject + new string('\'', derivative.Order) : $"{subject}^({derivative.Order})", Level.Atom);
        }

        // Rząd w zapisie Leibniza (dla 1 pomijany).
        string order = derivative.Order == 1 ? "" : $"^{derivative.Order}";
        // dⁿx/dtⁿ.
        return ($"d{order}{subject}/d{derivative.Variable}{order}", Level.Multiplicative);
    }

    // Wartość w punkcie: f(0) albo f|_(t=0).
    private static (string Text, Level Level) WriteEvaluated(MathNode.Evaluated evaluated) =>
        evaluated.Variable is null
            ? ($"{(evaluated.Expression is MathNode.Row ? Write(evaluated.Expression).Text : Wrapped(evaluated.Expression, Level.Atom))}({Write(evaluated.Point).Text})", Level.Atom)
            : ($"{(evaluated.Expression is MathNode.Row ? Write(evaluated.Expression).Text : Wrapped(evaluated.Expression, Level.Atom))}|_({Write(evaluated.Variable).Text}={Write(evaluated.Point).Text})", Level.Atom);

    // Liczba jako tekst.
    private static (string Text, Level Level) WriteNumber(MathNode.Number number)
    {
        // Wartość liczby.
        BigRational value = number.Value;
        // Liczba całkowita…
        if (value.IsInteger)
        {
            // …same cyfry.
            return (NumberText.Integer(value.Numerator), Level.Atom);
        }

        // Zapis dziesiętny (z kropką domyślnie) albo ułamek a/b.
        return number.Style == NumberStyle.Decimal
            ? (NumberText.Decimal(value, number.Separator ?? '.'), Level.Atom)
            : ($"{NumberText.Integer(value.Numerator)}/{NumberText.Integer(value.Denominator)}", Level.Multiplicative);
    }

    // Suma ze znakami.
    private static (string Text, Level Level) WriteSum(MathNode.Sum sum)
    {
        // Jeden dodatni składnik…
        if (sum.Terms is [{ Negative: false } single])
        {
            // …to sam składnik.
            return Write(single.Node);
        }

        // Budowniczy tekstu.
        var text = new System.Text.StringBuilder();
        // Przechodzimy po składnikach.
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            // Bieżący składnik.
            MathNode.SumTerm term = sum.Terms[i];
            // Znak przed składnikiem zależny od pozycji i znaku.
            text.Append((i, term.Negative) switch
            {
                // Pierwszy dodatni: nic.
                (0, false) => "",
                // Pierwszy ujemny: minus.
                (0, true) => "-",
                // Kolejny dodatni: „ + ”.
                (_, false) => " + ",
                // Kolejny ujemny: „ - ”.
                (_, true) => " - ",
            });
            // Składnik (w nawiasie, gdy słabszy od mnożenia).
            text.Append(Wrapped(term.Node, Level.Multiplicative));
        }

        // Tekst i siła wiązania (jeden ujemny składnik to negacja).
        return (text.ToString(), sum.Terms.Count == 1 ? Level.Negation : Level.Sum);
    }

    // The exponent the parser accepts: an integer, a negative one in parentheses (s^(-1)); anything else in parentheses.
    // Wykładnik, który parser przyjmie: liczba całkowita albo coś w nawiasie.
    private static string Exponent(MathNode exponent) => exponent switch
    {
        // Liczba całkowita bez nawiasu.
        MathNode.Number { Value.IsInteger: true } n => NumberText.Integer(n.Value.Numerator),
        // Inne w nawiasie, np. s^(-1).
        _ => $"({Write(exponent).Text})",
    };

    // The text of node, in parentheses when it binds weaker than its place needs.
    // Tekst węzła, w nawiasie, gdy wiąże słabiej niż wymaga miejsce.
    private static string Wrapped(MathNode node, Level needed)
    {
        // Tekst i siła wiązania.
        (string text, Level level) = Write(node);
        // Nawias, gdy siła jest za mała.
        return level < needed ? $"({text})" : text;
    }

    // Back from the displayed subscript to the name (MathNode.FromSymbol): G with 1 → G1, K with p → K_p,
    // G with z1 → G_z1, H with "2,a" → H2_a.
    // Nazwa symbolu z powrotem z indeksu: G z 1 → G1, K z p → K_p.
    private static string SymbolName(MathNode.Symbol symbol)
    {
        // Indeks symbolu.
        string? subscript = symbol.Subscript;
        // Brak indeksu…
        if (subscript is null)
        {
            // …sama litera.
            return symbol.Letter;
        }

        // Indeks z samych cyfr…
        if (subscript.All(char.IsAsciiDigit))
        {
            // …dopisany bez podkreślenia (G1).
            return symbol.Letter + subscript;
        }

        // Pozycja przecinka w indeksie (np. "2,a").
        int comma = subscript.IndexOf(',', StringComparison.Ordinal);
        // Z przecinkiem: H2_a; bez: K_p.
        return comma >= 0
            ? $"{symbol.Letter}{subscript[..comma]}_{subscript[(comma + 1)..]}"
            : $"{symbol.Letter}_{subscript}";
    }
}
