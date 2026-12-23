// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// LaTeX form of a <see cref="MathNode"/> (math mode, without <c>$</c>): <c>\frac{G_{1} G_{2}}{1 + G_{1} G_{2} H_{1}}</c>,
/// <c>s^{2} + 2 s + 4</c>, <c>\omega_{n}</c>. Factors are separated by a space; <c>\cdot</c> stands only before a factor
/// that starts with a digit (<c>2 \cdot 3</c>), where a space would merge two numbers. Parentheses only where precedence
/// needs them, as <c>\left( … \right)</c> around a fraction. Decimal numbers use the decimal comma (<c>0{,}5</c>).
/// </summary>
// Zamienia drzewo wzoru na kod LaTeX (do eksportu wzorów), np. \frac{G_{1}}{1 + G_{1} H_{1}}.
public static class LatexFormatter
{
    // Tablica: grecka litera → polecenie LaTeX (np. ω → \omega).
    private static readonly Dictionary<char, string> Greek = new()
    {
        ['α'] = @"\alpha",
        ['β'] = @"\beta",
        ['γ'] = @"\gamma",
        ['δ'] = @"\delta",
        ['ε'] = @"\varepsilon",
        ['ζ'] = @"\zeta",
        ['η'] = @"\eta",
        ['θ'] = @"\theta",
        ['ι'] = @"\iota",
        ['κ'] = @"\kappa",
        ['λ'] = @"\lambda",
        ['μ'] = @"\mu",
        ['ν'] = @"\nu",
        ['ξ'] = @"\xi",
        ['ο'] = "o",
        ['π'] = @"\pi",
        ['ρ'] = @"\rho",
        ['ς'] = @"\varsigma",
        ['σ'] = @"\sigma",
        ['τ'] = @"\tau",
        ['υ'] = @"\upsilon",
        ['φ'] = @"\varphi",
        ['χ'] = @"\chi",
        ['ψ'] = @"\psi",
        ['ω'] = @"\omega",

        // Capitals that look like Latin letters have no command of their own.
        ['Α'] = "A",
        ['Β'] = "B",
        ['Γ'] = @"\Gamma",
        ['Δ'] = @"\Delta",
        ['Ε'] = "E",
        ['Ζ'] = "Z",
        ['Η'] = "H",
        ['Θ'] = @"\Theta",
        ['Ι'] = "I",
        ['Κ'] = "K",
        ['Λ'] = @"\Lambda",
        ['Μ'] = "M",
        ['Ν'] = "N",
        ['Ξ'] = @"\Xi",
        ['Ο'] = "O",
        ['Π'] = @"\Pi",
        ['Ρ'] = "P",
        ['Σ'] = @"\Sigma",
        ['Τ'] = "T",
        ['Υ'] = @"\Upsilon",
        ['Φ'] = @"\Phi",
        ['Χ'] = "X",
        ['Ψ'] = @"\Psi",
        ['Ω'] = @"\Omega",
    };

    // Binding strength of a formatted piece, weakest first; a piece is wrapped in parentheses when its context needs more.
    // Siła wiązania kawałka kodu, od najsłabszej (słabszy w mocniejszym miejscu dostaje nawias).
    private enum Level
    {
        // Równanie, wiersz, tekst.
        Loose,          // equation, row, text
        // Suma.
        Sum,            // a + b
        // Negacja.
        Negation,       // -a
        // Iloczyn.
        Product,        // a b
        // Potęga.
        Power,          // a^{2}
        // Atom.
        Atom,           // 2, G_{1}, \frac{…}{…}, (…)
    }

    // A formatted piece; Tall marks a piece containing a fraction, which gets \left( \right) when wrapped.
    // Kawałek kodu; Tall oznacza, że zawiera ułamek (wtedy nawiasy \left( \right) rosną razem z nim).
    private readonly record struct Piece(string Text, Level Level, bool Tall = false);

    /// <summary>The LaTeX code of <paramref name="node"/>.</summary>
    // Kod LaTeX całego wzoru.
    public static string Format(MathNode node)
    {
        // Węzeł nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Piszemy węzeł i zwracamy kod.
        return Write(node).Text;
    }

    // Kod jednego węzła; switch po typie węzła.
    private static Piece Write(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number n => WriteNumber(n),
        // Symbol: litera (grecka jako polecenie) i indeks _{…}.
        MathNode.Symbol s => new(Letters(s.Letter) + (s.Subscript is { } sub ? $"_{{{Letters(sub)}}}" : ""), Level.Atom),
        // Suma.
        MathNode.Sum sum => WriteSum(sum),
        // Iloczyn.
        MathNode.Product p => WriteProduct(p),
        // Ułamek \frac{licznik}{mianownik} (podwójne klamry w napisie to jedna klamra).
        MathNode.Fraction f => new($@"\frac{{{Write(f.Numerator).Text}}}{{{Write(f.Denominator).Text}}}", Level.Atom, Tall: true),
        // Potęga.
        MathNode.Power p => WritePower(p),
        // Nawias.
        MathNode.Group g => Parenthesized(Write(g.Inner)),
        // Równanie: strony połączone „ = ”.
        MathNode.Equation e => Joined(e.Sides, " = "),
        // Tekst w \text{…} ze znakami specjalnymi zamienionymi.
        MathNode.Text t => new($@"\text{{{EscapeText(t.Value)}}}", Level.Loose),
        // Wiersz: elementy oddzielone spacją.
        MathNode.Row r => Joined(r.Items, " "),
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
        // Granica jednostronna jako wykładnik + albo −.
        MathNode.OneSided o => new($"{Wrapped(o.Value, Level.Atom).Text}^{{{(o.FromRight ? "+" : "-")}}}", Level.Power),
        // Skok jednostkowy 1(t).
        MathNode.Step s => new($@"1{Parenthesized(Write(s.Argument)).Text}", Level.Atom),
        // Delta Diraca \delta(t).
        MathNode.Delta d => new($@"\delta{Parenthesized(Write(d.Argument)).Text}", Level.Atom),
        // Wyróżnienie kolorem.
        MathNode.Highlight h => WriteHighlight(h),
        // Skreślenie \cancel.
        MathNode.Cancel c => WriteCancel(c),
        // Granica \lim.
        MathNode.Limit l => WriteLimit(l),
        // Ramka \boxed.
        MathNode.Boxed b => WriteBoxed(b),
        // Łańcuch równości w środowisku aligned.
        MathNode.AlignedChain a => WriteChain(a),
        // Nieznany węzeł to błąd programu.
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    // Liczba jako kod.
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

        // Dziesiętna (przecinek w klamrach {,}, żeby LaTeX nie dodał spacji) albo \frac.
        return number.Style == NumberStyle.Decimal
            ? new(NumberText.Decimal(value, number.Separator ?? ',').Replace(",", "{,}", StringComparison.Ordinal), Level.Atom)
            : new($@"\frac{{{NumberText.Integer(value.Numerator)}}}{{{NumberText.Integer(value.Denominator)}}}", Level.Atom, Tall: true);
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

        // Budowniczy kodu.
        var text = new StringBuilder();
        // Czy któryś składnik zawiera ułamek.
        bool tall = false;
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
                (0, true) => "-",
                // Kolejny dodatni: „ + ”.
                (_, false) => " + ",
                // Kolejny ujemny: „ - ”.
                (_, true) => " - ",
            });
            // Kod składnika (w nawiasie, gdy słabszy od iloczynu).
            Piece piece = Wrapped(term.Node, Level.Product);
            // Dopisujemy go.
            text.Append(piece.Text);
            // Zapamiętujemy, czy jest „wysoki”.
            tall |= piece.Tall;
        }

        // Kod i siła wiązania.
        return new(text.ToString(), sum.Terms.Count == 1 ? Level.Negation : Level.Sum, tall);
    }

    // Iloczyn: czynniki oddzielone spacją, \cdot przed cyfrą.
    private static Piece WriteProduct(MathNode.Product product)
    {
        // Budowniczy kodu.
        var text = new StringBuilder();
        // Czy zawiera ułamek.
        bool tall = false;
        // Przechodzimy po czynnikach.
        for (int i = 0; i < product.Factors.Count; i++)
        {
            // Kod czynnika (kolejne w nawiasie, gdy słabsze od potęgi).
            Piece piece = Wrapped(product.Factors[i], i == 0 ? Level.Product : Level.Power);
            // Przed każdym czynnikiem oprócz pierwszego…
            if (i > 0)
            {
                // …\cdot przed cyfrą (żeby dwie liczby się nie skleiły), inaczej spacja.
                text.Append(char.IsAsciiDigit(piece.Text[0]) ? @" \cdot " : " ");
            }

            // Dopisujemy czynnik.
            text.Append(piece.Text);
            // Zapamiętujemy „wysokość”.
            tall |= piece.Tall;
        }

        // Kod iloczynu.
        return new(text.ToString(), Level.Product, tall);
    }

    // Pierwiastek \sqrt[n]{x}.
    private static Piece WriteRoot(MathNode.Root root)
    {
        // Kod liczby pod pierwiastkiem.
        Piece radicand = Write(root.Radicand);
        // Stopień w nawiasie kwadratowym albo nic.
        string index = root.Index is null ? "" : $"[{Write(root.Index).Text}]";
        // Kod pierwiastka.
        return new($@"\sqrt{index}{{{radicand.Text}}}", Level.Atom, radicand.Tall);
    }

    // Nazwa funkcji w LaTeX.
    private static string FunctionName(string name) => name switch
    {
        // ℒ jako \mathcal{L}.
        FormulaWords.Laplace => @"\mathcal{L}",
        // ℒ⁻¹ jako \mathcal{L}^{-1}.
        FormulaWords.InverseLaplace => @"\mathcal{L}^{-1}",
        // Znane funkcje jako polecenia (\sin, \cos, …).
        "sin" or "cos" or "sinh" or "cosh" or "exp" => @"\" + name,
        // Inne nazwy jako \operatorname{…}.
        _ => $@"\operatorname{{{EscapeText(name)}}}",
    };

    // Funkcja z argumentem.
    private static Piece WriteFunction(MathNode.Function function)
    {
        // Nazwa funkcji.
        string name = FunctionName(function.Name);
        // Kod argumentu.
        Piece argument = Write(function.Argument);
        // Wybór nawiasów.
        return function.Brackets switch
        {
            // Okrągłe.
            FunctionBrackets.Round => new(name + Parenthesized(argument).Text, Level.Atom, argument.Tall),
            // Klamrowe (rosnące \left\{ \right\}, gdy argument zawiera ułamek).
            FunctionBrackets.Curly => new(argument.Tall ? $@"{name}\left\{{{argument.Text}\right\}}" : $@"{name}\{{{argument.Text}\}}", Level.Atom, argument.Tall),
            // Bez nawiasów.
            _ => new($"{name} {Wrapped(function.Argument, Level.Power).Text}", Level.Product, argument.Tall),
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
            // …apostrofy do rzędu 3, wyżej ^{(n)}.
            string marks = derivative.Order <= 3 ? new string('\'', derivative.Order) : $"^{{({derivative.Order})}}";
            // Kod pochodnej.
            return new(subject.Text + marks, Level.Atom, subject.Tall);
        }

        // Rząd w wykładniku (dla 1 pomijany).
        string order = derivative.Order == 1 ? "" : $"^{{{derivative.Order}}}";
        // Zapis Leibniza \frac{d^n x}{dt^n}.
        return new($@"\frac{{\mathrm{{d}}{order}{subject.Text}}}{{\mathrm{{d}}{derivative.Variable}{order}}}", Level.Atom, Tall: true);
    }

    // Wartość w punkcie.
    private static Piece WriteEvaluated(MathNode.Evaluated evaluated)
    {
        // Kod wyrażenia.
        Piece expression = evaluated.Expression is MathNode.Row ? Write(evaluated.Expression) : Wrapped(evaluated.Expression, Level.Atom);
        // Kod punktu.
        Piece point = Write(evaluated.Point);
        // Bez zmiennej…
        if (evaluated.Variable is null)
        {
            // …punkt w nawiasie po wyrażeniu.
            return new(expression.Text + Parenthesized(point).Text, Level.Atom, expression.Tall || point.Tall);
        }

        // Ze zmienną: kreska pionowa z podpisem „zmienna=punkt”.
        return new($@"\left. {expression.Text} \right|_{{{Write(evaluated.Variable).Text}={point.Text}}}", Level.Atom, expression.Tall);
    }

    // Wyróżnienie kolorem.
    private static Piece WriteHighlight(MathNode.Highlight highlight)
    {
        // Kod wnętrza.
        Piece inner = Write(highlight.Inner);
        // Kolor zależny od rodzaju wyróżnienia.
        string color = highlight.Kind switch
        {
            // Nowe: zielony.
            HighlightKind.New => "#2e7d32",
            // Zastąpione: czerwony.
            HighlightKind.Replaced => "#c62828",
            // Uwaga: pomarańczowy.
            _ => "#ef6c00",
        };
        // Kod w \textcolor.
        return inner with { Text = $@"\textcolor{{{color}}}{{{inner.Text}}}" };
    }

    // Skreślenie.
    private static Piece WriteCancel(MathNode.Cancel cancel)
    {
        // Kod wnętrza.
        Piece inner = Write(cancel.Inner);
        // Kod w \cancel.
        return inner with { Text = $@"\cancel{{{inner.Text}}}" };
    }

    // Granica.
    private static Piece WriteLimit(MathNode.Limit limit)
    {
        // Kod wyrażenia pod granicą.
        Piece expression = limit.Expression is MathNode.Row ? Write(limit.Expression) : Wrapped(limit.Expression, Level.Product);
        // \lim_{x \to a} wyrażenie.
        return new($@"\lim_{{{Write(limit.Variable).Text} \to {Write(limit.Target).Text}}} {expression.Text}", Level.Product, expression.Tall);
    }

    // Ramka.
    private static Piece WriteBoxed(MathNode.Boxed boxed)
    {
        // Kod wnętrza.
        Piece inner = Write(boxed.Inner);
        // Kod w \boxed.
        return new($@"\boxed{{{inner.Text}}}", Level.Atom, inner.Tall);
    }

    // \begin{aligned} y &= a \\ &= b \end{aligned}
    // Łańcuch równości w środowisku aligned (znak & wyrównuje znaki =).
    private static Piece WriteChain(MathNode.AlignedChain chain)
    {
        // Lista wierszy.
        List<string> rows = [];
        // Czy zawiera ułamek.
        bool tall = false;
        // Przechodzimy po wierszach.
        foreach (MathNode.AlignedRow row in chain.Rows)
        {
            // Prawa strona.
            Piece right = Write(row.Right);
            // Lewa strona albo nic.
            string left = row.Left is null ? "" : Write(row.Left).Text;
            // Wiersz „lewa &= prawa”.
            rows.Add($"{left} &= {right.Text}");
            // Zapamiętujemy „wysokość”.
            tall |= right.Tall;
        }

        // Wiersze oddzielone \\.
        return new(@"\begin{aligned}" + string.Join(@" \\ ", rows) + @"\end{aligned}", Level.Atom, Tall: true);
    }

    // Macierz w środowisku pmatrix.
    private static Piece WriteMatrix(MathNode.Matrix matrix)
    {
        // Każdy wiersz: komórki oddzielone &.
        string[] rows = matrix.Rows.Select(row => string.Join(" & ", row.Select(cell => Write(cell).Text))).ToArray();
        // Separator wierszy.
        string separator = @" \\ ";
        // Kod macierzy.
        return new("\\begin{pmatrix}" + string.Join(separator, rows) + "\\end{pmatrix}", Level.Atom);
    }

    // A fraction as the base needs parentheses too: \left(\frac{1}{2}\right)^{2}.
    // Potęga; ułamek albo złożona podstawa w nawiasie.
    private static Piece WritePower(MathNode.Power power)
    {
        // Kod podstawy.
        Piece basePiece = Write(power.Base);
        // Podstawa słabsza od atomu albo z ułamkiem (i nie jest już nawiasem)…
        if (power.Base is not MathNode.Group && (basePiece.Level < Level.Atom || basePiece.Tall))
        {
            // …dostaje nawias.
            basePiece = Parenthesized(basePiece);
        }

        // podstawa^{wykładnik}.
        return new($"{basePiece.Text}^{{{Write(power.Exponent).Text}}}", Level.Power, basePiece.Tall);
    }

    // Łączy kody węzłów separatorem.
    private static Piece Joined(IEnumerable<MathNode> nodes, string separator)
    {
        // Kody wszystkich węzłów.
        List<Piece> pieces = [.. nodes.Select(Write)];
        // Połączone; „wysoki”, gdy któryś jest wysoki.
        return new(string.Join(separator, pieces.Select(p => p.Text)), Level.Loose, pieces.Any(p => p.Tall));
    }

    // Kod węzła, w nawiasie, gdy wiąże słabiej niż wymaga miejsce.
    private static Piece Wrapped(MathNode node, Level needed)
    {
        // Kod i siła.
        Piece piece = Write(node);
        // Nawias, gdy trzeba.
        return piece.Level < needed ? Parenthesized(piece) : piece;
    }

    // Nawias: rosnący \left( \right) przy ułamku, inaczej zwykły.
    private static Piece Parenthesized(Piece inner) =>
        inner.Tall ? new($@"\left({inner.Text}\right)", Level.Atom, Tall: true) : new($"({inner.Text})", Level.Atom);

    // Greek letters as commands; a space after a command that a letter follows (\zeta n, not \zetan).
    // Litery greckie jako polecenia; po poleceniu przed literą spacja (\zeta n, nie \zetan).
    private static string Letters(string text)
    {
        // Budowniczy.
        var result = new StringBuilder();
        // Przechodzimy po znakach.
        foreach (char c in text)
        {
            // Litera łacińska po poleceniu…
            if (result.Length > 0 && result[^1] != '}' && char.IsAsciiLetter(c) && EndsWithCommand(result))
            {
                // …wymaga spacji.
                result.Append(' ');
            }

            // Polecenie z tablicy albo sam znak.
            result.Append(Greek.TryGetValue(c, out string? command) ? command : c.ToString());
        }

        // Gotowy tekst.
        return result.ToString();
    }

    // Czy tekst kończy się poleceniem LaTeX (ukośnik i litery).
    private static bool EndsWithCommand(StringBuilder text)
    {
        // Ostatni znak.
        int i = text.Length - 1;
        // Cofamy się po literach.
        while (i >= 0 && char.IsAsciiLetter(text[i]))
        {
            // Poprzedni znak.
            i--;
        }

        // Przed literami stoi ukośnik: to polecenie.
        return i >= 0 && i < text.Length - 1 && text[i] == '\\';
    }

    // Zamienia znaki specjalne LaTeX w zwykłym tekście.
    private static string EscapeText(string text)
    {
        // Budowniczy.
        var result = new StringBuilder();
        // Przechodzimy po znakach.
        foreach (char c in text)
        {
            // Znak po zamianie.
            result.Append(c switch
            {
                // Ukośnik odwrotny.
                '\\' => @"\textbackslash{}",
                // Znaki specjalne poprzedzamy ukośnikiem.
                '{' or '}' or '$' or '&' or '#' or '_' or '%' => "\\" + c,
                // Daszek.
                '^' => @"\textasciicircum{}",
                // Tylda.
                '~' => @"\textasciitilde{}",
                // Inne bez zmian.
                _ => c.ToString(),
            });
        }

        // Gotowy tekst.
        return result.ToString();
    }
}
