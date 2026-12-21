using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// Exact values of a function of time (LTR-005): f(0⁺) and the limit for t → ∞. Numbers for plots are in
/// <see cref="Numeric.TimeSamples"/>.
/// </summary>
public static class TimeValues
{
    /// <summary>
    /// f(0⁺): the terms without a delay with t⁰ and cos, cosh or nothing give their coefficient; sines, powers of t, delayed
    /// terms and impulses give 0.
    /// </summary>
    public static RationalFunction AtZero(TimeExpr function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return Surds.Reduce(function.Terms.OfType<TimeWave>()
            .Where(wave => wave.Delay.IsZero && wave.Power == 0 && wave.Shape is WaveShape.Plain or WaveShape.Cosine or WaveShape.HyperbolicCosine)
            .Aggregate(RationalFunction.Zero, (sum, wave) => sum + wave.Coefficient));
    }

    /// <summary>
    /// The limit for t → ∞, decided by the rates: e^(at) with a &lt; 0 vanishes, a &gt; 0 grows, a = 0 leaves a constant,
    /// a power of t (grows) or sin and cos (oscillate). Hyperbolic functions count as their two exponentials, delayed terms
    /// as the same terms started later (a delayed ramp can cancel a ramp: t − (t − 1)·1(t − 1) → 1). Impulses do not count.
    /// </summary>
    public static TimeLimit Limit(TimeExpr function)
    {
        ArgumentNullException.ThrowIfNull(function);
        var polynomial = new SortedDictionary<int, RationalFunction>();
        bool unbounded = false;
        bool unknown = false;
        bool oscillates = false;
        foreach (IGrouping<BigRational, TimeWave> group in function.Terms.OfType<TimeWave>().GroupBy(wave => wave.Delay))
        {
            foreach (TimeExprTerm term in TimeExpr.Of(group.SelectMany(Exponentials)).Terms)
            {
                var wave = (TimeWave)term;
                if (wave.Rate.IsZero && wave.Shape == WaveShape.Plain)
                {
                    AddShiftedPower(polynomial, wave.Coefficient, wave.Power, group.Key);
                    continue;
                }

                switch (SignOf(wave.Rate))
                {
                    case null:
                        unknown = true;
                        break;
                    case > 0:
                        unbounded = true;
                        break;
                    case 0 when wave.Power > 0:
                        unbounded = true;
                        break;
                    case 0:
                        oscillates = true;
                        break;
                }
            }
        }

        RationalFunction constant = RationalFunction.Zero;
        foreach ((int power, RationalFunction coefficient) in polynomial)
        {
            RationalFunction reduced = Surds.Reduce(coefficient);
            if (power > 0 && !reduced.IsZero)
            {
                unbounded = true;
            }
            else if (power == 0)
            {
                constant = reduced;
            }
        }

        return unbounded ? new TimeLimit(TimeLimitKind.Unbounded, null)
            : unknown ? new TimeLimit(TimeLimitKind.DependsOnParameters, null)
            : oscillates ? new TimeLimit(TimeLimitKind.Oscillates, null)
            : new TimeLimit(TimeLimitKind.Finite, constant);
    }

    /// <summary>The exact sign of a number with at most one square root (a + b√d); null when it holds parameters.</summary>
    public static int? SignOf(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (ParamValue.AsNumber(value) is { } number)
        {
            return number.Sign;
        }

        value = Surds.Reduce(value);
        if (value.Variables is not [Symbol root] || Surds.RadicandOf(root) is not { } radicand || !value.Denominator.IsConstant || value.Numerator.Degree(root) > 1)
        {
            return null;
        }

        var none = new Dictionary<Symbol, BigRational>();
        BigRational below = RationalFunction.FromPolynomial(value.Denominator).Evaluate(none);
        RationalFunction top = RationalFunction.FromPolynomial(value.Numerator);
        BigRational a = top.Evaluate(new Dictionary<Symbol, BigRational> { [root] = BigRational.Zero });
        BigRational b = top.Evaluate(new Dictionary<Symbol, BigRational> { [root] = BigRational.One }) - a;
        return QuadraticSurd.Create(a / below, b / below, radicand).Sign;
    }

    // c·(t − τ)ⁿ = c·Σ C(n, k)·tᵏ·(−τ)ⁿ⁻ᵏ.
    private static void AddShiftedPower(SortedDictionary<int, RationalFunction> polynomial, RationalFunction coefficient, int power, BigRational delay)
    {
        BigInteger binomial = BigInteger.One;
        for (int k = power; k >= 0; k--)
        {
            BigRational factor = new BigRational(binomial) * Enumerable.Repeat(-delay, power - k).Aggregate(BigRational.One, (product, x) => product * x);
            RationalFunction part = coefficient * ParamValue.Of(factor);
            polynomial[k] = polynomial.TryGetValue(k, out RationalFunction? sum) ? sum + part : part;
            binomial = binomial * k / (power - k + 1);
        }
    }

    // cosh bt·e^(at) = ½e^((a + b)t) + ½e^((a − b)t), sinh with −½; other terms unchanged, all without the delay.
    private static IEnumerable<TimeWave> Exponentials(TimeWave wave)
    {
        if (wave.Shape is not (WaveShape.HyperbolicCosine or WaveShape.HyperbolicSine))
        {
            yield return new TimeWave(wave.Coefficient, wave.Power, wave.Rate, wave.Shape, wave.Frequency);
            yield break;
        }

        RationalFunction half = wave.Coefficient * ParamValue.Of(new BigRational(1, 2));
        yield return new TimeWave(half, wave.Power, wave.Rate + wave.Frequency);
        yield return new TimeWave(wave.Shape == WaveShape.HyperbolicSine ? -half : half, wave.Power, wave.Rate - wave.Frequency);
    }
}
