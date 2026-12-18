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

    /// <summary><c>s − p</c> (just <c>s</c> for p = 0): <c>s + 2</c>, <c>s + R/L</c>.</summary>
    public static MathNode Linear(RationalFunction pole)
    {
        ArgumentNullException.ThrowIfNull(pole);
        return pole.IsZero ? S : MathNode.SumOf(MathNode.Plus(S), new MathNode.SumTerm(!ParamValue.IsNegative(pole), ParamValue.Factor(ParamValue.Abs(pole))));
    }

    /// <summary><c>(s − p)ᵏ</c> with parentheses where needed.</summary>
    public static MathNode LinearPower(RationalFunction pole, int power)
    {
        ArgumentNullException.ThrowIfNull(pole);
        MathNode linear = Linear(pole);
        if (power == 1)
        {
            return linear;
        }

        return new MathNode.Power(pole.IsZero ? linear : new MathNode.Group(linear), new MathNode.Number(power));
    }

    /// <summary>A polynomial in s, decreasing powers: <c>s² + 4s + 13</c>, <c>Ls + R</c>.</summary>
    public static MathNode Polynomial(ParamPolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.IsNumeric)
        {
            return DisplayBuilder.FromPolynomial(polynomial.ToNumeric().ToPolynomial(Symbol.S));
        }

        List<MathNode.SumTerm> terms = [.. PolynomialTerms(polynomial, negate: false)];
        return terms switch
        {
            [] => new MathNode.Number(BigRational.Zero),
            [{ Negative: false } single] => single.Node,
            _ => MathNode.SumOf(terms),
        };
    }

    /// <summary>The terms of a polynomial in s for a longer sum (each with its sign; <paramref name="negate"/> flips them).</summary>
    public static IEnumerable<MathNode.SumTerm> PolynomialTerms(ParamPolynomial polynomial, bool negate)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        for (int power = polynomial.Degree; power >= 0; power--)
        {
            RationalFunction c = polynomial[power];
            if (c.IsZero)
            {
                continue;
            }

            RationalFunction magnitude = ParamValue.Abs(c);
            bool negative = ParamValue.IsNegative(c) != negate;
            MathNode node = power == 0 ? ParamValue.Node(magnitude) : ParamValue.Times(magnitude, PowerOfS(power));
            if (node is MathNode.Sum sum)
            {
                // A free term with parameters joins the sum: x₀s + A + bx₀.
                foreach (MathNode.SumTerm part in sum.Terms)
                {
                    yield return new MathNode.SumTerm(part.Negative != negative, part.Node);
                }

                continue;
            }

            yield return new MathNode.SumTerm(negative, node);
        }
    }

    /// <summary>A rational function as one fraction with a factored denominator: <c>2/(s²(3s + 1))</c>, <c>(s + 4)/(s² + 4s + 13)</c>.</summary>
    public static MathNode Factored(ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors)
    {
        ArgumentNullException.ThrowIfNull(numerator);
        ArgumentNullException.ThrowIfNull(constant);
        ArgumentNullException.ThrowIfNull(factors);
        var nodes = new List<MathNode>();
        RationalFunction scale = constant;
        if (!ParamValue.IsNumber(constant))
        {
            // A constant with parameters stays in the denominator: E/(Ls(s + R/L)).
            nodes.Add(ParamValue.Factor(constant));
            scale = RationalFunction.One;
        }

        foreach ((ParamFactor factor, int power) in factors)
        {
            MathNode node;
            if (!factor.IsQuadratic && ParamValue.AsNumber(factor.Pole) is { } root && !root.IsInteger)
            {
                // s + 1/3 = (3s + 1)/3: whole coefficients as on paper.
                BigRational q = new(root.Denominator);
                scale /= ParamValue.Of(q.Pow(power));
                node = IntegerLinear(q, root * q);
            }
            else
            {
                node = factor.IsQuadratic ? Polynomial(factor.Base) : Linear(factor.Pole);
            }

            bool alone = factors.Count == 1 && nodes.Count == 0;
            MathNode grouped = node is MathNode.Sum && (!alone || power > 1) ? new MathNode.Group(node) : node;
            nodes.Add(power == 1 ? grouped : new MathNode.Power(grouped, new MathNode.Number(power)));
        }

        ParamPolynomial top = numerator * scale.Inverse();
        if (top.Degree == 0 && ParamValue.AsNumber(top[0]) is { IsInteger: false } number)
        {
            // 3/2 over s(3s + 1) is 3/(2s(3s + 1)).
            nodes.Insert(0, new MathNode.Number(new BigRational(number.Denominator)));
            top = ParamPolynomial.Constant(ParamValue.Of(new BigRational(number.Numerator)));
        }

        bool negative = top.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
        MathNode bottom = nodes.Count switch
        {
            0 => new MathNode.Number(BigRational.One),
            1 => nodes[0],
            _ => MathNode.ProductOf(nodes),
        };
        MathNode fraction = new MathNode.Fraction(Polynomial(negative ? -top : top), bottom);
        return negative ? MathNode.Negate(fraction) : fraction;
    }

    // q·s − p with integers, e.g. 3s + 1.
    private static MathNode IntegerLinear(BigRational q, BigRational p)
    {
        MathNode leading = q == BigRational.One ? S : MathNode.ProductOf(new MathNode.Number(q), S);
        return MathNode.SumOf(MathNode.Plus(leading), new MathNode.SumTerm(p.Sign > 0, new MathNode.Number(p.Abs())));
    }

    /// <summary>A numeric polynomial in s (for the parts that stay numeric).</summary>
    public static MathNode Polynomial(UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));
    }
}
