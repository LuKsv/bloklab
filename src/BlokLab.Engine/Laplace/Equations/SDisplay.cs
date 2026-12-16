using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Pieces of formulas in s written as in the solutions of the classes: <c>s − p</c>, <c>sᵏ</c>, polynomials, factored denominators.</summary>
public static class SDisplay
{
    /// <summary>The variable s.</summary>
    public static MathNode S { get; } = new MathNode.Symbol("s");

    /// <summary>sᵏ (1 for k = 0).</summary>
    public static MathNode PowerOfS(int k) => k switch
    {
        0 => new MathNode.Number(BigRational.One),
        1 => S,
        _ => new MathNode.Power(S, new MathNode.Number(k)),
    };

    /// <summary><c>s − p</c> (just <c>s</c> for p = 0).</summary>
    public static MathNode Linear(BigRational pole) =>
        pole.IsZero ? S : MathNode.SumOf(MathNode.Plus(S), new MathNode.SumTerm(pole.Sign > 0, new MathNode.Number(pole.Abs())));

    /// <summary><c>(s − p)ᵏ</c> with parentheses where needed.</summary>
    public static MathNode LinearPower(BigRational pole, int power)
    {
        MathNode linear = Linear(pole);
        if (power == 1)
        {
            return linear;
        }

        return new MathNode.Power(pole.IsZero ? linear : new MathNode.Group(linear), new MathNode.Number(power));
    }

    /// <summary>A polynomial in s, decreasing powers.</summary>
    public static MathNode Polynomial(UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));
    }

    /// <summary>The terms of a polynomial in s for a longer sum (each with its sign; <paramref name="negate"/> flips them).</summary>
    public static IEnumerable<MathNode.SumTerm> PolynomialTerms(UnivariatePolynomial polynomial, bool negate)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        for (int i = 0; i < polynomial.Coefficients.Length; i++)
        {
            BigRational c = polynomial.Coefficients[i];
            if (c.IsZero)
            {
                continue;
            }

            int power = polynomial.Degree - i;
            MathNode node = power == 0
                ? new MathNode.Number(c.Abs())
                : c.Abs() == BigRational.One ? PowerOfS(power) : MathNode.ProductOf(new MathNode.Number(c.Abs()), PowerOfS(power));
            yield return new MathNode.SumTerm((c.Sign < 0) != negate, node);
        }
    }

    /// <summary>A rational function as one fraction with a factored denominator: <c>2/(s²(3s + 1))</c>, <c>(s + 4)/(s² + 4s + 13)</c>.</summary>
    public static MathNode Factored(RationalFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S);
        if (denominator.Degree < 1)
        {
            return DisplayBuilder.FromRational(function);
        }

        ExactFactorization factorization = ExactFactorization.Of(denominator);
        BigRational constant = factorization.Constant;
        var factors = new List<MathNode>();
        foreach (ExactFactor factor in factorization.Factors)
        {
            MathNode node;
            if (factor.Kind == ExactFactorKind.RationalRoot)
            {
                BigRational root = -factor.Polynomial.Coefficients[1];
                BigRational q = new(root.Denominator);
                constant /= q.Pow(factor.Power);
                node = root.IsZero ? S : IntegerLinear(q, root * q);
            }
            else
            {
                node = Polynomial(factor.Polynomial);
            }

            bool alone = factorization.Factors.Length == 1;
            MathNode grouped = node is MathNode.Sum && (!alone || factor.Power > 1) ? new MathNode.Group(node) : node;
            factors.Add(factor.Power == 1 ? grouped : new MathNode.Power(grouped, new MathNode.Number(factor.Power)));
        }

        UnivariatePolynomial top = numerator * constant.Inverse();
        bool negative = top.Coefficients.All(c => c.Sign <= 0);
        MathNode bottom = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
        MathNode fraction = new MathNode.Fraction(Polynomial(negative ? top * new BigRational(-1) : top), bottom);
        return negative ? MathNode.Negate(fraction) : fraction;
    }

    // q·s − p with integers, e.g. 3s + 1.
    private static MathNode IntegerLinear(BigRational q, BigRational p)
    {
        MathNode leading = q == BigRational.One ? S : MathNode.ProductOf(new MathNode.Number(q), S);
        return MathNode.SumOf(MathNode.Plus(leading), new MathNode.SumTerm(p.Sign > 0, new MathNode.Number(p.Abs())));
    }
}
