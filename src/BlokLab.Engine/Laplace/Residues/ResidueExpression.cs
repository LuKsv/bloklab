using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace.Residues;

/// <summary>
/// The expression <c>(R₀(s) + R₁(s)·t + R₂(s)·t² + …)·e^(st)</c> with rational functions <c>Rₖ</c> of <c>s</c>: what appears when the
/// residue method differentiates <c>(s − s₁)ⁿ·F(s)·e^(st)</c> with respect to <c>s</c> (LTR-026). Differentiation uses the product,
/// quotient and chain rules (<c>d/ds e^(st) = t·e^(st)</c>); the limit at a pole is an exact substitution.
/// </summary>
public sealed class ResidueExpression
{
    private ResidueExpression(ImmutableArray<UnivariateRational> coefficients) => Coefficients = coefficients;

    /// <summary>The functions <c>Rₖ(s)</c>: index k is the power of t; no trailing zero function (the list is never empty).</summary>
    public ImmutableArray<UnivariateRational> Coefficients { get; }

    /// <summary>The highest power of t.</summary>
    public int TimeDegree => Coefficients.Length - 1;

    /// <summary>The expression <c>R(s)·e^(st)</c> for a rational function <c>R</c> (reduced).</summary>
    public static ResidueExpression Of(UnivariateRational function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return Create([function]);
    }

    /// <summary>The derivative with respect to s: <c>(R′ₖ + Rₖ₋₁)</c> is the new coefficient of <c>tᵏ</c>.</summary>
    public ResidueExpression Derivative() => DerivativeStep().Result;

    /// <summary>The derivative of the given order (0 gives the expression itself).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The order is negative.</exception>
    public ResidueExpression Derivative(int order)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        ResidueExpression result = this;
        for (int i = 0; i < order; i++)
        {
            result = result.Derivative();
        }

        return result;
    }

    /// <summary>The derivative with the quotient rule of every <c>Rₖ</c> written out, for showing the work.</summary>
    public ResidueDerivativeStep DerivativeStep()
    {
        var rules = Coefficients.Select(c => c.DerivativeStep()).ToImmutableArray();
        var next = new List<UnivariateRational>();
        for (int k = 0; k <= Coefficients.Length; k++)
        {
            UnivariateRational derivative = k < Coefficients.Length ? new UnivariateRational(rules[k].ResultNumerator, rules[k].ResultDenominator) : Zero;
            UnivariateRational shifted = k > 0 ? Coefficients[k - 1] : Zero;
            next.Add(Add(derivative, shifted));
        }

        return new ResidueDerivativeStep(this, rules, Create(next));
    }

    /// <summary>The coefficients of <c>tᵏ</c> in the limit at <c>s → s₀</c> (the factor <c>e^(s₀t)</c> stays separate); exact.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="point"/> is a pole of some <c>Rₖ</c>.</exception>
    public ImmutableArray<QuadraticSurd> Limit(QuadraticSurd point) => [.. Coefficients.Select(c => c.Evaluate(point))];

    /// <summary>The coefficients of <c>tᵏ</c> in the limit at a complex point; exact.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="point"/> is a pole of some <c>Rₖ</c>.</exception>
    public ImmutableArray<ExactComplex> Limit(ExactComplex point) => [.. Coefficients.Select(c => c.Evaluate(point))];

    /// <summary>
    /// The expression in display form: <c>(R₀ + R₁·t + …)e^(st)</c> with each nonzero <c>Rₖ</c> as a fraction in s
    /// (a single term is shown without the outer parentheses).
    /// </summary>
    public MathNode ToMathNode()
    {
        var terms = new List<MathNode.SumTerm>();
        for (int k = 0; k < Coefficients.Length; k++)
        {
            if (Coefficients[k].Numerator.IsZero)
            {
                continue;
            }

            terms.Add(TermOf(Coefficients[k], k));
        }

        if (terms.Count == 0)
        {
            return new MathNode.Number(BigRational.Zero);
        }

        MathNode exponential = new MathNode.Power(
            new MathNode.Symbol("e"),
            new MathNode.Product(new ValueList<MathNode>([new MathNode.Symbol("s"), new MathNode.Symbol("t")])));
        MathNode sum = terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
        return new MathNode.Product(new ValueList<MathNode>([sum, exponential]));
    }

    private static MathNode.SumTerm TermOf(UnivariateRational coefficient, int power)
    {
        MathNode rational = DisplayBuilder.FromRational(ToRationalFunction(coefficient));
        if (power == 0)
        {
            return rational is MathNode.Sum { Terms: [{ Negative: true } only] } ? new MathNode.SumTerm(true, only.Node) : new MathNode.SumTerm(false, rational);
        }

        MathNode time = power == 1 ? new MathNode.Symbol("t") : new MathNode.Power(new MathNode.Symbol("t"), new MathNode.Number(power));
        bool isOne = coefficient.Numerator.Degree == 0 && coefficient.Denominator.Degree == 0
            && coefficient.Numerator.LeadingCoefficient.Abs() == coefficient.Denominator.LeadingCoefficient.Abs();
        bool negative = isOne && coefficient.Numerator.LeadingCoefficient.Sign != coefficient.Denominator.LeadingCoefficient.Sign;
        if (isOne)
        {
            return new MathNode.SumTerm(negative, time);
        }

        bool negativeFraction = rational is MathNode.Sum { Terms: [{ Negative: true }] };
        MathNode magnitude = rational is MathNode.Sum { Terms: [{ Negative: true } inner] } ? inner.Node : rational;
        return new MathNode.SumTerm(negativeFraction, new MathNode.Product(new ValueList<MathNode>([magnitude, time])));
    }

    private static RationalFunction ToRationalFunction(UnivariateRational function) =>
        new(function.Numerator.ToPolynomial(Symbol.S), function.Denominator.ToPolynomial(Symbol.S));

    private static UnivariateRational Zero { get; } =
        new(UnivariatePolynomial.Zero, UnivariatePolynomial.FromCoefficients([BigRational.One]));

    private static UnivariateRational Add(UnivariateRational a, UnivariateRational b)
    {
        if (a.Numerator.IsZero)
        {
            return b.Reduced();
        }

        if (b.Numerator.IsZero)
        {
            return a.Reduced();
        }

        UnivariatePolynomial numerator = (a.Numerator * b.Denominator) - (UnivariatePolynomial.Zero - (b.Numerator * a.Denominator));
        return new UnivariateRational(numerator, a.Denominator * b.Denominator).Reduced();
    }

    private static ResidueExpression Create(IEnumerable<UnivariateRational> coefficients)
    {
        List<UnivariateRational> list = [.. coefficients.Select(c => c.Reduced())];
        while (list.Count > 1 && list[^1].Numerator.IsZero)
        {
            list.RemoveAt(list.Count - 1);
        }

        return new ResidueExpression([.. list]);
    }
}
