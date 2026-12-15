using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// Lays out a formula (<see cref="MathNode"/>) as vector drawing for a PDF: fractions with a bar, raised powers, lowered indices, matrices with
/// brackets, parentheses where needed. Text is measured with the font of the document, so the layout is exact and the text stays selectable.
/// </summary>
public sealed class MathPdfLayout(PdfFont font)
{
    private const double ScriptScale = 0.7;
    private static readonly PdfColor EmphasisColor = new(0, 90, 170);

    /// <summary>The formula at a font size in points.</summary>
    public MathBox Layout(MathNode node, double size)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Build(node, size);
    }

    private MathBox Build(MathNode node, double size) => node switch
    {
        MathNode.Number number => BuildNumber(number, size),
        MathNode.Symbol symbol => BuildSymbol(symbol, size),
        MathNode.Sum sum => BuildSum(sum, size),
        MathNode.Product product => BuildProduct(product, size),
        MathNode.Fraction fraction => Stack(Build(fraction.Numerator, size), Build(fraction.Denominator, size), size),
        MathNode.Power power => BuildPower(power, size),
        MathNode.Group group => Parenthesised(Build(group.Inner, size), size),
        MathNode.Equation equation => Join(equation.Sides.Select(side => Build(side, size)), () => Text(" = ", size), size),
        MathNode.Text text => Text(text.Value, size),
        MathNode.Row row => Join(row.Items.Select(item => Build(item, size)), () => Space(size * 0.3), size),
        MathNode.Matrix matrix => BuildMatrix(matrix, size),
        MathNode.Root root => BuildRoot(root, size),
        MathNode.Function function => BuildFunction(function, size),
        MathNode.Derivative derivative => BuildDerivative(derivative, size),
        MathNode.Evaluated evaluated => BuildEvaluated(evaluated, size),
        MathNode.OneSided oneSided => Build(new MathNode.Power(oneSided.Value, new MathNode.Text(oneSided.FromRight ? "+" : "−")), size),
        MathNode.Step step => Row([Text("1", size), Parenthesised(Build(step.Argument, size), size)]),
        MathNode.Delta delta => Row([Text("δ", size), Parenthesised(Build(delta.Argument, size), size)]),
        MathNode.Highlight highlight => BuildHighlight(highlight, size),
        MathNode.Cancel cancel => BuildCancel(cancel, size),
        MathNode.Limit limit => BuildLimit(limit, size),
        MathNode.Boxed boxed => BuildBoxed(boxed, size),
        MathNode.AlignedChain chain => BuildChain(chain, size),
        _ => throw new InvalidOperationException($"Nieznany element wzoru {node.GetType().Name}."),
    };

    // Unicode subscripts and superscripts that most fonts (Arial too) lack: they are drawn as small ordinary letters, lowered or raised.
    private const string SubscriptLetters = "₀₁₂₃₄₅₆₇₈₉ₐₑₕᵢⱼₖₗₘₙₒₚᵣₛₜᵤᵥₓᵦᵧᵨᵩᵪ";
    private const string SubscriptBase = "0123456789aehijklmnoprstuvxβγρφχ";
    private const string SuperscriptLetters = "⁰⁴⁵⁶⁷⁸⁹⁻ⁿⁱ";
    private const string SuperscriptBase = "0456789−ni";

    private MathBox Text(string text, double size, PdfColor? color = null)
    {
        // The script L of the Laplace transform is missing from many fonts; a plain L stands in for it.
        if (font.Font.GlyphIndex(0x2112) == 0)
        {
            text = text.Replace('ℒ', 'L');
        }

        // Pieces of the text: ordinary stretches and single script characters the font cannot show.
        List<(string Text, double Shift, double Scale)> pieces = [];
        var plain = new System.Text.StringBuilder();
        foreach (System.Text.Rune rune in text.EnumerateRunes())
        {
            string letter = rune.ToString();
            int sub = font.Font.GlyphIndex(rune.Value) == 0 && letter.Length == 1 ? SubscriptLetters.IndexOf(letter[0]) : -1;
            int sup = sub < 0 && font.Font.GlyphIndex(rune.Value) == 0 && letter.Length == 1 ? SuperscriptLetters.IndexOf(letter[0]) : -1;
            if (sub < 0 && sup < 0)
            {
                plain.Append(letter);
                continue;
            }

            if (plain.Length > 0)
            {
                pieces.Add((plain.ToString(), 0, 1));
                plain.Clear();
            }

            pieces.Add(sub >= 0 ? (SubscriptBase[sub].ToString(), size * 0.22, ScriptScale) : (SuperscriptBase[sup].ToString(), -size * 0.38, ScriptScale));
        }

        if (plain.Length > 0)
        {
            pieces.Add((plain.ToString(), 0, 1));
        }

        double width = pieces.Sum(piece => font.Measure(piece.Text, size * piece.Scale));
        double descent = Math.Max(size * 0.22, pieces.Max(piece => piece.Shift + (size * piece.Scale * 0.22)));
        double ascent = Math.Max(size * 0.75, pieces.Max(piece => (size * piece.Scale * 0.75) - piece.Shift));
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

    private static MathBox Space(double width) => new(width, 0, 0, (_, _, _) => { });

    private MathBox BuildNumber(MathNode.Number number, double size)
    {
        BigRational value = number.Value;
        if (value.IsInteger)
        {
            return Text(value.Numerator.ToString(System.Globalization.CultureInfo.InvariantCulture), size);
        }

        return number.Style == NumberStyle.Decimal
            ? Text(UnicodeFormatter.Format(number), size)
            : Stack(Text(value.Numerator.ToString(System.Globalization.CultureInfo.InvariantCulture), size), Text(value.Denominator.ToString(System.Globalization.CultureInfo.InvariantCulture), size), size);
    }

    private MathBox BuildSymbol(MathNode.Symbol symbol, double size)
    {
        MathBox letter = Text(symbol.Letter, size);
        if (symbol.Subscript is not { } subscript)
        {
            return letter;
        }

        MathBox index = Text(subscript, size * ScriptScale);
        double drop = size * 0.22;
        return new(letter.Width + index.Width, letter.Ascent, Math.Max(letter.Descent, drop + index.Descent), (page, x, y) =>
        {
            letter.Draw(page, x, y, null);
            index.Draw(page, x + letter.Width, y + drop, null);
        });
    }

    private MathBox BuildSum(MathNode.Sum sum, double size)
    {
        List<MathBox> parts = [];
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            MathNode.SumTerm term = sum.Terms[i];
            MathBox body = NeedsParentheses(term.Node, inProduct: false) ? Parenthesised(Build(term.Node, size), size) : Build(term.Node, size);
            string sign = (i, term.Negative) switch
            {
                (0, false) => string.Empty,
                (0, true) => "−",
                (_, false) => " + ",
                (_, true) => " − ",
            };
            if (sign.Length > 0)
            {
                parts.Add(Text(sign, size));
            }

            parts.Add(body);
        }

        return Row(parts);
    }

    private MathBox BuildProduct(MathNode.Product product, double size)
    {
        List<MathBox> parts = [];
        for (int i = 0; i < product.Factors.Count; i++)
        {
            MathNode factor = product.Factors[i];
            if (i > 0 && StartsWithDigit(factor))
            {
                parts.Add(Text("·", size));
            }

            MathBox box = Build(factor, size);
            parts.Add(NeedsParentheses(factor, inProduct: true) ? Parenthesised(box, size) : box);
        }

        return Row(parts);
    }

    private MathBox BuildPower(MathNode.Power power, double size)
    {
        MathBox baseBox = Build(power.Base, size);
        if (NeedsParenthesesAsBase(power.Base))
        {
            baseBox = Parenthesised(baseBox, size);
        }

        MathBox exponent = Build(power.Exponent, size * ScriptScale);
        double rise = Math.Max(baseBox.Ascent * 0.55, size * 0.38);
        return new(baseBox.Width + exponent.Width + (size * 0.04), Math.Max(baseBox.Ascent, rise + exponent.Ascent), baseBox.Descent, (page, x, y) =>
        {
            baseBox.Draw(page, x, y, null);
            exponent.Draw(page, x + baseBox.Width + (size * 0.04), y - rise, null);
        });
    }

    // Numerator over denominator with a bar between them.
    private static MathBox Stack(MathBox top, MathBox bottom, double size)
    {
        double pad = size * 0.2;
        double width = Math.Max(top.Width, bottom.Width) + (2 * pad);
        double axis = size * 0.3;
        double gap = size * 0.18;
        double thickness = Math.Max(0.5, size * 0.06);
        double topBase = -(axis + gap + top.Descent);
        double bottomBase = -axis + gap + bottom.Ascent;
        return new(width, axis + gap + top.Height, bottom.Height + gap - axis, (page, x, y) =>
        {
            top.Draw(page, x + ((width - top.Width) / 2), y + topBase, null);
            bottom.Draw(page, x + ((width - bottom.Width) / 2), y + bottomBase, null);
            page.Save().LineWidth(thickness).Line(x + (pad / 2), y - axis, x + width - (pad / 2), y - axis).Restore();
        });
    }

    private MathBox Parenthesised(MathBox inner, double size)
    {
        double reach = Math.Max(inner.Ascent, size * 0.75);
        double deep = Math.Max(inner.Descent, size * 0.22);
        double width = size * 0.28;
        double thickness = Math.Max(0.5, size * 0.06);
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
        MathBox inner = Build(root.Radicand, size);
        MathBox? index = root.Index is null ? null : Build(root.Index, size * ScriptScale);
        double sign = size * 0.55;
        double rule = Math.Max(0.5, size * 0.06);
        double pad = size * 0.1;
        double lead = index is null ? 0 : Math.Max(0, index.Width - (sign * 0.35));
        double ascent = inner.Ascent + (size * 0.12) + rule;
        double descent = inner.Descent;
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
        MathBox name = function.Name == "ℒ⁻¹"
            ? Build(new MathNode.Power(new MathNode.Symbol("ℒ"), MathNode.Negate(new MathNode.Number(BigRational.One))), size)
            : Text(function.Name, size);
        MathBox argument = Build(function.Argument, size);
        MathBox bracketed = function.Brackets switch
        {
            FunctionBrackets.Round => Parenthesised(argument, size),
            FunctionBrackets.Curly => Row([Text("{", size), argument, Text("}", size)]),
            _ => NeedsParentheses(function.Argument, inProduct: true) ? Parenthesised(argument, size) : argument,
        };
        return Row([name, Space(size * 0.1), bracketed]);
    }

    private MathBox BuildDerivative(MathNode.Derivative derivative, double size)
    {
        MathBox subject = Build(derivative.Subject, size);
        if (NeedsParenthesesAsBase(derivative.Subject))
        {
            subject = Parenthesised(subject, size);
        }

        if (derivative.Notation == DerivativeNotation.Prime)
        {
            return derivative.Order <= 3
                ? Row([subject, Primes(derivative.Order, size)])
                : Build(new MathNode.Power(derivative.Subject, new MathNode.Text($"({derivative.Order})")), size);
        }

        MathNode order = new MathNode.Number(new BigRational(derivative.Order));
        MathBox d = derivative.Order == 1 ? Text("d", size) : Build(new MathNode.Power(new MathNode.Symbol("d"), order), size);
        MathBox variable = derivative.Order == 1 ? Text(derivative.Variable, size) : Build(new MathNode.Power(new MathNode.Symbol(derivative.Variable), order), size);
        return Stack(Row([d, subject]), Row([Text("d", size), variable]), size);
    }

    // Short slanted strokes; the fonts often lack the prime characters.
    private static MathBox Primes(int count, double size)
    {
        double step = size * 0.2;
        double rule = Math.Max(0.5, size * 0.07);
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
        MathBox expression = Build(evaluated.Expression, size);
        if (NeedsParenthesesAsBase(evaluated.Expression) && evaluated.Expression is not MathNode.Row)
        {
            expression = Parenthesised(expression, size);
        }

        if (evaluated.Variable is null)
        {
            return Row([expression, Parenthesised(Build(evaluated.Point, size), size)]);
        }

        MathBox below = Build(new MathNode.Equation(new ValueList<MathNode>([evaluated.Variable, evaluated.Point])), size * ScriptScale);
        double barWidth = size * 0.14;
        double drop = size * 0.4;
        double descent = Math.Max(expression.Descent, drop + below.Descent);
        double rule = Math.Max(0.5, size * 0.06);
        return new(expression.Width + barWidth + below.Width, expression.Ascent, descent, (page, x, y) =>
        {
            expression.Draw(page, x, y, null);
            page.Save().LineWidth(rule).Line(x + expression.Width + (barWidth / 2), y - expression.Ascent, x + expression.Width + (barWidth / 2), y + expression.Descent + (size * 0.1)).Restore();
            below.Draw(page, x + expression.Width + barWidth, y + drop, null);
        });
    }

    private MathBox BuildHighlight(MathNode.Highlight highlight, double size)
    {
        MathBox inner = Build(highlight.Inner, size);
        PdfColor tint = highlight.Kind switch
        {
            HighlightKind.New => new PdfColor(200, 230, 201),
            HighlightKind.Replaced => new PdfColor(255, 205, 210),
            _ => new PdfColor(255, 224, 178),
        };
        double pad = size * 0.06;
        return new(inner.Width + (2 * pad), inner.Ascent + pad, inner.Descent + pad, (page, x, y) =>
        {
            page.Save().FillColor(tint).Rectangle(x, y - inner.Ascent - pad, inner.Width + (2 * pad), inner.Height + (2 * pad)).Fill().Restore();
            inner.Draw(page, x + pad, y, null);
        });
    }

    // A crossed-out factor: a diagonal stroke from the lower left to the upper right corner.
    private MathBox BuildCancel(MathNode.Cancel cancel, double size)
    {
        MathBox inner = Build(cancel.Inner, size);
        double rule = Math.Max(0.5, size * 0.06);
        return new(inner.Width, inner.Ascent, inner.Descent, (page, x, y) =>
        {
            inner.Draw(page, x, y, null);
            page.Save().LineWidth(rule).Line(x, y + inner.Descent, x + inner.Width, y - inner.Ascent).Restore();
        });
    }

    // lim with the variable and its target below, then the expression.
    private MathBox BuildLimit(MathNode.Limit limit, double size)
    {
        MathBox word = Text("lim", size);
        MathBox below = Build(MathNode.RowOf(limit.Variable, new MathNode.Text("→"), limit.Target), size * ScriptScale);
        double width = Math.Max(word.Width, below.Width);
        double gap = size * 0.05;
        MathBox stack = new(width, word.Ascent, word.Descent + gap + below.Height, (page, x, y) =>
        {
            word.Draw(page, x + ((width - word.Width) / 2), y, null);
            below.Draw(page, x + ((width - below.Width) / 2), y + word.Descent + gap + below.Ascent, null);
        });
        MathBox expression = Build(limit.Expression, size);
        if (NeedsParentheses(limit.Expression, inProduct: true))
        {
            expression = Parenthesised(expression, size);
        }

        return Row([stack, Space(size * 0.2), expression]);
    }

    private MathBox BuildBoxed(MathNode.Boxed boxed, double size)
    {
        MathBox inner = Build(boxed.Inner, size);
        double pad = size * 0.25;
        double rule = Math.Max(0.6, size * 0.07);
        return new(inner.Width + (2 * pad), inner.Ascent + pad, inner.Descent + pad, (page, x, y) =>
        {
            page.Save().LineWidth(rule).Rectangle(x + (rule / 2), y - inner.Ascent - pad + (rule / 2), inner.Width + (2 * pad) - rule, inner.Height + (2 * pad) - rule).Stroke().Restore();
            inner.Draw(page, x + pad, y, null);
        });
    }

    // Rows under each other: the left sides right-aligned in one column, then "= right side", so the equals signs line up.
    private MathBox BuildChain(MathNode.AlignedChain chain, double size)
    {
        MathBox[] lefts = [.. chain.Rows.Select(row => row.Left is null ? Space(0) : Build(row.Left, size))];
        MathBox[] rights = [.. chain.Rows.Select(row => Row([Text("=", size), Space(size * 0.3), Build(row.Right, size)]))];
        double leftWidth = lefts.Max(box => box.Width) + (size * 0.3);
        double[] baselines = new double[lefts.Length];
        double rowGap = size * 0.35;
        for (int i = 1; i < baselines.Length; i++)
        {
            double above = Math.Max(lefts[i - 1].Descent, rights[i - 1].Descent);
            double here = Math.Max(lefts[i].Ascent, rights[i].Ascent);
            baselines[i] = baselines[i - 1] + above + rowGap + here;
        }

        double width = leftWidth + rights.Max(box => box.Width);
        double ascent = Math.Max(lefts[0].Ascent, rights[0].Ascent);
        double descent = baselines[^1] + Math.Max(lefts[^1].Descent, rights[^1].Descent);
        return new(width, ascent, descent, (page, x, y) =>
        {
            for (int i = 0; i < lefts.Length; i++)
            {
                lefts[i].Draw(page, x + leftWidth - (size * 0.3) - lefts[i].Width, y + baselines[i], null);
                rights[i].Draw(page, x + leftWidth, y + baselines[i], null);
            }
        });
    }

    private MathBox BuildMatrix(MathNode.Matrix matrix, double size)
    {
        int rows = matrix.Rows.Count;
        int columns = matrix.ColumnCount;
        MathBox[][] cells = [.. matrix.Rows.Select(row => row.Select(cell => Build(cell, size)).ToArray())];
        double[] widths = [.. Enumerable.Range(0, columns).Select(column => cells.Max(row => row[column].Width))];
        double[] ascents = [.. cells.Select(row => Math.Max(size * 0.75, row.Max(cell => cell.Ascent)))];
        double[] descents = [.. cells.Select(row => Math.Max(size * 0.22, row.Max(cell => cell.Descent)))];
        double columnGap = size * 1.0;
        double rowGap = size * 0.35;
        double inside = widths.Sum() + (columnGap * (columns - 1));
        double bracket = size * 0.35;
        double height = Enumerable.Range(0, rows).Sum(r => ascents[r] + descents[r]) + (rowGap * (rows - 1));
        double axis = size * 0.3;
        double top = (height / 2) + axis;      // above the baseline of the whole matrix
        double thickness = Math.Max(0.5, size * 0.06);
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

    private static MathBox Row(IReadOnlyList<MathBox> parts)
    {
        double width = parts.Sum(part => part.Width);
        double ascent = parts.Count == 0 ? 0 : parts.Max(part => part.Ascent);
        double descent = parts.Count == 0 ? 0 : parts.Max(part => part.Descent);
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

    private static MathBox Join(IEnumerable<MathBox> items, Func<MathBox> separator, double size)
    {
        _ = size;
        List<MathBox> parts = [];
        foreach (MathBox item in items)
        {
            if (parts.Count > 0)
            {
                parts.Add(separator());
            }

            parts.Add(item);
        }

        return Row(parts);
    }

    private static bool NeedsParentheses(MathNode node, bool inProduct) => node switch
    {
        MathNode.Sum { Terms.Count: > 1 } => true,
        MathNode.Sum { Terms: [{ Negative: true }] } => true,
        MathNode.Equation or MathNode.Row => true,
        _ => false,
    } && (inProduct || node is not MathNode.Sum { Terms: [{ Negative: true }] });

    private static bool NeedsParenthesesAsBase(MathNode node) => node switch
    {
        MathNode.Sum or MathNode.Product or MathNode.Power or MathNode.Equation or MathNode.Row => true,
        MathNode.Number { Value.IsInteger: false } => true,
        _ => false,
    };

    private static bool StartsWithDigit(MathNode node) => node switch
    {
        MathNode.Number => true,
        MathNode.Power power => StartsWithDigit(power.Base),
        MathNode.Product product => StartsWithDigit(product.Factors[0]),
        _ => false,
    };
}
