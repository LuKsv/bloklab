using System.Text;

namespace BlokLab.Algebra.Display;

/// <summary>
/// Compact one-line form of a <see cref="MathNode"/> with Unicode characters, as on the blackboard:
/// <c>G₁G₂/(1 + G₁G₂H₁)</c>, <c>s² + 2s + 4</c>, <c>−H₁/(1 + G₁G₂H₁)</c>, <c>Kₚ</c>, <c>0,5s</c>.
/// Products without a sign (<c>·</c> only before a number or after a fallback subscript), the minus sign <c>−</c>,
/// subscripts and integer exponents as Unicode sub- and superscripts; a subscript with a character that has no
/// subscript form falls back to <c>_</c> (<c>G_z1</c>), any other exponent to <c>^</c> (<c>s^(1/2)</c>).
/// Decimal numbers use the decimal comma.
/// </summary>
public static class UnicodeFormatter
{
    private const char MinusSign = '−';
    private const string Superscripts = "⁰¹²³⁴⁵⁶⁷⁸⁹";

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
    private enum Level
    {
        Loose,          // equation, row, text
        Sum,            // a + b
        Negation,       // −a
        Multiplicative, // ab, a/b, 3/4
        Power,          // a²
        Atom,           // 2, 0,5, G₁, (…)
    }

    // A formatted piece; Open marks text ending in a fallback subscript (G_z1), which must not touch what follows.
    private readonly record struct Piece(string Text, Level Level, bool Open = false);

    /// <summary>The Unicode text of <paramref name="node"/>.</summary>
    public static string Format(MathNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Write(node).Text;
    }

    private static Piece Write(MathNode node) => node switch
    {
        MathNode.Number n => WriteNumber(n),
        MathNode.Symbol s => WriteSymbol(s),
        MathNode.Sum sum => WriteSum(sum),
        MathNode.Product p => WriteProduct(p),
        MathNode.Fraction f => new($"{Wrapped(f.Numerator, Level.Multiplicative).Text}/{Wrapped(f.Denominator, Level.Power).Text}", Level.Multiplicative),
        MathNode.Power p => WritePower(p),
        MathNode.Group g => new($"({Write(g.Inner).Text})", Level.Atom),
        MathNode.Equation e => new(string.Join(" = ", e.Sides.Select(side => Write(side).Text)), Level.Loose),
        MathNode.Text t => new(t.Value, Level.Loose),
        MathNode.Row r => new(string.Join(" ", r.Items.Select(item => Write(item).Text)), Level.Loose),
        MathNode.Matrix m => WriteMatrix(m),
        MathNode.Root r => WriteRoot(r),
        MathNode.Function f => WriteFunction(f),
        MathNode.Derivative d => WriteDerivative(d),
        MathNode.Evaluated e => WriteEvaluated(e),
        MathNode.OneSided o => new($"{Wrapped(o.Value, Level.Atom).Text}{(o.FromRight ? "⁺" : "⁻")}", Level.Atom),
        MathNode.Step s => new($"1({Write(s.Argument).Text})", Level.Atom),
        MathNode.Delta d => new($"δ({Write(d.Argument).Text})", Level.Atom),
        MathNode.Highlight h => Write(h.Inner),
        MathNode.Cancel c => WriteCancel(c),
        MathNode.Limit l => new($"lim({Write(l.Variable).Text}→{Write(l.Target).Text}) {(l.Expression is MathNode.Row ? Write(l.Expression) : Wrapped(l.Expression, Level.Multiplicative)).Text}", Level.Multiplicative),
        MathNode.Boxed b => new($"⟦{Write(b.Inner).Text}⟧", Level.Atom),
        MathNode.AlignedChain a => new(string.Join("\n", a.Rows.Select(row => $"{(row.Left is null ? "" : Write(row.Left).Text).PadRight(ChainWidth(a))} = {Write(row.Right).Text}")), Level.Loose),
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
            ? new(NumberText.Decimal(value, number.Separator ?? ','), Level.Atom)
            : new($"{NumberText.Integer(value.Numerator)}/{NumberText.Integer(value.Denominator)}", Level.Multiplicative);
    }

    private static Piece WriteSymbol(MathNode.Symbol symbol)
    {
        if (symbol.Subscript is not { } subscript)
        {
            return new(symbol.Letter, Level.Atom);
        }

        if (subscript.All(Subscripts.ContainsKey))
        {
            return new(symbol.Letter + string.Concat(subscript.Select(c => Subscripts[c])), Level.Atom);
        }

        return new($"{symbol.Letter}_{subscript}", Level.Atom, Open: true);
    }

    private static Piece WriteSum(MathNode.Sum sum)
    {
        if (sum.Terms is [{ Negative: false } single])
        {
            return Write(single.Node);
        }

        var text = new StringBuilder();
        bool open = false;
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            MathNode.SumTerm term = sum.Terms[i];
            text.Append((i, term.Negative) switch
            {
                (0, false) => "",
                (0, true) => MinusSign.ToString(),
                (_, false) => " + ",
                (_, true) => $" {MinusSign} ",
            });
            Piece piece = Wrapped(term.Node, Level.Multiplicative);
            text.Append(piece.Text);
            open = piece.Open;
        }

        return new(text.ToString(), sum.Terms.Count == 1 ? Level.Negation : Level.Sum, open);
    }

    // Factors side by side; a fraction number (3/4) and a fraction followed by other factors always in parentheses, so that 3/4s is never read as 3/(4s).
    private static Piece WriteProduct(MathNode.Product product)
    {
        var text = new StringBuilder();
        Piece previous = default;
        for (int i = 0; i < product.Factors.Count; i++)
        {
            MathNode factor = product.Factors[i];
            Piece piece = factor is MathNode.Number { Value.IsInteger: false, Style: NumberStyle.Fraction }
                ? new($"({Write(factor).Text})", Level.Atom)
                : Wrapped(factor, i == 0 && !(factor is MathNode.Fraction && product.Factors.Count > 1) ? Level.Multiplicative : Level.Power);
            if (i > 0 && (previous.Open || (piece.Text.Length > 0 && char.IsAsciiDigit(piece.Text[0]))))
            {
                text.Append('·');
            }

            text.Append(piece.Text);
            previous = piece;
        }

        return new(text.ToString(), Level.Multiplicative, previous.Open);
    }

    // √x, √(x + 1), ³√x; a root is a power-level piece, so it is bracketed as a base: (√2)².
    private static Piece WriteRoot(MathNode.Root root)
    {
        Piece radicand = Wrapped(root.Radicand, Level.Atom);
        string index = root.Index switch
        {
            null => "",
            MathNode.Number { Value.IsInteger: true } n => Superscript(NumberText.Integer(n.Value.Numerator)),
            _ => $"({Write(root.Index).Text})",
        };
        return new($"{index}√{radicand.Text}", Level.Power);
    }

    private static Piece WriteFunction(MathNode.Function function)
    {
        string name = function.Name;
        return function.Brackets switch
        {
            FunctionBrackets.Round => new($"{name}({Write(function.Argument).Text})", Level.Atom),
            FunctionBrackets.Curly => new($"{name}{{{Write(function.Argument).Text}}}", Level.Atom),
            _ => new($"{name} {Wrapped(function.Argument, Level.Power).Text}", Level.Multiplicative),
        };
    }

    private static Piece WriteDerivative(MathNode.Derivative derivative)
    {
        Piece subject = Wrapped(derivative.Subject, Level.Atom);
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            string marks = FormulaWords.PrimeMarks(derivative.Order) ?? $"⁽{Superscript(derivative.Order.ToString(System.Globalization.CultureInfo.InvariantCulture))}⁾";
            return new(subject.Text + marks, Level.Atom);
        }

        string order = derivative.Order == 1 ? "" : Superscript(derivative.Order.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return new($"d{order}{subject.Text}/d{derivative.Variable}{order}", Level.Multiplicative);
    }

    // x(0⁺); with a variable: F(s)|ₛ₌₋₂ when every character has a subscript form, otherwise F(s)|_(s=−2).
    private static Piece WriteEvaluated(MathNode.Evaluated evaluated)
    {
        string expression = (evaluated.Expression is MathNode.Row ? Write(evaluated.Expression) : Wrapped(evaluated.Expression, Level.Atom)).Text;
        string point = Write(evaluated.Point).Text;
        if (evaluated.Variable is null)
        {
            return new($"{expression}({point})", Level.Atom);
        }

        string below = $"{Write(evaluated.Variable).Text}={point}".Replace(MinusSign, '-');
        string? subscript = TrySubscript(below);
        return new(subscript is null ? $"{expression}|_({below.Replace('-', MinusSign)})" : $"{expression}|{subscript}", Level.Atom);
    }

    private static string? TrySubscript(string text)
    {
        StringBuilder result = new();
        foreach (char c in text)
        {
            if (c == '=')
            {
                result.Append('₌');
            }
            else if (c == '-')
            {
                result.Append('₋');
            }
            else if (Subscripts.TryGetValue(c, out char sub))
            {
                result.Append(sub);
            }
            else
            {
                return null;
            }
        }

        return result.ToString();
    }

    // Every visible character followed by the combining long solidus: a crossed-out factor.
    private static Piece WriteCancel(MathNode.Cancel cancel)
    {
        Piece inner = Write(cancel.Inner);
        StringBuilder text = new();
        foreach (char c in inner.Text)
        {
            text.Append(c);
            if (!char.IsWhiteSpace(c))
            {
                text.Append('\u0338');
            }
        }

        return inner with { Text = text.ToString() };
    }

    private static int ChainWidth(MathNode.AlignedChain chain) => chain.Rows[0].Left is null ? 0 : Write(chain.Rows[0].Left!).Text.Length;

    private static Piece WriteMatrix(MathNode.Matrix matrix)
    {
        string[][] cells = matrix.Rows.Select(row => row.Select(cell => Write(cell).Text).ToArray()).ToArray();
        int[] widths = Enumerable.Range(0, matrix.ColumnCount)
            .Select(column => cells.Max(row => row[column].Length))
            .ToArray();
        string[] rows = cells.Select((row, rowIndex) =>
        {
            string left = matrix.Rows.Count == 1 || rowIndex == 0 ? "⎡" : rowIndex == matrix.Rows.Count - 1 ? "⎣" : "⎢";
            string right = matrix.Rows.Count == 1 || rowIndex == 0 ? "⎤" : rowIndex == matrix.Rows.Count - 1 ? "⎦" : "⎥";
            string values = string.Join("  ", row.Select((cell, column) => cell.PadRight(widths[column]))).TrimEnd();
            return left + values + right;
        }).ToArray();
        return new(string.Join("\n", rows), Level.Atom);
    }

    private static Piece WritePower(MathNode.Power power)
    {
        Piece basePiece = Wrapped(power.Base, Level.Atom);
        string baseText = basePiece.Open ? $"({basePiece.Text})" : basePiece.Text;
        return power.Exponent switch
        {
            MathNode.Number { Value.IsInteger: true } n => new(baseText + Superscript(NumberText.Integer(n.Value.Numerator)), Level.Power),
            MathNode.Sum { Terms: [{ Negative: true, Node: MathNode.Number { Value.IsInteger: true } n }] } =>
                new(baseText + "⁻" + Superscript(NumberText.Integer(n.Value.Numerator)), Level.Power),
            _ => new($"{baseText}^({Write(power.Exponent).Text})", Level.Power),
        };
    }

    private static string Superscript(string digits) => string.Concat(digits.Select(d => Superscripts[d - '0']));

    // The piece of node, in parentheses when it binds weaker than its place needs.
    private static Piece Wrapped(MathNode node, Level needed)
    {
        Piece piece = Write(node);
        return piece.Level < needed ? new($"({piece.Text})", Level.Atom) : piece;
    }
}
