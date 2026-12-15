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
