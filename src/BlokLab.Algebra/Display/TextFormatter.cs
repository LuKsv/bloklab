namespace BlokLab.Algebra.Display;

/// <summary>
/// Plain text form of a <see cref="MathNode"/>. Algebraic expressions can be read back by <c>ExprParser</c>:
/// <c>G1*G2/(1 + G1*G2*H1)</c>, <c>s^2 + 2*s + 4</c>, <c>K_p</c>, <c>-H1/(1 + G1*G2*H1)</c>.
/// Matrices are rendered as bracketed rows for readability and are not an <c>ExprParser</c> expression.
/// Explicit <c>*</c> between factors, spaces only around <c>+</c>, <c>-</c> and <c>=</c>, ASCII operators and decimal point;
/// Greek letters stay as they are (<c>ω_n</c>), because the parser reads them. Parentheses are added only where the
/// parser's precedence needs them.
/// </summary>
public static class TextFormatter
{
    // Binding strength of a formatted piece, weakest first; a piece is wrapped in parentheses when its context needs more.
    private enum Level
    {
        Loose,          // equation, row, text: never inside an operation
        Sum,            // a + b
        Negation,       // -a
        Multiplicative, // a*b, a/b, 3/4
        Power,          // a^2
        Atom,           // 2, 0.5, G1, (…)
    }

    /// <summary>The text of <paramref name="node"/>.</summary>
    public static string Format(MathNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Write(node).Text;
    }

    private static (string Text, Level Level) Write(MathNode node) => node switch
    {
        MathNode.Number n => WriteNumber(n),
        MathNode.Symbol s => (SymbolName(s), Level.Atom),
        MathNode.Sum sum => WriteSum(sum),
        MathNode.Product p => (string.Join("*", p.Factors.Select((f, i) => Wrapped(f, i == 0 ? Level.Multiplicative : Level.Power))), Level.Multiplicative),
        MathNode.Fraction f => ($"{Wrapped(f.Numerator, Level.Multiplicative)}/{Wrapped(f.Denominator, Level.Power)}", Level.Multiplicative),
        MathNode.Power p => ($"{Wrapped(p.Base, Level.Atom)}^{Exponent(p.Exponent)}", Level.Power),
        MathNode.Group g => ($"({Write(g.Inner).Text})", Level.Atom),
        MathNode.Equation e => (string.Join(" = ", e.Sides.Select(side => Write(side).Text)), Level.Loose),
        MathNode.Text t => (t.Value, Level.Loose),
        MathNode.Row r => (string.Join(" ", r.Items.Select(item => Write(item).Text)), Level.Loose),
        MathNode.Matrix m => ("[" + string.Join("; ", m.Rows.Select(row => string.Join(", ", row.Select(cell => Write(cell).Text)))) + "]", Level.Atom),
        MathNode.Root r => WriteRoot(r),
        MathNode.Function f => WriteFunction(f),
        MathNode.Derivative d => WriteDerivative(d),
        MathNode.Evaluated e => WriteEvaluated(e),
        MathNode.OneSided o => ($"{Wrapped(o.Value, Level.Atom)}{(o.FromRight ? "+" : "-")}", Level.Atom),
        MathNode.Step s => ($"1({Write(s.Argument).Text})", Level.Atom),
        MathNode.Delta d => ($"delta({Write(d.Argument).Text})", Level.Atom),
        MathNode.Highlight h => Write(h.Inner),
        MathNode.Cancel c => ($"cancel({Write(c.Inner).Text})", Level.Atom),
        MathNode.Limit l => ($"lim({Write(l.Variable).Text} -> {Write(l.Target).Text}) {(l.Expression is MathNode.Row ? Write(l.Expression).Text : Wrapped(l.Expression, Level.Multiplicative))}", Level.Multiplicative),
        MathNode.Boxed b => ($"box({Write(b.Inner).Text})", Level.Atom),
        MathNode.AlignedChain a => (string.Join("\n", ChainLines(a)), Level.Loose),
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    // Rows under each other with the equals signs in one column: the left sides are padded to the width of the first one.
    private static IEnumerable<string> ChainLines(MathNode.AlignedChain chain)
    {
        int width = chain.Rows[0].Left is null ? 0 : Write(chain.Rows[0].Left!).Text.Length;
        return chain.Rows.Select(row => $"{(row.Left is null ? "" : Write(row.Left).Text).PadRight(width)} = {Write(row.Right).Text}");
    }

    private static (string Text, Level Level) WriteRoot(MathNode.Root root) =>
        root.Index is null
            ? ($"sqrt({Write(root.Radicand).Text})", Level.Atom)
            : ($"root({Write(root.Index).Text}, {Write(root.Radicand).Text})", Level.Atom);

    private static (string Text, Level Level) WriteFunction(MathNode.Function function)
    {
        string name = function.Name switch
        {
            FormulaWords.Laplace => "L",
            FormulaWords.InverseLaplace => "L^-1",
            _ => function.Name,
        };
        return function.Brackets switch
        {
            FunctionBrackets.Round => ($"{name}({Write(function.Argument).Text})", Level.Atom),
            FunctionBrackets.Curly => ($"{name}{{{Write(function.Argument).Text}}}", Level.Atom),
            _ => ($"{name} {Wrapped(function.Argument, Level.Power)}", Level.Multiplicative),
        };
    }

    private static (string Text, Level Level) WriteDerivative(MathNode.Derivative derivative)
    {
        string subject = Wrapped(derivative.Subject, Level.Atom);
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            return (derivative.Order <= 3 ? subject + new string('\'', derivative.Order) : $"{subject}^({derivative.Order})", Level.Atom);
        }

        string order = derivative.Order == 1 ? "" : $"^{derivative.Order}";
        return ($"d{order}{subject}/d{derivative.Variable}{order}", Level.Multiplicative);
    }

    private static (string Text, Level Level) WriteEvaluated(MathNode.Evaluated evaluated) =>
        evaluated.Variable is null
            ? ($"{(evaluated.Expression is MathNode.Row ? Write(evaluated.Expression).Text : Wrapped(evaluated.Expression, Level.Atom))}({Write(evaluated.Point).Text})", Level.Atom)
            : ($"{(evaluated.Expression is MathNode.Row ? Write(evaluated.Expression).Text : Wrapped(evaluated.Expression, Level.Atom))}|_({Write(evaluated.Variable).Text}={Write(evaluated.Point).Text})", Level.Atom);

    private static (string Text, Level Level) WriteNumber(MathNode.Number number)
    {
        BigRational value = number.Value;
        if (value.IsInteger)
        {
            return (NumberText.Integer(value.Numerator), Level.Atom);
        }

        return number.Style == NumberStyle.Decimal
            ? (NumberText.Decimal(value, number.Separator ?? '.'), Level.Atom)
            : ($"{NumberText.Integer(value.Numerator)}/{NumberText.Integer(value.Denominator)}", Level.Multiplicative);
    }

    private static (string Text, Level Level) WriteSum(MathNode.Sum sum)
    {
        if (sum.Terms is [{ Negative: false } single])
        {
            return Write(single.Node);
        }

        var text = new System.Text.StringBuilder();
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
            text.Append(Wrapped(term.Node, Level.Multiplicative));
        }

        return (text.ToString(), sum.Terms.Count == 1 ? Level.Negation : Level.Sum);
    }

    // The exponent the parser accepts: an integer, a negative one in parentheses (s^(-1)); anything else in parentheses.
    private static string Exponent(MathNode exponent) => exponent switch
    {
        MathNode.Number { Value.IsInteger: true } n => NumberText.Integer(n.Value.Numerator),
        _ => $"({Write(exponent).Text})",
    };

    // The text of node, in parentheses when it binds weaker than its place needs.
    private static string Wrapped(MathNode node, Level needed)
    {
        (string text, Level level) = Write(node);
        return level < needed ? $"({text})" : text;
    }

    // Back from the displayed subscript to the name (MathNode.FromSymbol): G with 1 → G1, K with p → K_p,
    // G with z1 → G_z1, H with "2,a" → H2_a.
    private static string SymbolName(MathNode.Symbol symbol)
    {
        string? subscript = symbol.Subscript;
        if (subscript is null)
        {
            return symbol.Letter;
        }

        if (subscript.All(char.IsAsciiDigit))
        {
            return symbol.Letter + subscript;
        }

        int comma = subscript.IndexOf(',', StringComparison.Ordinal);
        return comma >= 0
            ? $"{symbol.Letter}{subscript[..comma]}_{subscript[(comma + 1)..]}"
            : $"{symbol.Letter}_{subscript}";
    }
}
