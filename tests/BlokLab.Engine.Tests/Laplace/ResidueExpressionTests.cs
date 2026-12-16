using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Residues;

namespace BlokLab.Engine.Tests.Laplace;

public sealed class ResidueExpressionTests
{
    private static UnivariatePolynomial P(params int[] highestFirst) =>
        UnivariatePolynomial.FromCoefficients(highestFirst.Select(c => (BigRational)c));

    private static UnivariateRational R(int[] numerator, int[] denominator) => new(P(numerator), P(denominator));

    private static BigRational Q(int numerator, int denominator) => new(numerator, denominator);

    private static string Text(MathNode node) => TextFormatter.Format(node);

    [Fact]
    public void Task1_FirstDerivativeAtTheDoublePole_GivesTwoTMinusSix()
    {
        // (s − 0)² F(s) e^(st) with F = 2/(s²(3s+1)): R = 2/(3s + 1).
        ResidueExpression derivative = ResidueExpression.Of(R([2], [3, 1])).Derivative();
        var limit = derivative.Limit(QuadraticSurd.Zero);
        Assert.Equal([new QuadraticSurd(-6), new QuadraticSurd(2)], limit);
    }

    [Fact]
    public void Task2_FirstDerivativeAtMinusTwo_GivesTheResidue()
    {
        // F = (2s+12)/((s+2)²(s−3)): R = (2s+12)/(s−3), at s = −2: −18/25 − (8/5) t.
        var limit = ResidueExpression.Of(R([2, 12], [1, -3])).Derivative().Limit(new QuadraticSurd(-2));
        Assert.Equal([new QuadraticSurd(Q(-18, 25)), new QuadraticSurd(Q(-8, 5))], limit);
    }

    [Fact]
    public void SecondDerivative_FollowsTheLeibnizPattern()
    {
        // d²/ds² [e^(st)/(s+1)] at s = 0: 2 − 2t + t².
        var limit = ResidueExpression.Of(R([1], [1, 1])).Derivative(2).Limit(QuadraticSurd.Zero);
        Assert.Equal([new QuadraticSurd(2), new QuadraticSurd(-2), new QuadraticSurd(1)], limit);
    }

    [Fact]
    public void Derivative_OfAConstant_IsTheTimeTerm()
    {
        ResidueExpression derivative = ResidueExpression.Of(R([5], [1])).Derivative();
        Assert.Equal(1, derivative.TimeDegree);
        Assert.Equal([new QuadraticSurd(0), new QuadraticSurd(5)], derivative.Limit(QuadraticSurd.Zero));
    }

    [Fact]
    public void DerivativeOrderZero_IsTheExpressionItself()
    {
        var expression = ResidueExpression.Of(R([1], [1, 1]));
        Assert.Equal(expression.Coefficients.Length, expression.Derivative(0).Coefficients.Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => expression.Derivative(-1));
    }

    [Fact]
    public void Limit_AtAPole_Throws() =>
        Assert.Throws<DivideByZeroException>(() => ResidueExpression.Of(R([1], [1, 1])).Limit(new QuadraticSurd(-1)));

    [Fact]
    public void Limit_AtAComplexPoint_IsExact()
    {
        // 1/(s² + 4) at s = 2j is a pole; at s = j: 1/(−1 + 4) = 1/3.
        var limit = ResidueExpression.Of(R([1], [1, 0, 4])).Limit(new ExactComplex(BigRational.Zero, BigRational.One));
        Assert.Equal([new ExactComplex(Q(1, 3), BigRational.Zero)], limit);
    }

    [Fact]
    public void DerivativeStep_ShowsTheQuotientRuleOfEveryCoefficient()
    {
        var step = ResidueExpression.Of(R([2], [3, 1])).DerivativeStep();
        Assert.Single(step.QuotientRules);
        // The source is reduced to a monic denominator: (2/3)/(s + 1/3), so f′g − fg′ = −2/3.
        Assert.Equal(UnivariatePolynomial.FromCoefficients([Q(-2, 3)]), step.QuotientRules[0].ResultNumerator);
        Assert.Equal(2, step.Result.Coefficients.Length);
    }

    [Theory]
    [InlineData(new[] { 2 }, new[] { 3, 1 }, 1)]
    [InlineData(new[] { 2, 12 }, new[] { 1, -3 }, 1)]
    [InlineData(new[] { 1 }, new[] { 1, 1 }, 2)]
    [InlineData(new[] { 1, 0, 1 }, new[] { 1, 3, 2 }, 2)]
    [InlineData(new[] { 3, 1 }, new[] { 1, 0, 1, 5 }, 3)]
    public void Derivative_MatchesAFiniteDifferenceOfTheOriginal(int[] numerator, int[] denominator, int order)
    {
        UnivariateRational function = R(numerator, denominator);
        ResidueExpression derivative = ResidueExpression.Of(function).Derivative(order);
        foreach ((int s0, int t) in new[] { (0, 1), (1, 2), (-3, 1), (2, 3) })
        {
            double expected = FiniteDifference(function, s0 + 0.25, t, order);
            double actual = EvaluateAt(derivative, s0 + 0.25, t);
            Assert.True(Math.Abs(expected - actual) <= 1e-4 * Math.Max(1, Math.Abs(actual)), $"order {order}, s={s0 + 0.25}, t={t}: {expected} vs {actual}");
        }
    }

    // d^order/ds^order of R(s)·e^(st) by central differences of the exact function.
    private static double FiniteDifference(UnivariateRational function, double s, double t, int order)
    {
        double Step = order == 3 ? 4e-3 : 1e-2;
        double F(double x) => function.Evaluate(new QuadraticSurd(Rational(x))).ToDouble() * Math.Exp(x * t);
        return order switch
        {
            1 => (-F(s + 2 * Step) + 8 * F(s + Step) - 8 * F(s - Step) + F(s - 2 * Step)) / (12 * Step),
            2 => (-F(s + 2 * Step) + 16 * F(s + Step) - 30 * F(s) + 16 * F(s - Step) - F(s - 2 * Step)) / (12 * Step * Step),
            _ => (F(s + 2 * Step) - 2 * F(s + Step) + 2 * F(s - Step) - F(s - 2 * Step)) / (2 * Step * Step * Step),
        };
    }

    private static double EvaluateAt(ResidueExpression expression, double s, double t)
    {
        double sum = 0;
        for (int k = 0; k < expression.Coefficients.Length; k++)
        {
            sum += expression.Coefficients[k].Evaluate(new QuadraticSurd(Rational(s))).ToDouble() * Math.Pow(t, k);
        }

        return sum * Math.Exp(s * t);
    }

    private static BigRational Rational(double value) => new((long)Math.Round(value * 1_000_000), 1_000_000);

    [Fact]
    public void ToMathNode_ShowsTheCoefficientsAndTheExponential()
    {
        string text = Text(ResidueExpression.Of(R([2], [3, 1])).Derivative().ToMathNode());
        Assert.Contains("e^(s*t)", text, StringComparison.Ordinal);
        Assert.Contains("t", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToMathNode_OfASingleTerm_HasNoOuterParentheses() =>
        Assert.Equal("1/(s + 1)*e^(s*t)", Text(ResidueExpression.Of(R([1], [1, 1])).ToMathNode()));
}
