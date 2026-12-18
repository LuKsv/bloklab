using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Exact calculus on sums of table entries <see cref="ParamTimeTerm"/>: derivative, value at 0, like terms.</summary>
public static class TimeCalculus
{
    /// <summary>The derivative with respect to t (like terms combined, zeros dropped).</summary>
    public static ImmutableArray<ParamTimeTerm> Derivative(IEnumerable<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var result = new List<ParamTimeTerm>();
        foreach (ParamTimeTerm term in terms)
        {
            RationalFunction c = term.Coefficient;
            switch (term.Shape)
            {
                case TimeShape.Plain:
                    // (c tⁿ e^(pt))′ = c n tⁿ⁻¹ e^(pt) + c p tⁿ e^(pt).
                    if (term.Power > 0)
                    {
                        result.Add(new ParamTimeTerm(c * term.Power, term.Power - 1, term.Rate));
                    }

                    result.Add(new ParamTimeTerm(c * term.Rate, term.Power, term.Rate));
                    break;
                case TimeShape.Sine:
                    // (c tⁿe^(pt) sin ωt)′ = c n tⁿ⁻¹e^(pt) sin ωt + c p tⁿe^(pt) sin ωt + c ω tⁿe^(pt) cos ωt.
                    if (term.Power > 0)
                    {
                        result.Add(new ParamTimeTerm(c * term.Power, term.Power - 1, term.Rate, TimeShape.Sine, term.Frequency));
                    }

                    result.Add(new ParamTimeTerm(c * term.Rate, term.Power, term.Rate, TimeShape.Sine, term.Frequency));
                    result.Add(new ParamTimeTerm(c * term.Frequency, term.Power, term.Rate, TimeShape.Cosine, term.Frequency));
                    break;
                default:
                    // (c tⁿe^(pt) cos ωt)′ = c n tⁿ⁻¹e^(pt) cos ωt + c p tⁿe^(pt) cos ωt − c ω tⁿe^(pt) sin ωt.
                    if (term.Power > 0)
                    {
                        result.Add(new ParamTimeTerm(c * term.Power, term.Power - 1, term.Rate, TimeShape.Cosine, term.Frequency));
                    }

                    result.Add(new ParamTimeTerm(c * term.Rate, term.Power, term.Rate, TimeShape.Cosine, term.Frequency));
                    result.Add(new ParamTimeTerm(-(c * term.Frequency), term.Power, term.Rate, TimeShape.Sine, term.Frequency));
                    break;
            }
        }

        return Combine(result);
    }

    /// <summary>The derivative of the given order (0 gives the terms combined).</summary>
    public static ImmutableArray<ParamTimeTerm> Derivative(IEnumerable<ParamTimeTerm> terms, int order)
    {
        ArgumentNullException.ThrowIfNull(terms);
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        ImmutableArray<ParamTimeTerm> result = Combine(terms);
        for (int i = 0; i < order; i++)
        {
            result = Derivative(result);
        }

        return result;
    }

    /// <summary>The value at t = 0⁺: the coefficients of the terms without t, sines give 0.</summary>
    public static RationalFunction ValueAtZero(IEnumerable<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        return Surds.Reduce(terms.Where(t => t.Power == 0 && t.Shape != TimeShape.Sine).Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient));
    }

    /// <summary>Like terms (same power, rate, shape and frequency) added, zero terms dropped; the first occurrence keeps its place.</summary>
    public static ImmutableArray<ParamTimeTerm> Combine(IEnumerable<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var order = new List<(int Power, RationalFunction Rate, TimeShape Shape, RationalFunction Frequency)>();
        var sums = new Dictionary<(int, RationalFunction, TimeShape, RationalFunction), RationalFunction>();
        foreach (ParamTimeTerm term in terms)
        {
            var key = (term.Power, term.Rate, term.Shape, term.Frequency);
            if (sums.TryGetValue(key, out RationalFunction? sum))
            {
                sums[key] = Surds.Reduce(sum + term.Coefficient);
            }
            else
            {
                sums[key] = term.Coefficient;
                order.Add(key);
            }
        }

        return [.. order.Where(key => !sums[key].IsZero).Select(key => new ParamTimeTerm(sums[key], key.Power, key.Rate, key.Shape, key.Frequency))];
    }

    /// <summary>
    /// The product of two table entries as a sum of entries: one entry (<c>t · sin ωt</c>, <c>e^(at) · cos ωt</c>), or for
    /// two sines and cosines the product-to-sum formulas: sin α·cos β = ½[sin(α + β) + sin(α − β)],
    /// sin α·sin β = ½[cos(α − β) − cos(α + β)], cos α·cos β = ½[cos(α − β) + cos(α + β)] (so sin² t = ½ − ½ cos 2t).
    /// </summary>
    public static ImmutableArray<ParamTimeTerm> Product(ParamTimeTerm left, ParamTimeTerm right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (Multiply(left, right) is { } single)
        {
            return [single];
        }

        RationalFunction half = left.Coefficient * right.Coefficient * ParamValue.Of(new BigRational(1, 2));
        int power = left.Power + right.Power;
        RationalFunction rate = left.Rate + right.Rate;
        RationalFunction difference = left.Frequency - right.Frequency;
        RationalFunction sum = left.Frequency + right.Frequency;
        var terms = new List<ParamTimeTerm>();
        void Add(TimeShape shape, RationalFunction coefficient, RationalFunction frequency)
        {
            if (frequency.IsZero)
            {
                // cos 0 = 1, sin 0 = 0.
                if (shape == TimeShape.Cosine)
                {
                    terms.Add(new ParamTimeTerm(coefficient, power, rate));
                }

                return;
            }

            bool negative = ParamValue.IsNegative(frequency);
            RationalFunction sign = negative && shape == TimeShape.Sine ? -coefficient : coefficient;
            terms.Add(new ParamTimeTerm(sign, power, rate, shape, negative ? -frequency : frequency));
        }

        switch (left.Shape, right.Shape)
        {
            case (TimeShape.Sine, TimeShape.Sine):
                Add(TimeShape.Cosine, half, difference);
                Add(TimeShape.Cosine, -half, sum);
                break;
            case (TimeShape.Cosine, TimeShape.Cosine):
                Add(TimeShape.Cosine, half, difference);
                Add(TimeShape.Cosine, half, sum);
                break;
            case (TimeShape.Sine, _):
                Add(TimeShape.Sine, half, sum);
                Add(TimeShape.Sine, half, difference);
                break;
            default:
                Add(TimeShape.Sine, half, sum);
                Add(TimeShape.Sine, -half, difference);
                break;
        }

        return Combine(terms);
    }

    /// <summary>The product of two table entries when it is again one (<c>tⁿe^(at) · tᵐe^(bt)</c>, <c>t · e^(bt) sin ωt</c>), otherwise null.</summary>
    public static ParamTimeTerm? Multiply(ParamTimeTerm left, ParamTimeTerm right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.Shape != TimeShape.Plain && right.Shape != TimeShape.Plain)
        {
            return null;
        }

        (ParamTimeTerm plain, ParamTimeTerm other) = left.Shape == TimeShape.Plain ? (left, right) : (right, left);
        return new ParamTimeTerm(left.Coefficient * right.Coefficient, plain.Power + other.Power, plain.Rate + other.Rate, other.Shape, other.Frequency);
    }
}
