using AlgebraSymbol = BlokLab.Algebra.Symbol;

namespace BlokLab.Algebra.Parsing;

/// <summary>
/// Expression tree of a formula typed by the user (e.g. <c>K/(T*s+1)</c>), kept as written so that it can be shown
/// as typed and evaluated exactly with <see cref="ToRationalFunction"/>. Nodes are immutable records.
/// </summary>
public abstract record Expr
{
    // Only the nested records derive from Expr.
    private Expr()
    {
    }

    /// <summary>Index of the first character of this expression in the source text (0-based).</summary>
    public int Position { get; init; }

    /// <summary>The exact value as a rational function of the symbols.</summary>
    /// <exception cref="DivideByZeroException">A division by zero (also <c>0^−1</c>).</exception>
    public RationalFunction ToRationalFunction() => this switch
    {
        Number n => RationalFunction.Constant(n.Value),
        Symbol s => RationalFunction.Of(s.Value),
        Add a => a.Left.ToRationalFunction() + a.Right.ToRationalFunction(),
        Sub d => d.Left.ToRationalFunction() - d.Right.ToRationalFunction(),
        Mul m => m.Left.ToRationalFunction() * m.Right.ToRationalFunction(),
        Div q => q.Left.ToRationalFunction() / q.Right.ToRationalFunction(),
        Neg n => -n.Operand.ToRationalFunction(),
        Pow p => p.Base.ToRationalFunction().Pow(p.Exponent),
        _ => throw new InvalidOperationException($"Unknown expression node {GetType().Name}."),
    };

    /// <summary>The distinct symbols of the expression, in <see cref="SymbolOrder"/>.</summary>
    public IReadOnlyList<AlgebraSymbol> Symbols()
    {
        var symbols = new HashSet<AlgebraSymbol>();
        Collect(this, symbols);
        return [.. symbols.Order(SymbolOrder.Comparer)];

        static void Collect(Expr expr, HashSet<AlgebraSymbol> symbols)
        {
            switch (expr)
            {
                case Symbol s:
                    symbols.Add(s.Value);
                    break;
                case Binary b:
                    Collect(b.Left, symbols);
                    Collect(b.Right, symbols);
                    break;
                case Neg n:
                    Collect(n.Operand, symbols);
                    break;
                case Pow p:
                    Collect(p.Base, symbols);
                    break;
            }
        }
    }

    /// <summary>A number such as <c>2</c>, <c>0,5</c> or <c>3/4</c> (exact).</summary>
    public sealed record Number(BigRational Value) : Expr;

    /// <summary>A symbol such as <c>G1</c>, <c>K_p</c> or <c>s</c>.</summary>
    public sealed record Symbol(AlgebraSymbol Value) : Expr;

    /// <summary>A node with two operands.</summary>
    public abstract record Binary : Expr
    {
        private protected Binary(Expr left, Expr right)
        {
            ArgumentNullException.ThrowIfNull(left);
            ArgumentNullException.ThrowIfNull(right);
            Left = left;
            Right = right;
        }

        /// <summary>The left operand.</summary>
        public Expr Left { get; init; }

        /// <summary>The right operand.</summary>
        public Expr Right { get; init; }
    }

    /// <summary><c>Left + Right</c>.</summary>
    public sealed record Add(Expr Left, Expr Right) : Binary(Left, Right);

    /// <summary><c>Left − Right</c>.</summary>
    public sealed record Sub(Expr Left, Expr Right) : Binary(Left, Right);

    /// <summary>
    /// <c>Left · Right</c>. <paramref name="Implicit"/> marks a product written without a sign, such as <c>2s</c> or
    /// <c>G1G2</c>, so that it can be shown as typed.
    /// </summary>
    public sealed record Mul(Expr Left, Expr Right, bool Implicit = false) : Binary(Left, Right);

    /// <summary><c>Left / Right</c>.</summary>
    public sealed record Div(Expr Left, Expr Right) : Binary(Left, Right);

    /// <summary><c>−Operand</c>.</summary>
    public sealed record Neg(Expr Operand) : Expr;

    /// <summary><c>Base^Exponent</c> with an integer exponent (negative allowed).</summary>
    public sealed record Pow(Expr Base, int Exponent) : Expr;
}
