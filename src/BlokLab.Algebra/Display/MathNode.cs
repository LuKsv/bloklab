using System.Numerics;
using AlgebraSymbol = BlokLab.Algebra.Symbol;

namespace BlokLab.Algebra.Display;

/// <summary>
/// Display tree of a formula: what is shown, independent of the output format (text, Unicode, LaTeX, MathML).
/// Built by <c>DisplayBuilder</c> according to docs/MATH.md §7; immutable records with structural equality.
/// Signs live only in <see cref="Sum"/> terms, so numbers are never negative.
/// </summary>
public abstract record MathNode
{
    // Only the nested records derive from MathNode.
    private MathNode()
    {
    }

    /// <summary>A non-negative number; <paramref name="Style"/> says whether it is shown as a fraction or a decimal.</summary>
    public sealed record Number(BigRational Value, NumberStyle Style = NumberStyle.Fraction, char? Separator = null) : MathNode
    {
        /// <summary>The value (never negative).</summary>
        public BigRational Value { get; init; } = Value.Sign >= 0
            ? Value
            : throw new ArgumentOutOfRangeException(nameof(Value), "Display numbers are non-negative; put the sign in a Sum term.");

        /// <summary>The style; <see cref="NumberStyle.Decimal"/> only for values with a finite decimal expansion.</summary>
        public NumberStyle Style { get; init; } = Style != NumberStyle.Decimal || HasFiniteDecimal(Value)
            ? Style
            : throw new ArgumentException($"{Value} has no finite decimal expansion.", nameof(Style));

        /// <summary>The decimal separator forced for this number, or null for the formatter's own (comma; dot in plain text).</summary>
        public char? Separator { get; init; } = Separator;
    }

    /// <summary>A symbol: a letter with an optional subscript, e.g. G with 1, K with p, ω with n.</summary>
    public sealed record Symbol(string Letter, string? Subscript = null) : MathNode
    {
        /// <summary>The letter (Latin or Greek).</summary>
        public string Letter { get; init; } = !string.IsNullOrEmpty(Letter) ? Letter : throw new ArgumentException("A symbol needs a letter.", nameof(Letter));

        /// <summary>The subscript, or null.</summary>
        public string? Subscript { get; init; } = Subscript is null || Subscript.Length > 0 ? Subscript : throw new ArgumentException("An empty subscript; use null.", nameof(Subscript));
    }

    /// <summary>A sum of signed terms, e.g. <c>1 − G1H1 + G2</c>; a single negative term is a negated node (<c>−x</c>).</summary>
    public sealed record Sum(ValueList<SumTerm> Terms) : MathNode
    {
        /// <summary>The terms in display order (at least one).</summary>
        public ValueList<SumTerm> Terms { get; init; } = Terms is { Count: > 0 } ? Terms : throw new ArgumentException("A sum needs at least one term.", nameof(Terms));
    }

    /// <summary>One term of a <see cref="Sum"/>: a node and whether it is subtracted.</summary>
    public sealed record SumTerm(bool Negative, MathNode Node)
    {
        /// <summary>The term without its sign.</summary>
        public MathNode Node { get; init; } = Node ?? throw new ArgumentNullException(nameof(Node));
    }

    /// <summary>A product, e.g. <c>G1G2H1</c> or <c>(T1 + T2)s</c>; formatters decide where a multiplication sign is needed.</summary>
    public sealed record Product(ValueList<MathNode> Factors) : MathNode
    {
        /// <summary>The factors in display order (at least two).</summary>
        public ValueList<MathNode> Factors { get; init; } = Factors is { Count: >= 2 } ? Factors : throw new ArgumentException("A product needs at least two factors.", nameof(Factors));
    }

    /// <summary>A fraction bar: <c>Numerator / Denominator</c>.</summary>
    public sealed record Fraction(MathNode Numerator, MathNode Denominator) : MathNode
    {
        /// <summary>Above the bar.</summary>
        public MathNode Numerator { get; init; } = Numerator ?? throw new ArgumentNullException(nameof(Numerator));

        /// <summary>Below the bar.</summary>
        public MathNode Denominator { get; init; } = Denominator ?? throw new ArgumentNullException(nameof(Denominator));
    }

    /// <summary>A power <c>Base^Exponent</c> (exponent shown raised).</summary>
    public sealed record Power(MathNode Base, MathNode Exponent) : MathNode
    {
        /// <summary>The base.</summary>
        public MathNode Base { get; init; } = Base ?? throw new ArgumentNullException(nameof(Base));

        /// <summary>The exponent.</summary>
        public MathNode Exponent { get; init; } = Exponent ?? throw new ArgumentNullException(nameof(Exponent));
    }

    /// <summary>Parentheses around a node.</summary>
    public sealed record Group(MathNode Inner) : MathNode
    {
        /// <summary>The node inside the parentheses.</summary>
        public MathNode Inner { get; init; } = Inner ?? throw new ArgumentNullException(nameof(Inner));
    }

    /// <summary>A non-empty rectangular matrix of display nodes, optionally with one emphasised column and some emphasised rows (a tint behind them).</summary>
    public sealed record Matrix(ValueList<ValueList<MathNode>> Rows, int? EmphasisColumn = null, ValueList<int>? EmphasisRows = null) : MathNode
    {
        /// <summary>Rows with equal, non-zero column counts.</summary>
        public ValueList<ValueList<MathNode>> Rows { get; init; } = ValidateRows(Rows);

        /// <summary>The index of the column drawn with a tint behind it, or null.</summary>
        public int? EmphasisColumn { get; init; } = EmphasisColumn;

        /// <summary>The indexes of the rows drawn with a stronger tint behind them (never null).</summary>
        public ValueList<int> EmphasisRows { get; init; } = EmphasisRows ?? ValueList<int>.Empty;

        /// <summary>Number of columns in each row.</summary>
        public int ColumnCount => Rows[0].Count;

        private static ValueList<ValueList<MathNode>> ValidateRows(ValueList<ValueList<MathNode>> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            if (rows.Count == 0 || rows[0] is null || rows[0].Count == 0)
            {
                throw new ArgumentException("A matrix must have at least one row and one column.", nameof(rows));
            }

            int columnCount = rows[0].Count;
            if (rows.Any(row => row is null || row.Count != columnCount || row.Any(node => node is null)))
            {
                throw new ArgumentException("Every matrix row must have the same number of non-empty cells.", nameof(rows));
            }

            return rows;
        }
    }

    /// <summary>A chain of equalities <c>a = b = c</c>.</summary>
    public sealed record Equation(ValueList<MathNode> Sides) : MathNode
    {
        /// <summary>The sides (at least two).</summary>
        public ValueList<MathNode> Sides { get; init; } = Sides is { Count: >= 2 } ? Sides : throw new ArgumentException("An equation needs at least two sides.", nameof(Sides));
    }

    /// <summary>Plain text inside a formula, e.g. a word in an explanation.</summary>
    public sealed record Text(string Value) : MathNode
    {
        /// <summary>The text.</summary>
        public string Value { get; init; } = Value ?? throw new ArgumentNullException(nameof(Value));
    }

    /// <summary>Nodes shown one after another without an operator (e.g. a name followed by a formula).</summary>
    public sealed record Row(ValueList<MathNode> Items) : MathNode
    {
        /// <summary>The items, left to right.</summary>
        public ValueList<MathNode> Items { get; init; } = Items ?? throw new ArgumentNullException(nameof(Items));
    }

    /// <summary>A root √Radicand, or the root of a degree (<c>∛x</c>) when <paramref name="Index"/> is given; the bar covers the whole radicand.</summary>
    public sealed record Root(MathNode Radicand, MathNode? Index = null) : MathNode
    {
        /// <summary>Under the root sign.</summary>
        public MathNode Radicand { get; init; } = Radicand ?? throw new ArgumentNullException(nameof(Radicand));

        /// <summary>The degree of the root, or null for a square root.</summary>
        public MathNode? Index { get; init; } = Index;
    }

    /// <summary>
    /// A named function applied to an argument: <c>sin(3t)</c>, <c>cosh t</c>, <c>ℒ{f(t)}</c>, <c>ℒ⁻¹{F(s)}</c>.
    /// <paramref name="Name"/> is <c>sin</c>, <c>cos</c>, <c>sinh</c>, <c>cosh</c>, <c>exp</c>, <c>ℒ</c> or <c>ℒ⁻¹</c> (any other name is written as an operator).
    /// </summary>
    public sealed record Function(string Name, MathNode Argument, FunctionBrackets Brackets = FunctionBrackets.Round) : MathNode
    {
        /// <summary>The name of the function.</summary>
        public string Name { get; init; } = !string.IsNullOrEmpty(Name) ? Name : throw new ArgumentException("A function needs a name.", nameof(Name));

        /// <summary>The argument.</summary>
        public MathNode Argument { get; init; } = Argument ?? throw new ArgumentNullException(nameof(Argument));
    }

    /// <summary>
    /// The derivative of <paramref name="Subject"/> with respect to <paramref name="Variable"/> of the given order:
    /// primes <c>x′</c>, <c>x″</c>, <c>x‴</c> or the Leibniz fraction <c>dx/dt</c>, <c>d²x/dt²</c>.
    /// </summary>
    public sealed record Derivative(MathNode Subject, int Order = 1, DerivativeNotation Notation = DerivativeNotation.Prime, string Variable = "t") : MathNode
    {
        /// <summary>What is differentiated (usually a symbol).</summary>
        public MathNode Subject { get; init; } = Subject ?? throw new ArgumentNullException(nameof(Subject));

        /// <summary>The order, at least 1.</summary>
        public int Order { get; init; } = Order >= 1 ? Order : throw new ArgumentOutOfRangeException(nameof(Order), "The order of a derivative is at least 1.");

        /// <summary>The variable of the differentiation (<c>t</c>).</summary>
        public string Variable { get; init; } = !string.IsNullOrEmpty(Variable) ? Variable : throw new ArgumentException("A derivative needs a variable.", nameof(Variable));
    }

    /// <summary>
    /// An expression taken at a point: <c>x(0⁺)</c>, <c>x′(0⁺)</c> (when <paramref name="Variable"/> is null: the point in parentheses after the expression)
    /// or <c>F(s)|ₛ₌₋₂</c> (when <paramref name="Variable"/> is given: a bar with <c>variable = point</c> below).
    /// </summary>
    public sealed record Evaluated(MathNode Expression, MathNode Point, MathNode? Variable = null) : MathNode
    {
        /// <summary>The expression.</summary>
        public MathNode Expression { get; init; } = Expression ?? throw new ArgumentNullException(nameof(Expression));

        /// <summary>The point.</summary>
        public MathNode Point { get; init; } = Point ?? throw new ArgumentNullException(nameof(Point));
    }

    /// <summary>A one-sided value <c>0⁺</c> or <c>0⁻</c>: the limit from the right or from the left.</summary>
    public sealed record OneSided(MathNode Value, bool FromRight = true) : MathNode
    {
        /// <summary>The value.</summary>
        public MathNode Value { get; init; } = Value ?? throw new ArgumentNullException(nameof(Value));
    }

    /// <summary>The unit step <c>1(t)</c>, or shifted <c>1(t − τ)</c> (the argument is what stands in the parentheses).</summary>
    public sealed record Step(MathNode Argument) : MathNode
    {
        /// <summary>The argument of the step.</summary>
        public MathNode Argument { get; init; } = Argument ?? throw new ArgumentNullException(nameof(Argument));
    }

    /// <summary>The Dirac impulse <c>δ(t)</c> (the argument is what stands in the parentheses).</summary>
    public sealed record Delta(MathNode Argument) : MathNode
    {
        /// <summary>The argument of the impulse.</summary>
        public MathNode Argument { get; init; } = Argument ?? throw new ArgumentNullException(nameof(Argument));
    }

    /// <summary>A fragment of a formula with a mark: new, replaced or to be noted. Plain-text formats show it unchanged.</summary>
    public sealed record Highlight(MathNode Inner, HighlightKind Kind) : MathNode
    {
        /// <summary>The marked fragment.</summary>
        public MathNode Inner { get; init; } = Inner ?? throw new ArgumentNullException(nameof(Inner));
    }

    /// <summary>A cancelled (crossed-out) factor, as in the solutions on the blackboard.</summary>
    public sealed record Cancel(MathNode Inner) : MathNode
    {
        /// <summary>The crossed-out fragment.</summary>
        public MathNode Inner { get; init; } = Inner ?? throw new ArgumentNullException(nameof(Inner));
    }

    /// <summary>A limit <c>lim</c> of <paramref name="Expression"/> as <paramref name="Variable"/> → <paramref name="Target"/>, written below the word lim.</summary>
    public sealed record Limit(MathNode Expression, MathNode Variable, MathNode Target) : MathNode
    {
        /// <summary>The expression under the limit.</summary>
        public MathNode Expression { get; init; } = Expression ?? throw new ArgumentNullException(nameof(Expression));

        /// <summary>The variable that tends to the target.</summary>
        public MathNode Variable { get; init; } = Variable ?? throw new ArgumentNullException(nameof(Variable));

        /// <summary>Where the variable tends to.</summary>
        public MathNode Target { get; init; } = Target ?? throw new ArgumentNullException(nameof(Target));
    }

    /// <summary>A result in a frame.</summary>
    public sealed record Boxed(MathNode Inner) : MathNode
    {
        /// <summary>The framed formula.</summary>
        public MathNode Inner { get; init; } = Inner ?? throw new ArgumentNullException(nameof(Inner));
    }

    /// <summary>
    /// A chain of equalities written one under another with the equals signs in one column:
    /// <c>y = a</c>, <c>  = b</c>, <c>  = c</c>. Only the first row has a left side.
    /// </summary>
    public sealed record AlignedChain(ValueList<AlignedRow> Rows) : MathNode
    {
        /// <summary>The rows (at least one); only the first may have a left side.</summary>
        public ValueList<AlignedRow> Rows { get; init; } = ValidateChain(Rows);

        private static ValueList<AlignedRow> ValidateChain(ValueList<AlignedRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            if (rows.Count == 0)
            {
                throw new ArgumentException("A chain needs at least one row.", nameof(rows));
            }

            return rows.Skip(1).Any(row => row.Left is not null)
                ? throw new ArgumentException("Only the first row of a chain has a left side.", nameof(rows))
                : rows;
        }
    }

    /// <summary>One row of an <see cref="AlignedChain"/>: an optional left side, then <c>=</c> and the right side.</summary>
    public sealed record AlignedRow(MathNode? Left, MathNode Right)
    {
        /// <summary>What stands before the equals sign (null for a continuation row).</summary>
        public MathNode? Left { get; init; } = Left;

        /// <summary>What stands after the equals sign.</summary>
        public MathNode Right { get; init; } = Right ?? throw new ArgumentNullException(nameof(Right));
    }

    // Building helpers

    /// <summary>The number <paramref name="value"/>; a negative value becomes <c>−|value|</c> (a one-term <see cref="Sum"/>).</summary>
    public static MathNode FromNumber(BigRational value, NumberStyle style = NumberStyle.Fraction) =>
        value.Sign < 0 ? Negate(new Number(value.Abs(), style)) : new Number(value, style);

    /// <summary>
    /// The symbol as displayed: the number and the subscript of the name together form the subscript
    /// (<c>G1</c> → G₁, <c>K_p</c> → Kₚ, <c>G_z1</c> → G with z1, <c>H2_a</c> → H with 2,a).
    /// </summary>
    public static Symbol FromSymbol(AlgebraSymbol symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        string? number = symbol.Number?.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string? subscript = (number, symbol.Subscript) switch
        {
            (null, null) => null,
            (not null, null) => number,
            (null, not null) => symbol.Subscript,
            _ => $"{number},{symbol.Subscript}",
        };
        return new Symbol(symbol.Letter.ToString(), subscript);
    }

    /// <summary><c>−node</c>.</summary>
    public static Sum Negate(MathNode node) => new(new ValueList<SumTerm>([new SumTerm(true, node)]));

    /// <summary>A sum of the given signed terms.</summary>
    public static Sum SumOf(params IEnumerable<SumTerm> terms) => new(new ValueList<SumTerm>(terms));

    /// <summary>A product of the given factors.</summary>
    public static Product ProductOf(params IEnumerable<MathNode> factors) => new(new ValueList<MathNode>(factors));

    /// <summary>An equation <c>a = b = …</c>.</summary>
    public static Equation EquationOf(params IEnumerable<MathNode> sides) => new(new ValueList<MathNode>(sides));

    /// <summary>A row of nodes.</summary>
    public static Row RowOf(params IEnumerable<MathNode> items) => new(new ValueList<MathNode>(items));

    /// <summary>A term added with <c>+</c>.</summary>
    public static SumTerm Plus(MathNode node) => new(false, node);

    /// <summary>A term subtracted with <c>−</c>.</summary>
    public static SumTerm Minus(MathNode node) => new(true, node);

    // A rational number has a finite decimal expansion when its denominator has no prime factors other than 2 and 5.
    internal static bool HasFiniteDecimal(BigRational value)
    {
        BigInteger denominator = value.Denominator;
        foreach (int prime in (ReadOnlySpan<int>)[2, 5])
        {
            while (denominator % prime == 0)
            {
                denominator /= prime;
            }
        }

        return denominator.IsOne;
    }
}
