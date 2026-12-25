// Biblioteki: ułamki i wzory.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// Lays out a formula (<see cref="MathNode"/>) as vector drawing for a PDF: fractions with a bar, raised powers, lowered indices, matrices with
/// brackets, parentheses where needed. Text is measured with the font of the document, so the layout is exact and the text stays selectable.
/// </summary>
// Składa wzory do PDF: każdy węzeł wzoru staje się prostokątem z wymiarami.
public sealed class MathPdfLayout(PdfFont font)
{
    // Zmniejszenie indeksów i wykładników.
    private const double ScriptScale = 0.7;
    // Kolor wyróżnienia.
    private static readonly PdfColor EmphasisColor = new(0, 90, 170);

    /// <summary>The formula at a font size in points.</summary>
    // Składa wzór w danym rozmiarze czcionki.
    public MathBox Layout(MathNode node, double size)
    {
        // Wzór musi być podany.
        ArgumentNullException.ThrowIfNull(node);
        // Składanie rekurencyjne.
        return Build(node, size);
    }

    // Wybór sposobu składania według rodzaju węzła (polimorfizm przez dopasowanie wzorca).
    private MathBox Build(MathNode node, double size) => node switch
    {
        // Liczba.
        MathNode.Number number => BuildNumber(number, size),
        // Symbol.
        MathNode.Symbol symbol => BuildSymbol(symbol, size),
        // Suma.
        MathNode.Sum sum => BuildSum(sum, size),
        // Iloczyn.
        MathNode.Product product => BuildProduct(product, size),
        // Ułamek: licznik nad mianownikiem.
        MathNode.Fraction fraction => Stack(Build(fraction.Numerator, size), Build(fraction.Denominator, size), size),
        // Potęga.
        MathNode.Power power => BuildPower(power, size),
        // Nawias.
        MathNode.Group group => Parenthesised(Build(group.Inner, size), size),
        // Równanie: strony połączone znakiem =.
        MathNode.Equation equation => Join(equation.Sides.Select(side => Build(side, size)), () => Text(" = ", size), size),
        // Tekst.
        MathNode.Text text => Text(text.Value, size),
        // Wiersz elementów.
        MathNode.Row row => Join(row.Items.Select(item => Build(item, size)), () => Space(size * 0.3), size),
        // Macierz.
        MathNode.Matrix matrix => BuildMatrix(matrix, size),
        // Pierwiastek.
        MathNode.Root root => BuildRoot(root, size),
        // Funkcja.
        MathNode.Function function => BuildFunction(function, size),
        // Pochodna.
        MathNode.Derivative derivative => BuildDerivative(derivative, size),
        // Wartość w punkcie.
        MathNode.Evaluated evaluated => BuildEvaluated(evaluated, size),
        // Granica jednostronna jako indeks górny.
        MathNode.OneSided oneSided => Build(new MathNode.Power(oneSided.Value, new MathNode.Text(oneSided.FromRight ? "+" : "−")), size),
        // Skok jednostkowy 1(t).
        MathNode.Step step => Row([Text("1", size), Parenthesised(Build(step.Argument, size), size)]),
        // Impuls δ(t).
        MathNode.Delta delta => Row([Text("δ", size), Parenthesised(Build(delta.Argument, size), size)]),
        // Wyróżnienie.
        MathNode.Highlight highlight => BuildHighlight(highlight, size),
        // Przekreślenie.
        MathNode.Cancel cancel => BuildCancel(cancel, size),
        // Granica.
        MathNode.Limit limit => BuildLimit(limit, size),
        // Ramka.
        MathNode.Boxed boxed => BuildBoxed(boxed, size),
        // Łańcuch równości.
        MathNode.AlignedChain chain => BuildChain(chain, size),
        // Nieznany węzeł to błąd programu.
        _ => throw new InvalidOperationException($"Nieznany element wzoru {node.GetType().Name}."),
    };

    // Unicode subscripts and superscripts that most fonts (Arial too) lack: they are drawn as small ordinary letters, lowered or raised.
    private const string SubscriptLetters = "₀₁₂₃₄₅₆₇₈₉ₐₑₕᵢⱼₖₗₘₙₒₚᵣₛₜᵤᵥₓᵦᵧᵨᵩᵪ";
    private const string SubscriptBase = "0123456789aehijklmnoprstuvxβγρφχ";
    private const string SuperscriptLetters = "⁰⁴⁵⁶⁷⁸⁹⁻ⁿⁱ";
    private const string SuperscriptBase = "0456789−ni";

    // Tekst z podmianą znaków, których czcionka nie ma.
    private MathBox Text(string text, double size, PdfColor? color = null)
    {
        // The script L of the Laplace transform is missing from many fonts; a plain L stands in for it.
        if (font.Font.GlyphIndex(0x2112) == 0)
        {
            // ℒ zastępujemy literą L.
            text = text.Replace('ℒ', 'L');
        }

        // Pieces of the text: ordinary stretches and single script characters the font cannot show.
        List<(string Text, double Shift, double Scale)> pieces = [];
        // Bieżący kawałek zwykłego tekstu.
        var plain = new System.Text.StringBuilder();
        // Dla każdego znaku.
        foreach (System.Text.Rune rune in text.EnumerateRunes())
        {
            // Znak jako tekst.
            string letter = rune.ToString();
            // Indeks dolny, którego czcionka nie ma.
            int sub = font.Font.GlyphIndex(rune.Value) == 0 && letter.Length == 1 ? SubscriptLetters.IndexOf(letter[0]) : -1;
            // Indeks górny, którego czcionka nie ma.
            int sup = sub < 0 && font.Font.GlyphIndex(rune.Value) == 0 && letter.Length == 1 ? SuperscriptLetters.IndexOf(letter[0]) : -1;
            // Zwykły znak.
            if (sub < 0 && sup < 0)
            {
                // Dopisujemy do kawałka.
                plain.Append(letter);
                // Dalej.
                continue;
            }

            // Kończymy zwykły kawałek.
            if (plain.Length > 0)
            {
                // Dodajemy go.
                pieces.Add((plain.ToString(), 0, 1));
                // Czyścimy bufor.
                plain.Clear();
            }

            // Znak indeksu jako mała przesunięta litera.
            pieces.Add(sub >= 0 ? (SubscriptBase[sub].ToString(), size * 0.22, ScriptScale) : (SuperscriptBase[sup].ToString(), -size * 0.38, ScriptScale));
        }

        // Reszta zwykłego tekstu.
        if (plain.Length > 0)
        {
            // Dodajemy ją.
            pieces.Add((plain.ToString(), 0, 1));
        }

        // Szerokość wszystkich kawałków.
        double width = pieces.Sum(piece => font.Measure(piece.Text, size * piece.Scale));
        // Głębokość pod linią bazową.
        double descent = Math.Max(size * 0.22, pieces.Max(piece => piece.Shift + (size * piece.Scale * 0.22)));
        // Wysokość nad linią bazową.
        double ascent = Math.Max(size * 0.75, pieces.Max(piece => (size * piece.Scale * 0.75) - piece.Shift));
        // Prostokąt z funkcją rysującą kawałki po kolei.
        return new(width, ascent, descent, (page, x, y) =>
        {
            if (color is { } own)
            {
                page.FillColor(own);
            }

            double at = x;
            foreach ((string piece, double shift, double scale) in pieces)
            {
                page.Text(font, size * scale, at, y + shift, piece);
                at += font.Measure(piece, size * scale);
            }
        });
    }

    // Pusty odstęp danej szerokości.
    private static MathBox Space(double width) => new(width, 0, 0, (_, _, _) => { });

    // Liczba: całkowita, dziesiętna albo ułamek.
    private MathBox BuildNumber(MathNode.Number number, double size)
    {
        // Wartość.
        BigRational value = number.Value;
        // Całkowita.
        if (value.IsInteger)
        {
            // Cyfry.
            return Text(value.Numerator.ToString(System.Globalization.CultureInfo.InvariantCulture), size);
        }

        // Dziesiętna jako tekst, inaczej ułamek piętrowy.
        return number.Style == NumberStyle.Decimal
            ? Text(UnicodeFormatter.Format(number), size)
            : Stack(Text(value.Numerator.ToString(System.Globalization.CultureInfo.InvariantCulture), size), Text(value.Denominator.ToString(System.Globalization.CultureInfo.InvariantCulture), size), size);
    }

    // Symbol z indeksem dolnym.
    private MathBox BuildSymbol(MathNode.Symbol symbol, double size)
    {
        // Litera.
        MathBox letter = Text(symbol.Letter, size);
        // Bez indeksu.
        if (symbol.Subscript is not { } subscript)
        {
            // Sama litera.
            return letter;
        }

        // Indeks mniejszą czcionką.
        MathBox index = Text(subscript, size * ScriptScale);
        // Obniżenie indeksu.
        double drop = size * 0.22;
        // Litera i indeks obok siebie.
        return new(letter.Width + index.Width, letter.Ascent, Math.Max(letter.Descent, drop + index.Descent), (page, x, y) =>
        {
            letter.Draw(page, x, y, null);
            index.Draw(page, x + letter.Width, y + drop, null);
        });
    }

    // Suma: składniki ze znakami.
    private MathBox BuildSum(MathNode.Sum sum, double size)
    {
        // Części wiersza.
        List<MathBox> parts = [];
        // Dla każdego składnika.
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            // Składnik.
            MathNode.SumTerm term = sum.Terms[i];
            // Treść składnika (w nawiasie, gdy trzeba).
            MathBox body = NeedsParentheses(term.Node, inProduct: false) ? Parenthesised(Build(term.Node, size), size) : Build(term.Node, size);
            // Znak zależny od miejsca i znaku składnika.
            string sign = (i, term.Negative) switch
            {
                // Pierwszy dodatni: bez znaku.
                (0, false) => string.Empty,
                // Pierwszy ujemny: minus.
                (0, true) => "−",
                // Dalszy dodatni: plus.
                (_, false) => " + ",
                // Dalszy ujemny: minus.
                (_, true) => " − ",
            };
            // Znak, gdy jest.
            if (sign.Length > 0)
            {
                // Dodajemy znak.
                parts.Add(Text(sign, size));
            }

            // Dodajemy treść.
            parts.Add(body);
        }

        // Wiersz.
        return Row(parts);
    }

    // Iloczyn: czynniki obok siebie, kropka przed liczbą.
    private MathBox BuildProduct(MathNode.Product product, double size)
    {
        // Części wiersza.
        List<MathBox> parts = [];
        // Dla każdego czynnika.
        for (int i = 0; i < product.Factors.Count; i++)
        {
            // Czynnik.
            MathNode factor = product.Factors[i];
            // Przed cyfrą stawiamy kropkę mnożenia.
            if (i > 0 && StartsWithDigit(factor))
            {
                // Kropka.
                parts.Add(Text("·", size));
            }

            // Czynnik złożony.
            MathBox box = Build(factor, size);
            // W nawiasie, gdy trzeba.
            parts.Add(NeedsParentheses(factor, inProduct: true) ? Parenthesised(box, size) : box);
        }

        // Wiersz.
        return Row(parts);
    }

    // Potęga: podstawa i podniesiony wykładnik.
    private MathBox BuildPower(MathNode.Power power, double size)
    {
        // Podstawa.
        MathBox baseBox = Build(power.Base, size);
        // Podstawa złożona w nawiasie.
        if (NeedsParenthesesAsBase(power.Base))
        {
            // Nawias.
            baseBox = Parenthesised(baseBox, size);
        }

        // Wykładnik mniejszą czcionką.
        MathBox exponent = Build(power.Exponent, size * ScriptScale);
        // Podniesienie wykładnika.
        double rise = Math.Max(baseBox.Ascent * 0.55, size * 0.38);
        // Podstawa i wykładnik obok siebie.
        return new(baseBox.Width + exponent.Width + (size * 0.04), Math.Max(baseBox.Ascent, rise + exponent.Ascent), baseBox.Descent, (page, x, y) =>
        {
            baseBox.Draw(page, x, y, null);
            exponent.Draw(page, x + baseBox.Width + (size * 0.04), y - rise, null);
        });
    }

    // Numerator over denominator with a bar between them.
    private static MathBox Stack(MathBox top, MathBox bottom, double size)
    {
        // Odstęp z boków kreski.
        double pad = size * 0.2;
        // Szerokość ułamka.
        double width = Math.Max(top.Width, bottom.Width) + (2 * pad);
        // Wysokość kreski nad linią bazową.
        double axis = size * 0.3;
        // Odstęp od kreski.
        double gap = size * 0.18;
        // Grubość kreski.
        double thickness = Math.Max(0.5, size * 0.06);
        // Linia bazowa licznika.
        double topBase = -(axis + gap + top.Descent);
        // Linia bazowa mianownika.
        double bottomBase = -axis + gap + bottom.Ascent;
        // Licznik, mianownik i kreska.
        return new(width, axis + gap + top.Height, bottom.Height + gap - axis, (page, x, y) =>
        {
            top.Draw(page, x + ((width - top.Width) / 2), y + topBase, null);
            bottom.Draw(page, x + ((width - bottom.Width) / 2), y + bottomBase, null);
            page.Save().LineWidth(thickness).Line(x + (pad / 2), y - axis, x + width - (pad / 2), y - axis).Restore();
        });
    }

    // Nawias okrągły dopasowany do wysokości treści.
    private MathBox Parenthesised(MathBox inner, double size)
    {
        // Wysokość nawiasu nad linią bazową.
        double reach = Math.Max(inner.Ascent, size * 0.75);
        // Głębokość nawiasu.
        double deep = Math.Max(inner.Descent, size * 0.22);
        // Szerokość nawiasu.
        double width = size * 0.28;
        // Grubość linii nawiasu.
        double thickness = Math.Max(0.5, size * 0.06);
        // Dwa łuki i treść między nimi.
        return new(inner.Width + (2 * width), reach, deep, (page, x, y) =>
        {
            double top = y - reach;
            double bottom = y + deep;
            double middle = (top + bottom) / 2;
            page.Save().LineWidth(thickness);
            page.MoveTo(x + width - 1, top).CurveTo(x + 1, top + ((middle - top) * 0.5), x + 1, bottom - ((bottom - middle) * 0.5), x + width - 1, bottom).Stroke();
            double right = x + width + inner.Width;
            page.MoveTo(right + 1, top).CurveTo(right + width - 1, top + ((middle - top) * 0.5), right + width - 1, bottom - ((bottom - middle) * 0.5), right + 1, bottom).Stroke();
            page.Restore();
            inner.Draw(page, x + width, y, null);
        });
    }

    // √ with a bar over the whole radicand; the optional index sits in the crook of the sign.
    private MathBox BuildRoot(MathNode.Root root, double size)
    {
        // Wyrażenie pod pierwiastkiem.
        MathBox inner = Build(root.Radicand, size);
        // Stopień pierwiastka (gdy jest).
        MathBox? index = root.Index is null ? null : Build(root.Index, size * ScriptScale);
        // Szerokość znaku √.
        double sign = size * 0.55;
        // Grubość kreski.
        double rule = Math.Max(0.5, size * 0.06);
        // Odstęp z prawej.
        double pad = size * 0.1;
        // Miejsce na stopień.
        double lead = index is null ? 0 : Math.Max(0, index.Width - (sign * 0.35));
        // Wysokość z kreską.
        double ascent = inner.Ascent + (size * 0.12) + rule;
        // Głębokość.
        double descent = inner.Descent;
        // Znak, kreska nad wyrażeniem i stopień.
        return new(lead + sign + inner.Width + pad, ascent, descent, (page, x, y) =>
        {
            double left = x + lead;
            double top = y - ascent + (rule / 2);
            double bottom = y + descent;
            double h = bottom - top;
            page.Save().LineWidth(rule);
            page.MoveTo(left, top + (0.58 * h)).LineTo(left + (0.2 * sign), top + (0.52 * h)).LineTo(left + (0.5 * sign), bottom).LineTo(left + sign, top).LineTo(left + sign + inner.Width + pad, top).Stroke();
            page.Restore();
            inner.Draw(page, left + sign, y, null);
            index?.Draw(page, x, top + (0.5 * h), null);
        });
    }

    // sin(3t), ℒ{f(t)}, ℒ⁻¹{F(s)}: the name upright, then the argument in round or curly brackets or after a thin space.
    private MathBox BuildFunction(MathNode.Function function, double size)
    {
        // Nazwa: ℒ⁻¹ jako potęga, inne jako tekst.
        MathBox name = function.Name == "ℒ⁻¹"
            ? Build(new MathNode.Power(new MathNode.Symbol("ℒ"), MathNode.Negate(new MathNode.Number(BigRational.One))), size)
            : Text(function.Name, size);
        // Argument.
        MathBox argument = Build(function.Argument, size);
        // Nawias zależny od rodzaju funkcji.
        MathBox bracketed = function.Brackets switch
        {
            // Okrągły.
            FunctionBrackets.Round => Parenthesised(argument, size),
            // Klamrowy.
            FunctionBrackets.Curly => Row([Text("{", size), argument, Text("}", size)]),
            // Bez nawiasu, chyba że argument jest złożony.
            _ => NeedsParentheses(function.Argument, inProduct: true) ? Parenthesised(argument, size) : argument,
        };
        // Nazwa, odstęp i argument.
        return Row([name, Space(size * 0.1), bracketed]);
    }

    // Pochodna: primy albo d/dt.
    private MathBox BuildDerivative(MathNode.Derivative derivative, double size)
    {
        // Funkcja różniczkowana.
        MathBox subject = Build(derivative.Subject, size);
        // Złożona w nawiasie.
        if (NeedsParenthesesAsBase(derivative.Subject))
        {
            // Nawias.
            subject = Parenthesised(subject, size);
        }

        // Zapis z primami.
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            // Do trzech primów, wyżej (n) w wykładniku.
            return derivative.Order <= 3
                ? Row([subject, Primes(derivative.Order, size)])
                : Build(new MathNode.Power(derivative.Subject, new MathNode.Text($"({derivative.Order})")), size);
        }

        // Rząd jako liczba.
        MathNode order = new MathNode.Number(new BigRational(derivative.Order));
        // d albo dⁿ.
        MathBox d = derivative.Order == 1 ? Text("d", size) : Build(new MathNode.Power(new MathNode.Symbol("d"), order), size);
        // Zmienna albo zmiennaⁿ.
        MathBox variable = derivative.Order == 1 ? Text(derivative.Variable, size) : Build(new MathNode.Power(new MathNode.Symbol(derivative.Variable), order), size);
        // Ułamek dⁿx/dtⁿ.
        return Stack(Row([d, subject]), Row([Text("d", size), variable]), size);
    }

    // Short slanted strokes; the fonts often lack the prime characters.
    private static MathBox Primes(int count, double size)
    {
        // Odstęp między primami.
        double step = size * 0.2;
        // Grubość kreski.
        double rule = Math.Max(0.5, size * 0.07);
        // Prostokąt z kreskami.
        return new(step * count, size * 0.75, 0, (page, x, y) =>
        {
            page.Save().LineWidth(rule);
            for (int i = 0; i < count; i++)
            {
                double at = x + (step * i) + (size * 0.04);
                page.Line(at, y - (size * 0.45), at + (size * 0.08), y - (size * 0.72));
            }

            page.Restore();
        });
    }

    // x(0⁺) with the point in parentheses, or F(s)|ₛ₌₋₂ with a bar and the variable and the point lowered.
    private MathBox BuildEvaluated(MathNode.Evaluated evaluated, double size)
    {
        // Wyrażenie.
        MathBox expression = Build(evaluated.Expression, size);
        // Złożone w nawiasie.
        if (NeedsParenthesesAsBase(evaluated.Expression) && evaluated.Expression is not MathNode.Row)
        {
            // Nawias.
            expression = Parenthesised(expression, size);
        }

        // Bez zmiennej: x(punkt).
        if (evaluated.Variable is null)
        {
            // Wyrażenie i punkt w nawiasie.
            return Row([expression, Parenthesised(Build(evaluated.Point, size), size)]);
        }

        // Podpis s = punkt.
        MathBox below = Build(new MathNode.Equation(new ValueList<MathNode>([evaluated.Variable, evaluated.Point])), size * ScriptScale);
        // Szerokość kreski pionowej.
        double barWidth = size * 0.14;
        // Obniżenie podpisu.
        double drop = size * 0.4;
        // Głębokość.
        double descent = Math.Max(expression.Descent, drop + below.Descent);
        // Grubość kreski.
        double rule = Math.Max(0.5, size * 0.06);
        // Wyrażenie, kreska i podpis.
        return new(expression.Width + barWidth + below.Width, expression.Ascent, descent, (page, x, y) =>
        {
            expression.Draw(page, x, y, null);
            page.Save().LineWidth(rule).Line(x + expression.Width + (barWidth / 2), y - expression.Ascent, x + expression.Width + (barWidth / 2), y + expression.Descent + (size * 0.1)).Restore();
            below.Draw(page, x + expression.Width + barWidth, y + drop, null);
        });
    }

    // Wyróżnienie tłem w kolorze.
    private MathBox BuildHighlight(MathNode.Highlight highlight, double size)
    {
        // Wyróżniony wzór.
        MathBox inner = Build(highlight.Inner, size);
        // Kolor tła zależny od rodzaju.
        PdfColor tint = highlight.Kind switch
        {
            // Nowe: zielony.
            HighlightKind.New => new PdfColor(200, 230, 201),
            // Zamienione: czerwony.
            HighlightKind.Replaced => new PdfColor(255, 205, 210),
            // Inne: pomarańczowy.
            _ => new PdfColor(255, 224, 178),
        };
        // Margines tła.
        double pad = size * 0.06;
        // Tło pod wzorem i wzór.
        return new(inner.Width + (2 * pad), inner.Ascent + pad, inner.Descent + pad, (page, x, y) =>
        {
            page.Save().FillColor(tint).Rectangle(x, y - inner.Ascent - pad, inner.Width + (2 * pad), inner.Height + (2 * pad)).Fill().Restore();
            inner.Draw(page, x + pad, y, null);
        });
    }

    // A crossed-out factor: a diagonal stroke from the lower left to the upper right corner.
    private MathBox BuildCancel(MathNode.Cancel cancel, double size)
    {
        // Przekreślany wzór.
        MathBox inner = Build(cancel.Inner, size);
        // Grubość kreski.
        double rule = Math.Max(0.5, size * 0.06);
        // Wzór i ukośna kreska.
        return new(inner.Width, inner.Ascent, inner.Descent, (page, x, y) =>
        {
            inner.Draw(page, x, y, null);
            page.Save().LineWidth(rule).Line(x, y + inner.Descent, x + inner.Width, y - inner.Ascent).Restore();
        });
    }

    // lim with the variable and its target below, then the expression.
    private MathBox BuildLimit(MathNode.Limit limit, double size)
    {
        // Słowo lim.
        MathBox word = Text("lim", size);
        // Podpis zmienna → cel.
        MathBox below = Build(MathNode.RowOf(limit.Variable, new MathNode.Text("→"), limit.Target), size * ScriptScale);
        // Szerokość szerszego z nich.
        double width = Math.Max(word.Width, below.Width);
        // Odstęp.
        double gap = size * 0.05;
        // lim z podpisem pod spodem.
        MathBox stack = new(width, word.Ascent, word.Descent + gap + below.Height, (page, x, y) =>
        {
            word.Draw(page, x + ((width - word.Width) / 2), y, null);
            below.Draw(page, x + ((width - below.Width) / 2), y + word.Descent + gap + below.Ascent, null);
        });
        // Wyrażenie pod granicą.
        MathBox expression = Build(limit.Expression, size);
        // Złożone w nawiasie.
        if (NeedsParentheses(limit.Expression, inProduct: true))
        {
            // Nawias.
            expression = Parenthesised(expression, size);
        }

        // lim, odstęp i wyrażenie.
        return Row([stack, Space(size * 0.2), expression]);
    }

    // Wzór w ramce (wynik).
    private MathBox BuildBoxed(MathNode.Boxed boxed, double size)
    {
        // Wzór w środku.
        MathBox inner = Build(boxed.Inner, size);
        // Margines.
        double pad = size * 0.25;
        // Grubość ramki.
        double rule = Math.Max(0.6, size * 0.07);
        // Ramka i wzór.
        return new(inner.Width + (2 * pad), inner.Ascent + pad, inner.Descent + pad, (page, x, y) =>
        {
            page.Save().LineWidth(rule).Rectangle(x + (rule / 2), y - inner.Ascent - pad + (rule / 2), inner.Width + (2 * pad) - rule, inner.Height + (2 * pad) - rule).Stroke().Restore();
            inner.Draw(page, x + pad, y, null);
        });
    }

    // Rows under each other: the left sides right-aligned in one column, then "= right side", so the equals signs line up.
    private MathBox BuildChain(MathNode.AlignedChain chain, double size)
    {
        // Lewe strony.
        MathBox[] lefts = [.. chain.Rows.Select(row => row.Left is null ? Space(0) : Build(row.Left, size))];
        // Prawe strony z „=”.
        MathBox[] rights = [.. chain.Rows.Select(row => Row([Text("=", size), Space(size * 0.3), Build(row.Right, size)]))];
        // Szerokość kolumny lewych stron.
        double leftWidth = lefts.Max(box => box.Width) + (size * 0.3);
        // Linie bazowe wierszy.
        double[] baselines = new double[lefts.Length];
        // Odstęp wierszy.
        double rowGap = size * 0.35;
        // Każdy następny wiersz.
        for (int i = 1; i < baselines.Length; i++)
        {
            // Głębokość poprzedniego wiersza.
            double above = Math.Max(lefts[i - 1].Descent, rights[i - 1].Descent);
            // Wysokość tego wiersza.
            double here = Math.Max(lefts[i].Ascent, rights[i].Ascent);
            // Linia bazowa tego wiersza.
            baselines[i] = baselines[i - 1] + above + rowGap + here;
        }

        // Szerokość całości.
        double width = leftWidth + rights.Max(box => box.Width);
        // Wysokość pierwszego wiersza.
        double ascent = Math.Max(lefts[0].Ascent, rights[0].Ascent);
        // Głębokość do dołu ostatniego wiersza.
        double descent = baselines[^1] + Math.Max(lefts[^1].Descent, rights[^1].Descent);
        // Wiersze: lewa do prawej, potem prawa.
        return new(width, ascent, descent, (page, x, y) =>
        {
            for (int i = 0; i < lefts.Length; i++)
            {
                lefts[i].Draw(page, x + leftWidth - (size * 0.3) - lefts[i].Width, y + baselines[i], null);
                rights[i].Draw(page, x + leftWidth, y + baselines[i], null);
            }
        });
    }

    // Macierz w nawiasach kwadratowych, z wyróżnioną kolumną albo wierszami.
    private MathBox BuildMatrix(MathNode.Matrix matrix, double size)
    {
        // Liczba wierszy.
        int rows = matrix.Rows.Count;
        // Liczba kolumn.
        int columns = matrix.ColumnCount;
        // Złożone komórki.
        MathBox[][] cells = [.. matrix.Rows.Select(row => row.Select(cell => Build(cell, size)).ToArray())];
        // Szerokości kolumn.
        double[] widths = [.. Enumerable.Range(0, columns).Select(column => cells.Max(row => row[column].Width))];
        // Wysokości wierszy.
        double[] ascents = [.. cells.Select(row => Math.Max(size * 0.75, row.Max(cell => cell.Ascent)))];
        // Głębokości wierszy.
        double[] descents = [.. cells.Select(row => Math.Max(size * 0.22, row.Max(cell => cell.Descent)))];
        // Odstęp kolumn.
        double columnGap = size * 1.0;
        // Odstęp wierszy.
        double rowGap = size * 0.35;
        // Szerokość wnętrza.
        double inside = widths.Sum() + (columnGap * (columns - 1));
        // Szerokość nawiasu.
        double bracket = size * 0.35;
        // Wysokość wnętrza.
        double height = Enumerable.Range(0, rows).Sum(r => ascents[r] + descents[r]) + (rowGap * (rows - 1));
        // Oś wzoru nad linią bazową.
        double axis = size * 0.3;
        double top = (height / 2) + axis;      // above the baseline of the whole matrix
        // Grubość nawiasu.
        double thickness = Math.Max(0.5, size * 0.06);
        // Nawiasy i komórki wyrównane do prawej.
        return new(inside + (2 * bracket) + (size * 0.2), top, height - top, (page, x, y) =>
        {
            double left = x + (size * 0.1);
            double bottomY = y + (height - top);
            double topY = y - top;
            page.Save().LineWidth(thickness);
            page.MoveTo(left + (bracket * 0.6), topY).LineTo(left, topY).LineTo(left, bottomY).LineTo(left + (bracket * 0.6), bottomY).Stroke();
            double right = left + (2 * bracket * 0.5) + inside + (bracket * 0.5);
            page.MoveTo(right - (bracket * 0.6), topY).LineTo(right, topY).LineTo(right, bottomY).LineTo(right - (bracket * 0.6), bottomY).Stroke();
            page.Restore();
            double rowTop = topY;
            for (int r = 0; r < rows; r++)
            {
                double baseline = rowTop + ascents[r];
                double cellX = left + bracket;
                for (int c = 0; c < columns; c++)
                {
                    bool emphasised = matrix.EmphasisColumn == c || matrix.EmphasisRows.Contains(r);
                    cells[r][c].Draw(page, cellX + (widths[c] - cells[r][c].Width), baseline, emphasised ? EmphasisColor : null);
                    cellX += widths[c] + columnGap;
                }

                rowTop += ascents[r] + descents[r] + rowGap;
            }
        });
    }

    // Wiersz: elementy obok siebie na wspólnej linii bazowej.
    private static MathBox Row(IReadOnlyList<MathBox> parts)
    {
        // Szerokość sumaryczna.
        double width = parts.Sum(part => part.Width);
        // Największa wysokość.
        double ascent = parts.Count == 0 ? 0 : parts.Max(part => part.Ascent);
        // Największa głębokość.
        double descent = parts.Count == 0 ? 0 : parts.Max(part => part.Descent);
        // Elementy po kolei.
        return new(width, ascent, descent, (page, x, y) =>
        {
            double at = x;
            foreach (MathBox part in parts)
            {
                part.Draw(page, at, y, null);
                at += part.Width;
            }
        });
    }

    // Elementy z separatorem między nimi.
    private static MathBox Join(IEnumerable<MathBox> items, Func<MathBox> separator, double size)
    {
        // Rozmiar nieużywany (wspólna sygnatura).
        _ = size;
        // Części wiersza.
        List<MathBox> parts = [];
        // Dla każdego elementu.
        foreach (MathBox item in items)
        {
            // Przed każdym poza pierwszym separator.
            if (parts.Count > 0)
            {
                // Separator.
                parts.Add(separator());
            }

            // Element.
            parts.Add(item);
        }

        // Wiersz.
        return Row(parts);
    }

    // Czy wzór wymaga nawiasu wewnątrz sumy albo iloczynu.
    private static bool NeedsParentheses(MathNode node, bool inProduct) => node switch
    {
        // Suma kilku składników.
        MathNode.Sum { Terms.Count: > 1 } => true,
        // Suma z jednym ujemnym składnikiem.
        MathNode.Sum { Terms: [{ Negative: true }] } => true,
        // Równanie albo wiersz.
        MathNode.Equation or MathNode.Row => true,
        // Reszta bez nawiasu.
        _ => false,
    } && (inProduct || node is not MathNode.Sum { Terms: [{ Negative: true }] }); // Ujemny składnik w sumie nie potrzebuje nawiasu.

    // Czy wzór wymaga nawiasu jako podstawa potęgi.
    private static bool NeedsParenthesesAsBase(MathNode node) => node switch
    {
        // Wzory złożone.
        MathNode.Sum or MathNode.Product or MathNode.Power or MathNode.Equation or MathNode.Row => true,
        // Ułamek dziesiętny.
        MathNode.Number { Value.IsInteger: false } => true,
        // Reszta bez nawiasu.
        _ => false,
    };

    // Czy wzór zaczyna się od cyfry.
    private static bool StartsWithDigit(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number => true,
        // Potęga: według podstawy.
        MathNode.Power power => StartsWithDigit(power.Base),
        // Iloczyn: według pierwszego czynnika.
        MathNode.Product product => StartsWithDigit(product.Factors[0]),
        // Reszta nie.
        _ => false,
    };
}
