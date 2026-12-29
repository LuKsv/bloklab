// Biblioteka do budowania XML (XElement).
using System.Xml.Linq;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// MathML Core markup of a <see cref="MathNode"/> for the browser: <c>&lt;math&gt;</c> with <c>mfrac</c>, <c>msub</c>,
/// <c>msup</c>, <c>msubsup</c>, <c>mrow</c>, <c>mi</c>, <c>mn</c>, <c>mo</c> and <c>mtext</c> only. Built with
/// <see cref="XElement"/>, so text is always escaped. Minus as <c>−</c>, decimal comma (<c>0,5</c>), invisible times
/// between factors (<c>·</c> before a number), parentheses only where precedence needs them.
/// </summary>
// Zamienia drzewo wzoru na znaczniki MathML (wzory w przeglądarce i w oknie Forms).
public static class MathMLFormatter
{
    /// <summary>The MathML namespace.</summary>
    // Przestrzeń nazw MathML, dodawana do każdego znacznika.
    public static readonly XNamespace Namespace = "http://www.w3.org/1998/Math/MathML";

    // Typograficzny znak minus.
    private const string MinusSign = "−";
    // Niewidoczny znak mnożenia między czynnikami (czytniki ekranu go rozumieją).
    private const string InvisibleTimes = "⁢";

    // Binding strength of a formatted piece, weakest first; a piece is wrapped in parentheses when its context needs more.
    // Siła wiązania kawałka, od najsłabszej.
    private enum Level
    {
        // Równanie, wiersz, tekst.
        Loose,    // equation, row, text
        // Suma.
        Sum,      // a + b
        // Negacja.
        Negation, // −a
        // Iloczyn.
        Product,  // a b
        // Potęga.
        Power,    // a²
        // Atom.
        Atom,     // 2, G₁, fraction bar, (…)
    }

    // Kawałek wyniku: znacznik XML i jego siła wiązania.
    private readonly record struct Piece(XElement Element, Level Level);

    /// <summary>
    /// The markup of <paramref name="node"/>: <c>&lt;math display="block"&gt;</c> when <paramref name="block"/>
    /// (a formula on its own line), otherwise inline <c>&lt;math&gt;</c>.
    /// </summary>
    // Tekst MathML wzoru (bez wcięć i nowych linii).
    public static string Format(MathNode node, bool block = false) => ToElement(node, block).ToString(SaveOptions.DisableFormatting);

    /// <summary>The <c>&lt;math&gt;</c> element of <paramref name="node"/> (see <see cref="Format"/>).</summary>
    // Znacznik <math> dla wzoru.
    public static XElement ToElement(MathNode node, bool block = false)
    {
        // Węzeł nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Znacznik <math> z zapisanym węzłem w środku.
        var math = new XElement(Namespace + "math", Write(node).Element);
        // Wzór w osobnej linii…
        if (block)
        {
            // …dostaje atrybut display="block".
            math.SetAttributeValue("display", "block");
        }

        // Gotowy znacznik.
        return math;
    }

    // Znacznik jednego węzła; switch po typie węzła.
    private static Piece Write(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number n => new(WriteNumber(n), Level.Atom),
        // Symbol.
        MathNode.Symbol s => new(WriteSymbol(s), Level.Atom),
        // Suma.
        MathNode.Sum sum => WriteSum(sum),
        // Iloczyn.
        MathNode.Product p => WriteProduct(p),
        // Ułamek mfrac (licznik, mianownik).
        MathNode.Fraction f => new(M("mfrac", Write(f.Numerator).Element, Write(f.Denominator).Element), Level.Atom),
        // Potęga.
        MathNode.Power p => WritePower(p),
        // Nawias.
        MathNode.Group g => new(Parenthesized(Write(g.Inner).Element), Level.Atom),
        // Równanie: strony przeplecione znakiem „=”.
        MathNode.Equation e => new(M("mrow", Interleave(e.Sides.Select(side => Write(side).Element), () => Mo("="))), Level.Loose),
        // Tekst w mtext.
        MathNode.Text t => new(M("mtext", t.Value), Level.Loose),
        // Wiersz elementów w mrow.
        MathNode.Row r => new(M("mrow", r.Items.Select(item => Write(item).Element)), Level.Loose),
        // Macierz.
        MathNode.Matrix m => WriteMatrix(m),
        // Pierwiastek: msqrt (kwadratowy) albo mroot (ze stopniem).
        MathNode.Root r => new(r.Index is null ? M("msqrt", Write(r.Radicand).Element) : M("mroot", Write(r.Radicand).Element, Write(r.Index).Element), Level.Atom),
        // Funkcja.
        MathNode.Function f => WriteFunction(f),
        // Pochodna.
        MathNode.Derivative d => WriteDerivative(d),
        // Wartość w punkcie.
        MathNode.Evaluated e => WriteEvaluated(e),
        // Granica jednostronna: wykładnik + albo −.
        MathNode.OneSided o => new(M("msup", Wrapped(o.Value, Level.Atom), Mo(o.FromRight ? "+" : MinusSign)), Level.Power),
        // Skok jednostkowy 1(t).
        MathNode.Step s => new(M("mrow", M("mn", "1"), Parenthesized(Write(s.Argument).Element)), Level.Atom),
        // Delta Diraca δ(t).
        MathNode.Delta d => new(M("mrow", M("mi", "δ"), Parenthesized(Write(d.Argument).Element)), Level.Atom),
        // Wyróżnienie: klasa CSS zależna od rodzaju (nowe, zastąpione, uwaga).
        MathNode.Highlight h => WriteClass(h.Inner, h.Kind switch { HighlightKind.New => "bl-new", HighlightKind.Replaced => "bl-replaced", _ => "bl-note" }),
        // Skreślenie: klasa bl-cancel.
        MathNode.Cancel c => WriteClass(c.Inner, "bl-cancel"),
        // Granica lim.
        MathNode.Limit l => WriteLimit(l),
        // Ramka: klasa bl-boxed.
        MathNode.Boxed b => WriteClass(b.Inner, "bl-boxed", Level.Atom),
        // Łańcuch równości.
        MathNode.AlignedChain a => WriteChain(a),
        // Nieznany węzeł to błąd programu.
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    // Liczba jako znacznik.
    private static XElement WriteNumber(MathNode.Number number)
    {
        // Wartość.
        BigRational value = number.Value;
        // Całkowita…
        if (value.IsInteger)
        {
            // …cyfry w mn.
            return M("mn", NumberText.Integer(value.Numerator));
        }

        // Dziesiętna w mn albo ułamek mfrac z dwóch liczb.
        return number.Style == NumberStyle.Decimal
            ? M("mn", NumberText.Decimal(value, number.Separator ?? ','))
            : M("mfrac", M("mn", NumberText.Integer(value.Numerator)), M("mn", NumberText.Integer(value.Denominator)));
    }

    // Symbol: msub z literą i indeksem albo sama litera mi.
    private static XElement WriteSymbol(MathNode.Symbol symbol) =>
        symbol.Subscript is { } subscript ? M("msub", M("mi", symbol.Letter), Subscript(subscript)) : M("mi", symbol.Letter);

    // A subscript: runs of digits as mn, each letter as mi, a comma as mo (G₁₀, Kₚ, G with z1, H with 2,a).
    // Indeks dolny rozbity na cyfry, litery i przecinki.
    private static XElement Subscript(string subscript)
    {
        // Lista znaczników.
        var tokens = new List<XElement>();
        // Pozycja w napisie.
        int i = 0;
        // Przechodzimy po znakach indeksu.
        while (i < subscript.Length)
        {
            // Cyfra…
            if (char.IsAsciiDigit(subscript[i]))
            {
                // …początek ciągu cyfr…
                int start = i;
                // …idziemy do końca cyfr…
                while (i < subscript.Length && char.IsAsciiDigit(subscript[i]))
                {
                    // …przesuwamy pozycję.
                    i++;
                }

                // Cały ciąg cyfr jako jedna liczba mn.
                tokens.Add(M("mn", subscript[start..i]));
            }
            // Inny znak:
            else
            {
                // Przecinek jako mo, litera jako mi.
                tokens.Add(subscript[i] == ',' ? Mo(",") : M("mi", subscript[i].ToString()));
                // Następny znak.
                i++;
            }
        }

        // Jeden znacznik zostaje sam, kilka łączymy w mrow.
        return tokens is [XElement single] ? single : M("mrow", tokens);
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

        // Lista znaczników.
        var children = new List<XElement>();
        // Przechodzimy po składnikach.
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            // Bieżący składnik.
            MathNode.SumTerm term = sum.Terms[i];
            // Znak przed każdym oprócz pierwszego dodatniego…
            if (i > 0 || term.Negative)
            {
                // …minus albo plus.
                children.Add(Mo(term.Negative ? MinusSign : "+"));
            }

            // Składnik (w nawiasie, gdy słabszy od iloczynu).
            children.Add(Wrapped(term.Node, Level.Product));
        }

        // Suma w mrow; jeden ujemny składnik to negacja.
        return new(M("mrow", children), sum.Terms.Count == 1 ? Level.Negation : Level.Sum);
    }

    // Iloczyn czynników.
    private static Piece WriteProduct(MathNode.Product product)
    {
        // Lista znaczników.
        var children = new List<XElement>();
        // Przechodzimy po czynnikach.
        for (int i = 0; i < product.Factors.Count; i++)
        {
            // Bieżący czynnik.
            MathNode factor = product.Factors[i];
            // Przed każdym oprócz pierwszego…
            if (i > 0)
            {
                // …kropka przed liczbą, inaczej niewidoczne mnożenie.
                children.Add(Mo(factor is MathNode.Number ? "·" : InvisibleTimes));
            }

            // Czynnik (kolejne w nawiasie, gdy słabsze od potęgi).
            children.Add(Wrapped(factor, i == 0 ? Level.Product : Level.Power));
        }

        // Iloczyn w mrow.
        return new(M("mrow", children), Level.Product);
    }

    // The marks without a MathML Core element (highlight, cancel, frame) travel as a class on an mrow; the stylesheet draws them.
    // Wnętrze w mrow z klasą CSS (kolor, skreślenie, ramka rysuje arkusz stylów).
    private static Piece WriteClass(MathNode inner, string cssClass, Level? level = null)
    {
        // Znacznik wnętrza.
        Piece piece = Write(inner);
        // Otaczający mrow.
        var row = M("mrow", piece.Element);
        // Klasa CSS.
        row.SetAttributeValue("class", cssClass);
        // Siła podana albo siła wnętrza.
        return new(row, level ?? piece.Level);
    }

    // Funkcja z argumentem.
    private static Piece WriteFunction(MathNode.Function function)
    {
        // Nazwa funkcji…
        XElement name = function.Name switch
        {
            // …ℒ⁻¹ jako msup z wykładnikiem −1…
            FormulaWords.InverseLaplace => M("msup", M("mi", FormulaWords.Laplace), M("mrow", Mo(MinusSign), M("mn", "1"))),
            // …nazwa z indeksem (U_R, E_1) jako msub, jak w zeszycie…
            [var letter, '_', .. var index] when index.Length > 0 => M("msub", M("mi", letter.ToString()), M("mi", index)),
            // …inne nazwy jako mi.
            _ => M("mi", function.Name),
        };
        // Znane funkcje (sin, cos, …) oprócz ℒ…
        if (FormulaWords.IsKnownFunction(function.Name) && function.Name is not (FormulaWords.Laplace or FormulaWords.InverseLaplace))
        {
            // …pisane prostą czcionką, nie kursywą.
            name.SetAttributeValue("mathvariant", "normal");
        }

        // Znacznik argumentu.
        Piece argument = Write(function.Argument);
        // Wybór nawiasów (⁡ to niewidoczny znak „zastosowanie funkcji”).
        return function.Brackets switch
        {
            // Okrągłe.
            FunctionBrackets.Round => new(M("mrow", name, Mo("\u2061"), Mo("("), argument.Element, Mo(")")), Level.Atom),
            // Klamrowe.
            FunctionBrackets.Curly => new(M("mrow", name, Mo("\u2061"), Mo("{"), argument.Element, Mo("}")), Level.Atom),
            // Bez nawiasów: argument w nawiasie tylko, gdy słabszy od potęgi.
            _ => new(M("mrow", name, Mo("\u2061"), Wrapped(function.Argument, Level.Power)), Level.Product),
        };
    }

    // Pochodna.
    private static Piece WriteDerivative(MathNode.Derivative derivative)
    {
        // Funkcja różniczkowana (w nawiasie, gdy złożona).
        XElement subject = Wrapped(derivative.Subject, Level.Atom);
        // Zapis primami…
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            // …apostrofy do rzędu 3, wyżej (n)…
            string marks = FormulaWords.PrimeMarks(derivative.Order) ?? $"({derivative.Order})";
            // …jako wykładnik msup.
            return new(M("msup", subject, Mo(marks)), Level.Atom);
        }

        // Pomocnicza: d albo d z wykładnikiem rzędu (dla 1 bez wykładnika).
        XElement Dee(XElement what) => derivative.Order == 1 ? what : M("msup", what, M("mn", derivative.Order.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        // Zapis Leibniza: ułamek dⁿx / dtⁿ.
        return new(
            M(
                "mfrac",
                M("mrow", Dee(M("mi", "d")), subject),
                M("mrow", M("mi", "d"), Dee(M("mi", derivative.Variable)))),
            Level.Atom);
    }

    // Wartość w punkcie.
    private static Piece WriteEvaluated(MathNode.Evaluated evaluated)
    {
        // Wyrażenie (wiersz bez nawiasu, inne w nawiasie, gdy złożone).
        XElement expression = evaluated.Expression is MathNode.Row ? Write(evaluated.Expression).Element : Wrapped(evaluated.Expression, Level.Atom);
        // Znacznik punktu.
        XElement point = Write(evaluated.Point).Element;
        // Bez zmiennej: punkt w nawiasie; ze zmienną: kreska z indeksem „zmienna=punkt”.
        return evaluated.Variable is null
            ? new(M("mrow", expression, Parenthesized(point)), Level.Atom)
            : new(M("msub", M("mrow", expression, Mo("|")), M("mrow", Write(evaluated.Variable).Element, Mo("="), point)), Level.Atom);
    }

    // Granica: lim z podpisem „x→a” pod spodem (munder), potem wyrażenie.
    private static Piece WriteLimit(MathNode.Limit limit) =>
        new(
            M(
                "mrow",
                M("munder", M("mo", "lim"), M("mrow", Write(limit.Variable).Element, Mo("→"), Write(limit.Target).Element)),
                limit.Expression is MathNode.Row ? Write(limit.Expression).Element : Wrapped(limit.Expression, Level.Product)),
            Level.Product);

    // A two-column table: the left sides right-aligned, then "= right side" left-aligned, so the equals signs line up.
    // Tabela dwukolumnowa: lewe strony do prawej, „= prawa” do lewej, znaki = w jednej kolumnie.
    private static Piece WriteChain(MathNode.AlignedChain chain)
    {
        // Każdy wiersz łańcucha jako mtr z dwiema komórkami mtd.
        List<XElement> rows = [.. chain.Rows.Select(row => M(
            "mtr",
            M("mtd", row.Left is null ? new XElement(Namespace + "mrow") : Write(row.Left).Element),
            M("mtd", M("mrow", Mo("="), Write(row.Right).Element))))];
        // Tabela mtable.
        var table = M("mtable", rows);
        // Wyrównanie kolumn.
        table.SetAttributeValue("columnalign", "right left");
        // Tabela jako atom.
        return new(table, Level.Atom);
    }

    // Macierz w nawiasach kwadratowych.
    private static Piece WriteMatrix(MathNode.Matrix matrix)
    {
        // The emphasis travels as data attributes (ignored by MathML renderers, read by the Windows Forms layout).
        // Wiersze tabeli (mtr) z komórkami (mtd).
        List<object> table = [.. matrix.Rows.Select(row => M("mtr", row.Select(cell => M("mtd", Write(cell).Element))))];
        // Wyróżniona kolumna…
        if (matrix.EmphasisColumn is { } column)
        {
            // …jako atrybut data-emphasis-column.
            table.Add(new XAttribute("data-emphasis-column", column));
        }

        // Wyróżnione wiersze…
        if (matrix.EmphasisRows.Count > 0)
        {
            // …jako atrybut z listą numerów.
            table.Add(new XAttribute("data-emphasis-rows", string.Join(",", matrix.EmphasisRows)));
        }

        // Tabela w nawiasach [ ].
        return new(M("mrow", Mo("["), M("mtable", table), Mo("]")), Level.Atom);
    }

    // A symbol with a subscript as the base: msubsup (ωₙ²); a fraction or anything looser as the base: in parentheses.
    // Potęga.
    private static Piece WritePower(MathNode.Power power)
    {
        // Znacznik wykładnika.
        XElement exponent = Write(power.Exponent).Element;
        // Podstawa to symbol z indeksem…
        if (power.Base is MathNode.Symbol { Subscript: { } subscript } symbol)
        {
            // …msubsup: indeks dolny i górny razem (ωₙ²).
            return new(M("msubsup", M("mi", symbol.Letter), Subscript(subscript), exponent), Level.Power);
        }

        // Znacznik podstawy.
        Piece basePiece = Write(power.Base);
        // Podstawa słabsza od atomu albo ułamek w nawiasie.
        XElement baseElement = basePiece.Level < Level.Atom || power.Base is MathNode.Fraction || IsFractionNumber(power.Base)
            ? Parenthesized(basePiece.Element)
            : basePiece.Element;
        // Potęga msup.
        return new(M("msup", baseElement, exponent), Level.Power);
    }

    // Czy węzeł jest liczbą zapisaną jako ułamek.
    private static bool IsFractionNumber(MathNode node) => node is MathNode.Number { Value.IsInteger: false, Style: NumberStyle.Fraction };

    // Znacznik węzła, w nawiasie, gdy wiąże słabiej niż wymaga miejsce.
    private static XElement Wrapped(MathNode node, Level needed)
    {
        // Znacznik i siła.
        Piece piece = Write(node);
        // Nawias, gdy trzeba.
        return piece.Level < needed ? Parenthesized(piece.Element) : piece.Element;
    }

    // Nawias: mrow z „(”, wnętrzem i „)”.
    private static XElement Parenthesized(XElement inner) => M("mrow", Mo("("), inner, Mo(")"));

    // Przeplata elementy separatorem (a = b = c).
    private static IEnumerable<XElement> Interleave(IEnumerable<XElement> items, Func<XElement> separator)
    {
        // Czy to pierwszy element.
        bool first = true;
        // Przechodzimy po elementach.
        foreach (XElement item in items)
        {
            // Przed każdym oprócz pierwszego…
            if (!first)
            {
                // …separator.
                yield return separator();
            }

            // Kolejne już nie są pierwsze.
            first = false;
            // Element.
            yield return item;
        }
    }

    // Znacznik operatora mo.
    private static XElement Mo(string text) => M("mo", text);

    // Znacznik MathML o podanej nazwie i zawartości.
    private static XElement M(string name, params object[] content) => new(Namespace + name, content);
}
