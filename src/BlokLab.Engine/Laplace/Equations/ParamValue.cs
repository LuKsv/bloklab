using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A coefficient of a differential equation: a number or an expression of the parameters (constants such as A, R, L, ω),
/// kept as a <see cref="RationalFunction"/> without s and t. Helpers for the sign, the square root and the display.
/// </summary>
public static class ParamValue
{
    /// <summary>The number as a coefficient.</summary>
    public static RationalFunction Of(BigRational value) => RationalFunction.Constant(value);

    /// <summary>The value when it has no parameters, otherwise null.</summary>
    public static BigRational? AsNumber(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Variables.Count == 0 ? value.Evaluate(new Dictionary<Symbol, BigRational>()) : null;
    }

    /// <summary>True when the value has no parameters.</summary>
    public static bool IsNumber(RationalFunction value) => AsNumber(value) is not null;

    /// <summary>True when the value is written with a minus in front: a negative number, or every term of the numerator negative (−A, −R/L).</summary>
    public static bool IsNegative(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        // Judged on the form that is shown (a root defined for the task may move to the denominator).
        RationalFunction shown = Surds.ForDisplay(value);
        return !shown.IsZero && shown.Numerator.Terms.All(t => t.Coefficient.Sign < 0);
    }

    /// <summary>The value without the minus in front (see <see cref="IsNegative"/>).</summary>
    public static RationalFunction Abs(RationalFunction value) => IsNegative(value) ? -value : value;

    /// <summary>True for the constant 1.</summary>
    public static bool IsOne(RationalFunction value) => value == RationalFunction.One;

    /// <summary>The square root when the value is a square of a rational function made of single terms (4, ω², 9a²/4), otherwise null.</summary>
    public static RationalFunction? SquareRoot(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.IsZero)
        {
            return RationalFunction.Zero;
        }

        Polynomial? top = SquareRoot(value.Numerator);
        Polynomial? bottom = SquareRoot(value.Denominator);
        return top is null || bottom is null ? null : new RationalFunction(top, bottom);
    }

    /// <summary>The value for display; a number is shown as a fraction.</summary>
    public static MathNode Node(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return AsNumber(value) is { } number ? new MathNode.Number(number) : DisplayBuilder.FromRational(Surds.ForDisplay(value));
    }

    /// <summary>The value with its sign, standing alone: <c>−1/2</c>, <c>A</c>, <c>−E/R</c>.</summary>
    public static MathNode Signed(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return AsNumber(value) is { } number ? MathNode.FromNumber(number) : DisplayBuilder.FromRational(Surds.ForDisplay(value));
    }

    /// <summary>
    /// <paramref name="magnitude"/> · <paramref name="factor"/> as on paper: the factor alone for 1, a sum of parameters in
    /// parentheses (<c>(A + B)e^(−t)</c>), a fraction of parameters before the factor (<c>A/R · t</c>).
    /// </summary>
    public static MathNode Times(RationalFunction magnitude, MathNode factor)
    {
        ArgumentNullException.ThrowIfNull(magnitude);
        ArgumentNullException.ThrowIfNull(factor);
        if (IsOne(magnitude))
        {
            return factor;
        }

        return MathNode.ProductOf(Factor(magnitude), factor is MathNode.Sum ? new MathNode.Group(factor) : factor);
    }

    /// <summary>The value as a factor of a product: a sum in parentheses.</summary>
    public static MathNode Factor(RationalFunction value)
    {
        MathNode node = Node(value);
        return node is MathNode.Sum ? new MathNode.Group(node) : node;
    }

    /// <summary>The value as a part of a sum: the sign and the magnitude.</summary>
    public static MathNode.SumTerm Term(RationalFunction value, MathNode factor) =>
        new(IsNegative(value), Times(Abs(value), factor));

    /// <summary>
    /// The denominator shared by every nonzero value when there are at least two of them and it is a sum of parameters
    /// (<c>a² + ω²</c>), as a value to take out before a parenthesis; otherwise null.
    /// </summary>
    public static RationalFunction? SharedDenominator(IEnumerable<RationalFunction> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        List<RationalFunction> nonzero = [.. values.Where(v => !v.IsZero)];
        if (nonzero.Count < 2)
        {
            return null;
        }

        Polynomial bottom = nonzero[0].Denominator;
        if (bottom.Terms.Count < 2 || nonzero.Any(v => v.Denominator != bottom || Surds.ForDisplay(v) != v))
        {
            return null;
        }

        return new RationalFunction(bottom, Polynomial.One);
    }

    /// <summary>The names of the parameters in the value.</summary>
    public static IEnumerable<string> Names(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Variables.Select(v => v.Name);
    }

    // √(c·x₁^(2k₁)…) for a single term with a square coefficient and even powers.
    private static Polynomial? SquareRoot(Polynomial polynomial)
    {
        if (polynomial.Terms is not [(Monomial monomial, BigRational coefficient)] || coefficient.Sign < 0)
        {
            return null;
        }

        if (Sqrt(coefficient.Numerator) is not { } top || Sqrt(coefficient.Denominator) is not { } bottom || monomial.Factors.Any(f => f.Exponent % 2 != 0))
        {
            return null;
        }

        Monomial root = Monomial.FromFactors(monomial.Factors.Select(f => (f.Symbol, f.Exponent / 2)));
        return Polynomial.FromTerms([(root, new BigRational(top, bottom))]);
    }

    private static BigInteger? Sqrt(BigInteger value)
    {
        if (value.Sign < 0)
        {
            return null;
        }

        if (value < 2)
        {
            return value;
        }

        // Newton's method on integers: from above down to ⌊√value⌋.
        BigInteger x = value;
        BigInteger y = (x + 1) / 2;
        while (y < x)
        {
            x = y;
            y = (x + (value / x)) / 2;
        }

        return x * x == value ? x : null;
    }
}
