// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// Compact one-line form of a <see cref="MathNode"/> with Unicode characters, as on the blackboard:
/// <c>G₁G₂/(1 + G₁G₂H₁)</c>, <c>s² + 2s + 4</c>, <c>−H₁/(1 + G₁G₂H₁)</c>, <c>Kₚ</c>, <c>0,5s</c>.
/// Products without a sign (<c>·</c> only before a number or after a fallback subscript), the minus sign <c>−</c>,
/// subscripts and integer exponents as Unicode sub- and superscripts; a subscript with a character that has no
/// subscript form falls back to <c>_</c> (<c>G_z1</c>), any other exponent to <c>^</c> (<c>s^(1/2)</c>).
/// Decimal numbers use the decimal comma.
/// </summary>
// Zamienia drzewo wzoru na jednolinijkowy tekst Unicode jak na tablicy, np. G₁G₂/(1 + G₁G₂H₁).
public static class UnicodeFormatter
{
    // Typograficzny znak minus (dłuższy niż łącznik).
    private const char MinusSign = '−';
    // Cyfry w indeksie górnym, od 0 do 9.
    private const string Superscripts = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    // Tablica: znak → ten sam znak w indeksie dolnym (tylko te, które Unicode ma).
    private static readonly Dictionary<char, char> Subscripts = new()
    {
        ['0'] = '₀',
        ['1'] = '₁',
        ['2'] = '₂',
        ['3'] = '₃',
        ['4'] = '₄',
        ['5'] = '₅',
        ['6'] = '₆',
        ['7'] = '₇',
        ['8'] = '₈',
        ['9'] = '₉',
        ['a'] = 'ₐ',
        ['e'] = 'ₑ',
        ['h'] = 'ₕ',
        ['i'] = 'ᵢ',
        ['j'] = 'ⱼ',
        ['k'] = 'ₖ',
        ['l'] = 'ₗ',
        ['m'] = 'ₘ',
        ['n'] = 'ₙ',
        ['o'] = 'ₒ',
        ['p'] = 'ₚ',
        ['r'] = 'ᵣ',
        ['s'] = 'ₛ',
        ['t'] = 'ₜ',
        ['u'] = 'ᵤ',
        ['v'] = 'ᵥ',
        ['x'] = 'ₓ',
        ['β'] = 'ᵦ',
        ['γ'] = 'ᵧ',
        ['ρ'] = 'ᵨ',
        ['φ'] = 'ᵩ',
        ['χ'] = 'ᵪ',
        [','] = ',',
    };

    // Binding strength of a formatted piece, weakest first; a piece is wrapped in parentheses when its context needs more.
    // Siła wiązania kawałka tekstu, od najsłabszej; słabszy w mocniejszym miejscu dostaje nawias.
    private enum Level
    {
        // Równanie, wiersz, tekst.
        Loose,          // equation, row, text
        // Suma.
        Sum,            // a + b
        // Negacja.
        Negation,       // −a
        // Mnożenie i dzielenie.
        Multiplicative, // ab, a/b, 3/4
        // Potęga.
        Power,          // a²
        // Atom: liczba, symbol, nawias.
        Atom,           // 2, 0,5, G₁, (…)
    }

    // A formatted piece; Open marks text ending in a fallback subscript (G_z1), which must not touch what follows.
    // Kawałek tekstu z siłą wiązania; Open oznacza indeks zapisany przez „_”, po którym nie można niczego dokleić.
    private readonly record struct Piece(string Text, Level Level, bool Open = false);

    /// <summary>The Unicode text of <paramref name="node"/>.</summary>
    // Tekst Unicode całego wzoru.
    public static string Format(MathNode node)
    {
        // Węzeł nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Piszemy węzeł i zwracamy tekst.
        return Write(node).Text;
    }

    // Tekst jednego węzła; switch po typie węzła.
    private static Piece Write(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number n => WriteNumber(n),
        // Symbol z indeksem dolnym.
        MathNode.Symbol s => WriteSymbol(s),
        // Suma.
        MathNode.Sum sum => WriteSum(sum),
        // Iloczyn.
        MathNode.Product p => WriteProduct(p),
        // Ułamek w jednej linii: licznik/mianownik z nawiasami, gdy trzeba.
        MathNode.Fraction f => new($"{Wrapped(f.Numerator, Level.Multiplicative).Text}/{Wrapped(f.Denominator, Level.Power).Text}", Level.Multiplicative),
        // Potęga.
        MathNode.Power p => WritePower(p),
        // Nawias.
        MathNode.Group g => new($"({Write(g.Inner).Text})", Level.Atom),
        // Równanie.
        MathNode.Equation e => new(string.Join(" = ", e.Sides.Select(side => Write(side).Text)), Level.Loose),
        // Tekst wprost.
        MathNode.Text t => new(t.Value, Level.Loose),
        // Wiersz elementów.
        MathNode.Row r => new(string.Join(" ", r.Items.Select(item => Write(item).Text)), Level.Loose),
        // Macierz.
        MathNode.Matrix m => WriteMatrix(m),
        // Pierwiastek.
        MathNode.Root r => WriteRoot(r),
        // Funkcja.
        MathNode.Function f => WriteFunction(f),
        // Pochodna.
        MathNode.Derivative d => WriteDerivative(d),
        // Wartość w punkcie.
        MathNode.Evaluated e => WriteEvaluated(e),
        // Granica jednostronna 0⁺ albo 0⁻.
        MathNode.OneSided o => new($"{Wrapped(o.Value, Level.Atom).Text}{(o.FromRight ? "⁺" : "⁻")}", Level.Atom),
        // Skok jednostkowy.
        MathNode.Step s => new($"1({Write(s.Argument).Text})", Level.Atom),
        // Delta Diraca.
        MathNode.Delta d => new($"δ({Write(d.Argument).Text})", Level.Atom),
        // Wyróżnienie: tekst wnętrza bez zmian.
        MathNode.Highlight h => Write(h.Inner),
        // Skreślenie.
        MathNode.Cancel c => WriteCancel(c),
        // Granica lim(x→a).
        MathNode.Limit l => new($"lim({Write(l.Variable).Text}→{Write(l.Target).Text}) {(l.Expression is MathNode.Row ? Write(l.Expression) : Wrapped(l.Expression, Level.Multiplicative)).Text}", Level.Multiplicative),
        // Wynik w ramce ⟦…⟧.
        MathNode.Boxed b => new($"⟦{Write(b.Inner).Text}⟧", Level.Atom),
        // Łańcuch równości: wiersze pod sobą, lewe strony dopełnione spacjami.
        MathNode.AlignedChain a => new(string.Join("\n", a.Rows.Select(row => $"{(row.Left is null ? "" : Write(row.Left).Text).PadRight(ChainWidth(a))} = {Write(row.Right).Text}")), Level.Loose),
        // Nieznany węzeł to błąd programu.
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    // Liczba jako tekst.
    private static Piece WriteNumber(MathNode.Number number)
    {
        // Wartość.
        BigRational value = number.Value;
        // Całkowita…
        if (value.IsInteger)
        {
            // …same cyfry.
            return new(NumberText.Integer(value.Numerator), Level.Atom);
        }

        // Dziesiętna z przecinkiem albo ułamek a/b.
        return number.Style == NumberStyle.Decimal
            ? new(NumberText.Decimal(value, number.Separator ?? ','), Level.Atom)
            : new($"{NumberText.Integer(value.Numerator)}/{NumberText.Integer(value.Denominator)}", Level.Multiplicative);
    }

    // Symbol z indeksem dolnym.
    private static Piece WriteSymbol(MathNode.Symbol symbol)
    {
        // Bez indeksu…
        if (symbol.Subscript is not { } subscript)
        {
            // …sama litera.
            return new(symbol.Letter, Level.Atom);
        }

        // Gdy każdy znak indeksu ma wersję dolną…
        if (subscript.All(Subscripts.ContainsKey))
        {
            // …dopisujemy indeks dolny (G₁).
            return new(symbol.Letter + string.Concat(subscript.Select(c => Subscripts[c])), Level.Atom);
        }

        // Inaczej zapis przez podkreślenie (G_z1), oznaczony jako „otwarty”.
        return new($"{symbol.Letter}_{subscript}", Level.Atom, Open: true);
    }

    // Suma ze znakami.
    private static Piece WriteSum(MathNode.Sum sum)
    {
        // Jeden dodatni składnik…
        if (sum.Terms is [{ Negative: false } single])
        {
            // …to sam składnik.
            return Write(single.Node);
        }

        // Budowniczy tekstu.
        var text = new StringBuilder();
        // Czy ostatni kawałek jest „otwarty”.
        bool open = false;
        // Przechodzimy po składnikach.
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            // Bieżący składnik.
            MathNode.SumTerm term = sum.Terms[i];
            // Znak przed składnikiem.
            text.Append((i, term.Negative) switch
            {
                // Pierwszy dodatni: nic.
                (0, false) => "",
                // Pierwszy ujemny: minus.
                (0, true) => MinusSign.ToString(),
                // Kolejny dodatni: „ + ”.
                (_, false) => " + ",
                // Kolejny ujemny: „ − ”.
                (_, true) => $" {MinusSign} ",
            });
            // Tekst składnika (w nawiasie, gdy słabszy od mnożenia).
            Piece piece = Wrapped(term.Node, Level.Multiplicative);
            // Dopisujemy go.
            text.Append(piece.Text);
            // Zapamiętujemy, czy jest otwarty.
            open = piece.Open;
        }

        // Tekst i siła wiązania (jeden ujemny składnik to negacja).
        return new(text.ToString(), sum.Terms.Count == 1 ? Level.Negation : Level.Sum, open);
    }

    // Factors side by side; a fraction number (3/4) and a fraction followed by other factors always in parentheses, so that 3/4s is never read as 3/(4s).
    // Iloczyn: czynniki obok siebie, ułamki liczbowe w nawiasie, żeby 3/4s nie czytać jako 3/(4s).
    private static Piece WriteProduct(MathNode.Product product)
    {
        // Budowniczy tekstu.
        var text = new StringBuilder();
        // Poprzedni kawałek.
        Piece previous = default;
        // Przechodzimy po czynnikach.
        for (int i = 0; i < product.Factors.Count; i++)
        {
            // Bieżący czynnik.
            MathNode factor = product.Factors[i];
            // Liczba ułamkowa w nawiasie; inne czynniki z nawiasem według siły wiązania (ułamek przed innymi czynnikami też).
            Piece piece = factor is MathNode.Number { Value.IsInteger: false, Style: NumberStyle.Fraction }
                ? new($"({Write(factor).Text})", Level.Atom)
                : Wrapped(factor, i == 0 && !(factor is MathNode.Fraction && product.Factors.Count > 1) ? Level.Multiplicative : Level.Power);
            // Kropkę mnożenia wstawiamy przed liczbą albo po otwartym indeksie (inaczej cyfry by się skleiły).
            if (i > 0 && (previous.Open || (piece.Text.Length > 0 && char.IsAsciiDigit(piece.Text[0]))))
            {
                // Kropka mnożenia.
                text.Append('·');
            }

            // Dopisujemy czynnik.
            text.Append(piece.Text);
            // Zapamiętujemy go jako poprzedni.
            previous = piece;
        }

        // Tekst iloczynu.
        return new(text.ToString(), Level.Multiplicative, previous.Open);
    }

    // √x, √(x + 1), ³√x; a root is a power-level piece, so it is bracketed as a base: (√2)².
    // Pierwiastek: √x, √(x + 1), ³√x.
    private static Piece WriteRoot(MathNode.Root root)
    {
        // Liczba pod pierwiastkiem (w nawiasie, gdy złożona).
        Piece radicand = Wrapped(root.Radicand, Level.Atom);
        // Stopień pierwiastka jako tekst.
        string index = root.Index switch
        {
            // Brak stopnia: pierwiastek kwadratowy.
            null => "",
            // Stopień całkowity w indeksie górnym.
            MathNode.Number { Value.IsInteger: true } n => Superscript(NumberText.Integer(n.Value.Numerator)),
            // Inny stopień w nawiasie.
            _ => $"({Write(root.Index).Text})",
        };
        // Tekst pierwiastka.
        return new($"{index}√{radicand.Text}", Level.Power);
    }

    // Funkcja z nawiasami.
    private static Piece WriteFunction(MathNode.Function function)
    {
        // Nazwa funkcji.
        string name = function.Name;
        // Wybór nawiasów.
        return function.Brackets switch
        {
            // Okrągłe.
            FunctionBrackets.Round => new($"{name}({Write(function.Argument).Text})", Level.Atom),
            // Klamrowe.
            FunctionBrackets.Curly => new($"{name}{{{Write(function.Argument).Text}}}", Level.Atom),
            // Bez nawiasów.
            _ => new($"{name} {Wrapped(function.Argument, Level.Power).Text}", Level.Multiplicative),
        };
    }

    // Pochodna.
    private static Piece WriteDerivative(MathNode.Derivative derivative)
    {
        // Funkcja różniczkowana.
        Piece subject = Wrapped(derivative.Subject, Level.Atom);
        // Zapis primami…
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            // …primy do rzędu 3, wyżej ⁽ⁿ⁾.
            string marks = FormulaWords.PrimeMarks(derivative.Order) ?? $"⁽{Superscript(derivative.Order.ToString(System.Globalization.CultureInfo.InvariantCulture))}⁾";
            // Tekst pochodnej.
            return new(subject.Text + marks, Level.Atom);
        }

        // Rząd w indeksie górnym (dla 1 pomijany).
        string order = derivative.Order == 1 ? "" : Superscript(derivative.Order.ToString(System.Globalization.CultureInfo.InvariantCulture));
        // dⁿx/dtⁿ.
        return new($"d{order}{subject.Text}/d{derivative.Variable}{order}", Level.Multiplicative);
    }

    // x(0⁺); with a variable: F(s)|ₛ₌₋₂ when every character has a subscript form, otherwise F(s)|_(s=−2).
    // Wartość w punkcie: x(0⁺) albo F(s)|ₛ₌₋₂.
    private static Piece WriteEvaluated(MathNode.Evaluated evaluated)
    {
        // Tekst wyrażenia.
        string expression = (evaluated.Expression is MathNode.Row ? Write(evaluated.Expression) : Wrapped(evaluated.Expression, Level.Atom)).Text;
        // Tekst punktu.
        string point = Write(evaluated.Point).Text;
        // Bez zmiennej…
        if (evaluated.Variable is null)
        {
            // …punkt w nawiasie po wyrażeniu.
            return new($"{expression}({point})", Level.Atom);
        }

        // Napis pod kreską „s=−2” (z łącznikiem zamiast minusa).
        string below = $"{Write(evaluated.Variable).Text}={point}".Replace(MinusSign, '-');
        // Próbujemy zapisać go indeksem dolnym.
        string? subscript = TrySubscript(below);
        // Gdy się nie da, zapis |_(…), inaczej z indeksem dolnym.
        return new(subscript is null ? $"{expression}|_({below.Replace('-', MinusSign)})" : $"{expression}|{subscript}", Level.Atom);
    }

    // Zamienia tekst na indeks dolny albo zwraca null, gdy któryś znak nie ma wersji dolnej.
    private static string? TrySubscript(string text)
    {
        // Budowniczy wyniku.
        StringBuilder result = new();
        // Przechodzimy po znakach.
        foreach (char c in text)
        {
            // Znak równości…
            if (c == '=')
            {
                // …dolny ₌.
                result.Append('₌');
            }
            // Minus…
            else if (c == '-')
            {
                // …dolny ₋.
                result.Append('₋');
            }
            // Znak z tablicy indeksów…
            else if (Subscripts.TryGetValue(c, out char sub))
            {
                // …jego wersja dolna.
                result.Append(sub);
            }
            // Inny znak…
            else
            {
                // …nie ma wersji dolnej.
                return null;
            }
        }

        // Gotowy indeks.
        return result.ToString();
    }

    // Every visible character followed by the combining long solidus: a crossed-out factor.
    // Skreślenie: po każdym widocznym znaku znak łączący „ukośna kreska”.
    private static Piece WriteCancel(MathNode.Cancel cancel)
    {
        // Tekst wnętrza.
        Piece inner = Write(cancel.Inner);
        // Budowniczy.
        StringBuilder text = new();
        // Przechodzimy po znakach.
        foreach (char c in inner.Text)
        {
            // Dopisujemy znak.
            text.Append(c);
            // Gdy nie jest spacją…
            if (!char.IsWhiteSpace(c))
            {
                // …dodajemy kreskę skreślenia.
                text.Append('\u0338');
            }
        }

        // Kopia kawałka z nowym tekstem.
        return inner with { Text = text.ToString() };
    }

    // Szerokość lewej strony pierwszego wiersza łańcucha.
    private static int ChainWidth(MathNode.AlignedChain chain) => chain.Rows[0].Left is null ? 0 : Write(chain.Rows[0].Left!).Text.Length;

    // Macierz w kilku liniach z nawiasami ⎡ ⎤.
    private static Piece WriteMatrix(MathNode.Matrix matrix)
    {
        // Teksty wszystkich komórek.
        string[][] cells = matrix.Rows.Select(row => row.Select(cell => Write(cell).Text).ToArray()).ToArray();
        // Szerokość każdej kolumny: najdłuższa komórka.
        int[] widths = Enumerable.Range(0, matrix.ColumnCount)
            .Select(column => cells.Max(row => row[column].Length))
            .ToArray();
        // Każdy wiersz jako tekst.
        string[] rows = cells.Select((row, rowIndex) =>
        {
            // Lewy nawias: górny, środkowy albo dolny kawałek.
            string left = matrix.Rows.Count == 1 || rowIndex == 0 ? "⎡" : rowIndex == matrix.Rows.Count - 1 ? "⎣" : "⎢";
            // Prawy nawias analogicznie.
            string right = matrix.Rows.Count == 1 || rowIndex == 0 ? "⎤" : rowIndex == matrix.Rows.Count - 1 ? "⎦" : "⎥";
            // Komórki dopełnione do szerokości kolumny, oddzielone dwiema spacjami.
            string values = string.Join("  ", row.Select((cell, column) => cell.PadRight(widths[column]))).TrimEnd();
            // Wiersz z nawiasami.
            return left + values + right;
        }).ToArray();
        // Wiersze w kolejnych liniach.
        return new(string.Join("\n", rows), Level.Atom);
    }

    // Potęga.
    private static Piece WritePower(MathNode.Power power)
    {
        // Podstawa (w nawiasie, gdy złożona).
        Piece basePiece = Wrapped(power.Base, Level.Atom);
        // Otwarty indeks też w nawiasie.
        string baseText = basePiece.Open ? $"({basePiece.Text})" : basePiece.Text;
        // Zapis wykładnika.
        return power.Exponent switch
        {
            // Całkowity: indeks górny (s²).
            MathNode.Number { Value.IsInteger: true } n => new(baseText + Superscript(NumberText.Integer(n.Value.Numerator)), Level.Power),
            // Ujemny całkowity: ⁻ i cyfry (s⁻¹).
            MathNode.Sum { Terms: [{ Negative: true, Node: MathNode.Number { Value.IsInteger: true } n }] } =>
                new(baseText + "⁻" + Superscript(NumberText.Integer(n.Value.Numerator)), Level.Power),
            // Inny: ^(…).
            _ => new($"{baseText}^({Write(power.Exponent).Text})", Level.Power),
        };
    }

    // Cyfry w indeksie górnym.
    private static string Superscript(string digits) => string.Concat(digits.Select(d => Superscripts[d - '0']));

    // The piece of node, in parentheses when it binds weaker than its place needs.
    // Tekst węzła, w nawiasie, gdy wiąże słabiej niż wymaga miejsce.
    private static Piece Wrapped(MathNode node, Level needed)
    {
        // Tekst i siła.
        Piece piece = Write(node);
        // Nawias, gdy trzeba.
        return piece.Level < needed ? new($"({piece.Text})", Level.Atom) : piece;
    }
}
