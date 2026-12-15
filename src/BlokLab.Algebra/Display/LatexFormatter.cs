using System.Text;

namespace BlokLab.Algebra.Display;

/// <summary>
/// LaTeX form of a <see cref="MathNode"/> (math mode, without <c>$</c>): <c>\frac{G_{1} G_{2}}{1 + G_{1} G_{2} H_{1}}</c>,
/// <c>s^{2} + 2 s + 4</c>, <c>\omega_{n}</c>. Factors are separated by a space; <c>\cdot</c> stands only before a factor
/// that starts with a digit (<c>2 \cdot 3</c>), where a space would merge two numbers. Parentheses only where precedence
/// needs them, as <c>\left( … \right)</c> around a fraction. Decimal numbers use the decimal comma (<c>0{,}5</c>).
/// </summary>
public static class LatexFormatter
{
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
    private enum Level
    {
        Loose,          // equation, row, text
        Sum,            // a + b
        Negation,       // -a
        Product,        // a b
        Power,          // a^{2}
        Atom,           // 2, G_{1}, \frac{…}{…}, (…)
    }

    // A formatted piece; Tall marks a piece containing a fraction, which gets \left( \right) when wrapped.
    private readonly record struct Piece(string Text, Level Level, bool Tall = false);

    /// <summary>The LaTeX code of <paramref name="node"/>.</summary>
    public static string Format(MathNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Write(node).Text;
    }

    private static Piece Write(MathNode node) => node switch
    {
        MathNode.Number n => WriteNumber(n),
        MathNode.Symbol s => new(Letters(s.Letter) + (s.Subscript is { } sub ? $"_{{{Letters(sub)}}}" : ""), Level.Atom),
        MathNode.Sum sum => WriteSum(sum),
        MathNode.Product p => WriteProduct(p),
        MathNode.Fraction f => new($@"\frac{{{Write(f.Numerator).Text}}}{{{Write(f.Denominator).Text}}}", Level.Atom, Tall: true),
        MathNode.Power p => WritePower(p),
        MathNode.Group g => Parenthesized(Write(g.Inner)),
        MathNode.Equation e => Joined(e.Sides, " = "),
        MathNode.Text t => new($@"\text{{{EscapeText(t.Value)}}}", Level.Loose),
        MathNode.Row r => Joined(r.Items, " "),
        MathNode.Matrix m => WriteMatrix(m),
        MathNode.Root r => WriteRoot(r),
        MathNode.Function f => WriteFunction(f),
        MathNode.Derivative d => WriteDerivative(d),
        MathNode.Evaluated e => WriteEvaluated(e),
        MathNode.OneSided o => new($"{Wrapped(o.Value, Level.Atom).Text}^{{{(o.FromRight ? "+" : "-")}}}", Level.Power),
        MathNode.Step s => new($@"1{Parenthesized(Write(s.Argument)).Text}", Level.Atom),
        MathNode.Delta d => new($@"\delta{Parenthesized(Write(d.Argument)).Text}", Level.Atom),
        MathNode.Highlight h => WriteHighlight(h),
        MathNode.Cancel c => WriteCancel(c),
        MathNode.Limit l => WriteLimit(l),
        MathNode.Boxed b => WriteBoxed(b),
        MathNode.AlignedChain a => WriteChain(a),
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    private static Piece WriteNumber(MathNode.Number number)
    {
        BigRational value = number.Value;
        if (value.IsInteger)
        {
            return new(NumberText.Integer(value.Numerator), Level.Atom);
        }

        return number.Style == NumberStyle.Decimal
            ? new(NumberText.Decimal(value, number.Separator ?? ',').Replace(",", "{,}", StringComparison.Ordinal), Level.Atom)
            : new($@"\frac{{{NumberText.Integer(value.Numerator)}}}{{{NumberText.Integer(value.Denominator)}}}", Level.Atom, Tall: true);
    }

    private static Piece WriteSum(MathNode.Sum sum)
    {
        if (sum.Terms is [{ Negative: false } single])
        {
            return Write(single.Node);
        }

        var text = new StringBuilder();
        bool tall = false;
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            MathNode.SumTerm term = sum.Terms[i];
            text.Append((i, term.Negative) switch
            {
                (0, false) => "",
                (0, true) => "-",
                (_, false) => " + ",
                (_, true) => " - ",
            });
            Piece piece = Wrapped(term.Node, Level.Product);
            text.Append(piece.Text);
            tall |= piece.Tall;
        }

        return new(text.ToString(), sum.Terms.Count == 1 ? Level.Negation : Level.Sum, tall);
    }

    private static Piece WriteProduct(MathNode.Product product)
    {
        var text = new StringBuilder();
        bool tall = false;
        for (int i = 0; i < product.Factors.Count; i++)
        {
            Piece piece = Wrapped(product.Factors[i], i == 0 ? Level.Product : Level.Power);
            if (i > 0)
            {
                text.Append(char.IsAsciiDigit(piece.Text[0]) ? @" \cdot " : " ");
            }

            text.Append(piece.Text);
            tall |= piece.Tall;
        }

        return new(text.ToString(), Level.Product, tall);
    }

    private static Piece WriteRoot(MathNode.Root root)
    {
        Piece radicand = Write(root.Radicand);
        string index = root.Index is null ? "" : $"[{Write(root.Index).Text}]";
        return new($@"\sqrt{index}{{{radicand.Text}}}", Level.Atom, radicand.Tall);
    }

    private static string FunctionName(string name) => name switch
    {
        FormulaWords.Laplace => @"\mathcal{L}",
        FormulaWords.InverseLaplace => @"\mathcal{L}^{-1}",
        "sin" or "cos" or "sinh" or "cosh" or "exp" => @"\" + name,
        _ => $@"\operatorname{{{EscapeText(name)}}}",
    };

    private static Piece WriteFunction(MathNode.Function function)
    {
        string name = FunctionName(function.Name);
        Piece argument = Write(function.Argument);
        return function.Brackets switch
        {
            FunctionBrackets.Round => new(name + Parenthesized(argument).Text, Level.Atom, argument.Tall),
            FunctionBrackets.Curly => new(argument.Tall ? $@"{name}\left\{{{argument.Text}\right\}}" : $@"{name}\{{{argument.Text}\}}", Level.Atom, argument.Tall),
            _ => new($"{name} {Wrapped(function.Argument, Level.Power).Text}", Level.Product, argument.Tall),
        };
    }

    private static Piece WriteDerivative(MathNode.Derivative derivative)
    {
        Piece subject = Wrapped(derivative.Subject, Level.Atom);
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            string marks = derivative.Order <= 3 ? new string('\'', derivative.Order) : $"^{{({derivative.Order})}}";
            return new(subject.Text + marks, Level.Atom, subject.Tall);
        }

        string order = derivative.Order == 1 ? "" : $"^{{{derivative.Order}}}";
        return new($@"\frac{{\mathrm{{d}}{order}{subject.Text}}}{{\mathrm{{d}}{derivative.Variable}{order}}}", Level.Atom, Tall: true);
    }

    private static Piece WriteEvaluated(MathNode.Evaluated evaluated)
    {
        Piece expression = evaluated.Expression is MathNode.Row ? Write(evaluated.Expression) : Wrapped(evaluated.Expression, Level.Atom);
        Piece point = Write(evaluated.Point);
        if (evaluated.Variable is null)
        {
            return new(expression.Text + Parenthesized(point).Text, Level.Atom, expression.Tall || point.Tall);
        }

        return new($@"\left. {expression.Text} \right|_{{{Write(evaluated.Variable).Text}={point.Text}}}", Level.Atom, expression.Tall);
    }

    private static Piece WriteHighlight(MathNode.Highlight highlight)
    {
        Piece inner = Write(highlight.Inner);
        string color = highlight.Kind switch
        {
            HighlightKind.New => "#2e7d32",
            HighlightKind.Replaced => "#c62828",
            _ => "#ef6c00",
        };
        return inner with { Text = $@"\textcolor{{{color}}}{{{inner.Text}}}" };
    }

    private static Piece WriteCancel(MathNode.Cancel cancel)
    {
        Piece inner = Write(cancel.Inner);
        return inner with { Text = $@"\cancel{{{inner.Text}}}" };
    }

    private static Piece WriteLimit(MathNode.Limit limit)
    {
        Piece expression = limit.Expression is MathNode.Row ? Write(limit.Expression) : Wrapped(limit.Expression, Level.Product);
        return new($@"\lim_{{{Write(limit.Variable).Text} \to {Write(limit.Target).Text}}} {expression.Text}", Level.Product, expression.Tall);
    }

    private static Piece WriteBoxed(MathNode.Boxed boxed)
    {
        Piece inner = Write(boxed.Inner);
        return new($@"\boxed{{{inner.Text}}}", Level.Atom, inner.Tall);
    }

    // \begin{aligned} y &= a \\ &= b \end{aligned}
    private static Piece WriteChain(MathNode.AlignedChain chain)
    {
        List<string> rows = [];
        bool tall = false;
        foreach (MathNode.AlignedRow row in chain.Rows)
        {
            Piece right = Write(row.Right);
            string left = row.Left is null ? "" : Write(row.Left).Text;
            rows.Add($"{left} &= {right.Text}");
            tall |= right.Tall;
        }

        return new(@"\begin{aligned}" + string.Join(@" \\ ", rows) + @"\end{aligned}", Level.Atom, Tall: true);
    }

    private static Piece WriteMatrix(MathNode.Matrix matrix)
    {
        string[] rows = matrix.Rows.Select(row => string.Join(" & ", row.Select(cell => Write(cell).Text))).ToArray();
        string separator = @" \\ ";
        return new("\\begin{pmatrix}" + string.Join(separator, rows) + "\\end{pmatrix}", Level.Atom);
    }

    // A fraction as the base needs parentheses too: \left(\frac{1}{2}\right)^{2}.
    private static Piece WritePower(MathNode.Power power)
    {
        Piece basePiece = Write(power.Base);
        if (power.Base is not MathNode.Group && (basePiece.Level < Level.Atom || basePiece.Tall))
        {
            basePiece = Parenthesized(basePiece);
        }

        return new($"{basePiece.Text}^{{{Write(power.Exponent).Text}}}", Level.Power, basePiece.Tall);
    }

    private static Piece Joined(IEnumerable<MathNode> nodes, string separator)
    {
        List<Piece> pieces = [.. nodes.Select(Write)];
        return new(string.Join(separator, pieces.Select(p => p.Text)), Level.Loose, pieces.Any(p => p.Tall));
    }

    private static Piece Wrapped(MathNode node, Level needed)
    {
        Piece piece = Write(node);
        return piece.Level < needed ? Parenthesized(piece) : piece;
    }

    private static Piece Parenthesized(Piece inner) =>
        inner.Tall ? new($@"\left({inner.Text}\right)", Level.Atom, Tall: true) : new($"({inner.Text})", Level.Atom);

    // Greek letters as commands; a space after a command that a letter follows (\zeta n, not \zetan).
    private static string Letters(string text)
    {
        var result = new StringBuilder();
        foreach (char c in text)
        {
            if (result.Length > 0 && result[^1] != '}' && char.IsAsciiLetter(c) && EndsWithCommand(result))
            {
                result.Append(' ');
            }

            result.Append(Greek.TryGetValue(c, out string? command) ? command : c.ToString());
        }

        return result.ToString();
    }

    private static bool EndsWithCommand(StringBuilder text)
    {
        int i = text.Length - 1;
        while (i >= 0 && char.IsAsciiLetter(text[i]))
        {
            i--;
        }

        return i >= 0 && i < text.Length - 1 && text[i] == '\\';
    }

    private static string EscapeText(string text)
    {
        var result = new StringBuilder();
        foreach (char c in text)
        {
            result.Append(c switch
            {
                '\\' => @"\textbackslash{}",
                '{' or '}' or '$' or '&' or '#' or '_' or '%' => "\\" + c,
                '^' => @"\textasciicircum{}",
                '~' => @"\textasciitilde{}",
                _ => c.ToString(),
            });
        }

        return result.ToString();
    }
}
