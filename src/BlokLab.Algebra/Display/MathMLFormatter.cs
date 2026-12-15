using System.Xml.Linq;

namespace BlokLab.Algebra.Display;

/// <summary>
/// MathML Core markup of a <see cref="MathNode"/> for the browser: <c>&lt;math&gt;</c> with <c>mfrac</c>, <c>msub</c>,
/// <c>msup</c>, <c>msubsup</c>, <c>mrow</c>, <c>mi</c>, <c>mn</c>, <c>mo</c> and <c>mtext</c> only. Built with
/// <see cref="XElement"/>, so text is always escaped. Minus as <c>−</c>, decimal comma (<c>0,5</c>), invisible times
/// between factors (<c>·</c> before a number), parentheses only where precedence needs them.
/// </summary>
public static class MathMLFormatter
{
    /// <summary>The MathML namespace.</summary>
    public static readonly XNamespace Namespace = "http://www.w3.org/1998/Math/MathML";

    private const string MinusSign = "−";
    private const string InvisibleTimes = "⁢";

    // Binding strength of a formatted piece, weakest first; a piece is wrapped in parentheses when its context needs more.
    private enum Level
    {
        Loose,    // equation, row, text
        Sum,      // a + b
        Negation, // −a
        Product,  // a b
        Power,    // a²
        Atom,     // 2, G₁, fraction bar, (…)
    }

    private readonly record struct Piece(XElement Element, Level Level);

    /// <summary>
    /// The markup of <paramref name="node"/>: <c>&lt;math display="block"&gt;</c> when <paramref name="block"/>
    /// (a formula on its own line), otherwise inline <c>&lt;math&gt;</c>.
    /// </summary>
    public static string Format(MathNode node, bool block = false) => ToElement(node, block).ToString(SaveOptions.DisableFormatting);

    /// <summary>The <c>&lt;math&gt;</c> element of <paramref name="node"/> (see <see cref="Format"/>).</summary>
    public static XElement ToElement(MathNode node, bool block = false)
    {
        ArgumentNullException.ThrowIfNull(node);
        var math = new XElement(Namespace + "math", Write(node).Element);
        if (block)
        {
            math.SetAttributeValue("display", "block");
        }

        return math;
    }

    private static Piece Write(MathNode node) => node switch
    {
        MathNode.Number n => new(WriteNumber(n), Level.Atom),
        MathNode.Symbol s => new(WriteSymbol(s), Level.Atom),
        MathNode.Sum sum => WriteSum(sum),
        MathNode.Product p => WriteProduct(p),
        MathNode.Fraction f => new(M("mfrac", Write(f.Numerator).Element, Write(f.Denominator).Element), Level.Atom),
        MathNode.Power p => WritePower(p),
        MathNode.Group g => new(Parenthesized(Write(g.Inner).Element), Level.Atom),
        MathNode.Equation e => new(M("mrow", Interleave(e.Sides.Select(side => Write(side).Element), () => Mo("="))), Level.Loose),
        MathNode.Text t => new(M("mtext", t.Value), Level.Loose),
        MathNode.Row r => new(M("mrow", r.Items.Select(item => Write(item).Element)), Level.Loose),
        MathNode.Matrix m => WriteMatrix(m),
        MathNode.Root r => new(r.Index is null ? M("msqrt", Write(r.Radicand).Element) : M("mroot", Write(r.Radicand).Element, Write(r.Index).Element), Level.Atom),
        MathNode.Function f => WriteFunction(f),
        MathNode.Derivative d => WriteDerivative(d),
        MathNode.Evaluated e => WriteEvaluated(e),
        MathNode.OneSided o => new(M("msup", Wrapped(o.Value, Level.Atom), Mo(o.FromRight ? "+" : MinusSign)), Level.Power),
        MathNode.Step s => new(M("mrow", M("mn", "1"), Parenthesized(Write(s.Argument).Element)), Level.Atom),
        MathNode.Delta d => new(M("mrow", M("mi", "δ"), Parenthesized(Write(d.Argument).Element)), Level.Atom),
        MathNode.Highlight h => WriteClass(h.Inner, h.Kind switch { HighlightKind.New => "bl-new", HighlightKind.Replaced => "bl-replaced", _ => "bl-note" }),
        MathNode.Cancel c => WriteClass(c.Inner, "bl-cancel"),
        MathNode.Limit l => WriteLimit(l),
        MathNode.Boxed b => WriteClass(b.Inner, "bl-boxed", Level.Atom),
        MathNode.AlignedChain a => WriteChain(a),
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    private static XElement WriteNumber(MathNode.Number number)
    {
        BigRational value = number.Value;
        if (value.IsInteger)
        {
            return M("mn", NumberText.Integer(value.Numerator));
        }

        return number.Style == NumberStyle.Decimal
            ? M("mn", NumberText.Decimal(value, number.Separator ?? ','))
            : M("mfrac", M("mn", NumberText.Integer(value.Numerator)), M("mn", NumberText.Integer(value.Denominator)));
    }

    private static XElement WriteSymbol(MathNode.Symbol symbol) =>
        symbol.Subscript is { } subscript ? M("msub", M("mi", symbol.Letter), Subscript(subscript)) : M("mi", symbol.Letter);

    // A subscript: runs of digits as mn, each letter as mi, a comma as mo (G₁₀, Kₚ, G with z1, H with 2,a).
    private static XElement Subscript(string subscript)
    {
        var tokens = new List<XElement>();
        int i = 0;
        while (i < subscript.Length)
        {
            if (char.IsAsciiDigit(subscript[i]))
            {
                int start = i;
                while (i < subscript.Length && char.IsAsciiDigit(subscript[i]))
                {
                    i++;
                }

                tokens.Add(M("mn", subscript[start..i]));
            }
            else
            {
                tokens.Add(subscript[i] == ',' ? Mo(",") : M("mi", subscript[i].ToString()));
                i++;
            }
        }

        return tokens is [XElement single] ? single : M("mrow", tokens);
    }

    private static Piece WriteSum(MathNode.Sum sum)
    {
        if (sum.Terms is [{ Negative: false } single])
        {
            return Write(single.Node);
        }

        var children = new List<XElement>();
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            MathNode.SumTerm term = sum.Terms[i];
            if (i > 0 || term.Negative)
            {
                children.Add(Mo(term.Negative ? MinusSign : "+"));
            }

            children.Add(Wrapped(term.Node, Level.Product));
        }

        return new(M("mrow", children), sum.Terms.Count == 1 ? Level.Negation : Level.Sum);
    }

    private static Piece WriteProduct(MathNode.Product product)
    {
        var children = new List<XElement>();
        for (int i = 0; i < product.Factors.Count; i++)
        {
            MathNode factor = product.Factors[i];
            if (i > 0)
            {
                children.Add(Mo(factor is MathNode.Number ? "·" : InvisibleTimes));
            }

            children.Add(Wrapped(factor, i == 0 ? Level.Product : Level.Power));
        }

        return new(M("mrow", children), Level.Product);
    }

    // The marks without a MathML Core element (highlight, cancel, frame) travel as a class on an mrow; the stylesheet draws them.
    private static Piece WriteClass(MathNode inner, string cssClass, Level? level = null)
    {
        Piece piece = Write(inner);
        var row = M("mrow", piece.Element);
        row.SetAttributeValue("class", cssClass);
        return new(row, level ?? piece.Level);
    }

    private static Piece WriteFunction(MathNode.Function function)
    {
        XElement name = function.Name switch
        {
            FormulaWords.InverseLaplace => M("msup", M("mi", FormulaWords.Laplace), M("mrow", Mo(MinusSign), M("mn", "1"))),
            _ => M("mi", function.Name),
        };
        if (FormulaWords.IsKnownFunction(function.Name) && function.Name is not (FormulaWords.Laplace or FormulaWords.InverseLaplace))
        {
            name.SetAttributeValue("mathvariant", "normal");
        }

        Piece argument = Write(function.Argument);
        return function.Brackets switch
        {
            FunctionBrackets.Round => new(M("mrow", name, Mo("\u2061"), Mo("("), argument.Element, Mo(")")), Level.Atom),
            FunctionBrackets.Curly => new(M("mrow", name, Mo("\u2061"), Mo("{"), argument.Element, Mo("}")), Level.Atom),
            _ => new(M("mrow", name, Mo("\u2061"), Wrapped(function.Argument, Level.Power)), Level.Product),
        };
    }

    private static Piece WriteDerivative(MathNode.Derivative derivative)
    {
        XElement subject = Wrapped(derivative.Subject, Level.Atom);
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            string marks = FormulaWords.PrimeMarks(derivative.Order) ?? $"({derivative.Order})";
            return new(M("msup", subject, Mo(marks)), Level.Atom);
        }

        XElement Dee(XElement what) => derivative.Order == 1 ? what : M("msup", what, M("mn", derivative.Order.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        return new(
            M(
                "mfrac",
                M("mrow", Dee(M("mi", "d")), subject),
                M("mrow", M("mi", "d"), Dee(M("mi", derivative.Variable)))),
            Level.Atom);
    }

    private static Piece WriteEvaluated(MathNode.Evaluated evaluated)
    {
        XElement expression = evaluated.Expression is MathNode.Row ? Write(evaluated.Expression).Element : Wrapped(evaluated.Expression, Level.Atom);
        XElement point = Write(evaluated.Point).Element;
        return evaluated.Variable is null
            ? new(M("mrow", expression, Parenthesized(point)), Level.Atom)
            : new(M("msub", M("mrow", expression, Mo("|")), M("mrow", Write(evaluated.Variable).Element, Mo("="), point)), Level.Atom);
    }

    private static Piece WriteLimit(MathNode.Limit limit) =>
        new(
            M(
                "mrow",
                M("munder", M("mo", "lim"), M("mrow", Write(limit.Variable).Element, Mo("→"), Write(limit.Target).Element)),
                limit.Expression is MathNode.Row ? Write(limit.Expression).Element : Wrapped(limit.Expression, Level.Product)),
            Level.Product);

    // A two-column table: the left sides right-aligned, then "= right side" left-aligned, so the equals signs line up.
    private static Piece WriteChain(MathNode.AlignedChain chain)
    {
        List<XElement> rows = [.. chain.Rows.Select(row => M(
            "mtr",
            M("mtd", row.Left is null ? new XElement(Namespace + "mrow") : Write(row.Left).Element),
            M("mtd", M("mrow", Mo("="), Write(row.Right).Element))))];
        var table = M("mtable", rows);
        table.SetAttributeValue("columnalign", "right left");
        return new(table, Level.Atom);
    }

    private static Piece WriteMatrix(MathNode.Matrix matrix)
    {
        // The emphasis travels as data attributes (ignored by MathML renderers, read by the Windows Forms layout).
        List<object> table = [.. matrix.Rows.Select(row => M("mtr", row.Select(cell => M("mtd", Write(cell).Element))))];
        if (matrix.EmphasisColumn is { } column)
        {
            table.Add(new XAttribute("data-emphasis-column", column));
        }

        if (matrix.EmphasisRows.Count > 0)
        {
            table.Add(new XAttribute("data-emphasis-rows", string.Join(",", matrix.EmphasisRows)));
        }

        return new(M("mrow", Mo("["), M("mtable", table), Mo("]")), Level.Atom);
    }

    // A symbol with a subscript as the base: msubsup (ωₙ²); a fraction or anything looser as the base: in parentheses.
    private static Piece WritePower(MathNode.Power power)
    {
        XElement exponent = Write(power.Exponent).Element;
        if (power.Base is MathNode.Symbol { Subscript: { } subscript } symbol)
        {
            return new(M("msubsup", M("mi", symbol.Letter), Subscript(subscript), exponent), Level.Power);
        }

        Piece basePiece = Write(power.Base);
        XElement baseElement = basePiece.Level < Level.Atom || power.Base is MathNode.Fraction || IsFractionNumber(power.Base)
            ? Parenthesized(basePiece.Element)
            : basePiece.Element;
        return new(M("msup", baseElement, exponent), Level.Power);
    }

    private static bool IsFractionNumber(MathNode node) => node is MathNode.Number { Value.IsInteger: false, Style: NumberStyle.Fraction };

    private static XElement Wrapped(MathNode node, Level needed)
    {
        Piece piece = Write(node);
        return piece.Level < needed ? Parenthesized(piece.Element) : piece.Element;
    }

    private static XElement Parenthesized(XElement inner) => M("mrow", Mo("("), inner, Mo(")"));

    private static IEnumerable<XElement> Interleave(IEnumerable<XElement> items, Func<XElement> separator)
    {
        bool first = true;
        foreach (XElement item in items)
        {
            if (!first)
            {
                yield return separator();
            }

            first = false;
            yield return item;
        }
    }

    private static XElement Mo(string text) => M("mo", text);

    private static XElement M(string name, params object[] content) => new(Namespace + name, content);
}
