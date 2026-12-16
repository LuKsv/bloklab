using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Functions of time written as by hand: <c>2te^(−t)</c>, <c>(7/2)e^(−t/3)</c>, <c>e^(−2t)(cos 3t + ⅔ sin 3t)</c>.</summary>
public static class TimeDisplay
{
    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>The term without its sign (the magnitude of the coefficient is shown when it is not 1).</summary>
    public static MathNode Magnitude(TimeTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        List<MathNode> factors = [];
        BigRational magnitude = term.Coefficient.Abs();
        if (magnitude != BigRational.One)
        {
            factors.Add(new MathNode.Number(magnitude));
        }

        factors.AddRange(Shape(term));
        return factors.Count switch
        {
            0 => new MathNode.Number(BigRational.One),
            1 => factors[0],
            _ => MathNode.ProductOf(factors),
        };
    }

    /// <summary>The term as a part of a sum.</summary>
    public static MathNode.SumTerm Term(TimeTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        return new MathNode.SumTerm(term.Coefficient.Sign < 0, Magnitude(term));
    }

    /// <summary>The sum of the terms in their order; 0 for none.</summary>
    public static MathNode Sum(IEnumerable<TimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        List<MathNode.SumTerm> parts = [.. terms.Select(Term)];
        return parts switch
        {
            [] => new MathNode.Number(BigRational.Zero),
            [{ Negative: false } single] => single.Node,
            _ => MathNode.SumOf(parts),
        };
    }

    /// <summary>
    /// The folded form when every term has the same nonzero exponential e^(at) and there are at least two terms:
    /// <c>c·e^(at)(1 + 4t)</c> with c the coefficient of the first term; otherwise null.
    /// </summary>
    public static MathNode? Folded(IReadOnlyList<TimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        if (terms.Count < 2 || terms[0].Rate.IsZero || terms.Any(t => t.Rate != terms[0].Rate))
        {
            return null;
        }

        BigRational factor = terms[0].Coefficient;
        MathNode inner = new MathNode.Group(Sum(terms.Select(t => new TimeTerm(t.Coefficient / factor, t.Power, BigRational.Zero, t.Shape, t.Frequency))));
        MathNode exponential = ExactDisplay.Exponential(terms[0].Rate, Time);
        List<MathNode> factors = [];
        if (factor.Abs() != BigRational.One)
        {
            factors.Add(new MathNode.Number(factor.Abs()));
        }

        factors.Add(exponential);
        factors.Add(inner);
        MathNode product = MathNode.ProductOf(factors);
        return factor.Sign < 0 ? MathNode.Negate(product) : product;
    }

    private static IEnumerable<MathNode> Shape(TimeTerm term)
    {
        if (term.Power > 0)
        {
            yield return term.Power == 1 ? Time : new MathNode.Power(Time, new MathNode.Number(term.Power));
        }

        if (!term.Rate.IsZero)
        {
            yield return ExactDisplay.Exponential(term.Rate, Time);
        }

        if (term.Shape != TimeShape.Plain)
        {
            yield return ExactDisplay.FunctionOf(term.Shape == TimeShape.Sine ? "sin" : "cos", term.Frequency, Time);
        }
    }
}
