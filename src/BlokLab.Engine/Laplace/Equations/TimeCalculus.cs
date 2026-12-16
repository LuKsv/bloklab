using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Exact calculus on sums of table entries <see cref="TimeTerm"/>: derivative, value at 0, like terms.</summary>
public static class TimeCalculus
{
    /// <summary>The derivative with respect to t (like terms combined, zeros dropped).</summary>
    public static ImmutableArray<TimeTerm> Derivative(IEnumerable<TimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var result = new List<TimeTerm>();
        foreach (TimeTerm term in terms)
        {
            BigRational c = term.Coefficient;
            switch (term.Shape)
            {
                case TimeShape.Plain:
                    // (c tⁿ e^(pt))′ = c n tⁿ⁻¹ e^(pt) + c p tⁿ e^(pt).
                    if (term.Power > 0)
                    {
                        result.Add(new TimeTerm(c * term.Power, term.Power - 1, term.Rate));
                    }

                    result.Add(new TimeTerm(c * term.Rate, term.Power, term.Rate));
                    break;
                case TimeShape.Sine:
                    // (c e^(pt) sin ωt)′ = c p e^(pt) sin ωt + c ω e^(pt) cos ωt.
                    result.Add(new TimeTerm(c * term.Rate, 0, term.Rate, TimeShape.Sine, term.Frequency));
                    result.Add(new TimeTerm(c * term.Frequency, 0, term.Rate, TimeShape.Cosine, term.Frequency));
                    break;
                default:
                    // (c e^(pt) cos ωt)′ = c p e^(pt) cos ωt − c ω e^(pt) sin ωt.
                    result.Add(new TimeTerm(c * term.Rate, 0, term.Rate, TimeShape.Cosine, term.Frequency));
                    result.Add(new TimeTerm(-(c * term.Frequency), 0, term.Rate, TimeShape.Sine, term.Frequency));
                    break;
            }
        }

        return Combine(result);
    }

    /// <summary>The derivative of the given order (0 gives the terms combined).</summary>
    public static ImmutableArray<TimeTerm> Derivative(IEnumerable<TimeTerm> terms, int order)
    {
        ArgumentNullException.ThrowIfNull(terms);
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        ImmutableArray<TimeTerm> result = Combine(terms);
        for (int i = 0; i < order; i++)
        {
            result = Derivative(result);
        }

        return result;
    }

    /// <summary>The value at t = 0⁺: the coefficients of the terms without t, sines give 0.</summary>
    public static BigRational ValueAtZero(IEnumerable<TimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        return terms.Where(t => t.Power == 0 && t.Shape != TimeShape.Sine).Aggregate(BigRational.Zero, (sum, t) => sum + t.Coefficient);
    }

    /// <summary>Like terms (same power, rate, shape and frequency) added, zero terms dropped; the first occurrence keeps its place.</summary>
    public static ImmutableArray<TimeTerm> Combine(IEnumerable<TimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var order = new List<(int Power, BigRational Rate, TimeShape Shape, BigRational Frequency)>();
        var sums = new Dictionary<(int, BigRational, TimeShape, BigRational), BigRational>();
        foreach (TimeTerm term in terms)
        {
            var key = (term.Power, term.Rate, term.Shape, term.Frequency);
            if (sums.TryGetValue(key, out BigRational sum))
            {
                sums[key] = sum + term.Coefficient;
            }
            else
            {
                sums[key] = term.Coefficient;
                order.Add(key);
            }
        }

        return [.. order.Where(key => !sums[key].IsZero).Select(key => new TimeTerm(sums[key], key.Power, key.Rate, key.Shape, key.Frequency))];
    }

    /// <summary>The product of two table entries when it is again one (<c>tⁿe^(at) · tᵐe^(bt)</c>, <c>e^(at) · e^(bt) sin ωt</c>), otherwise null.</summary>
    public static TimeTerm? Multiply(TimeTerm left, TimeTerm right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.Shape != TimeShape.Plain && right.Shape != TimeShape.Plain)
        {
            return null;
        }

        (TimeTerm plain, TimeTerm other) = left.Shape == TimeShape.Plain ? (left, right) : (right, left);
        if (other.Shape != TimeShape.Plain && plain.Power > 0)
        {
            return null;
        }

        return new TimeTerm(left.Coefficient * right.Coefficient, plain.Power + other.Power, plain.Rate + other.Rate, other.Shape, other.Frequency);
    }
}
