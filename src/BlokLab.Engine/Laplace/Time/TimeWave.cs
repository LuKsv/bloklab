using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A table entry switched on at τ: <c>c·(t − τ)ⁿ·e^(a(t − τ))·f(ω(t − τ))·1(t − τ)</c> with f one of <see cref="WaveShape"/>.
/// The rate a and the frequency ω may hold parameters and roots (D26); without a delay the step 1(t) is not written.
/// </summary>
public sealed record TimeWave : TimeExprTerm
{
    /// <summary>Creates the term; a plain term has no frequency, the others need one.</summary>
    public TimeWave(RationalFunction coefficient, int power, RationalFunction rate, WaveShape shape = WaveShape.Plain, RationalFunction? frequency = null, BigRational delay = default)
        : base(coefficient, delay)
    {
        ArgumentNullException.ThrowIfNull(rate);
        ArgumentOutOfRangeException.ThrowIfNegative(power);
        frequency ??= RationalFunction.Zero;
        if (shape == WaveShape.Plain ? !frequency.IsZero : frequency.IsZero)
        {
            throw new ArgumentException("A sine, a cosine or a hyperbolic function needs a frequency; a plain term has no frequency.");
        }

        Power = power;
        Rate = Surds.Reduce(rate);
        Shape = shape;
        Frequency = Surds.Reduce(frequency);
    }

    /// <summary>The power of t (or of t − τ).</summary>
    public int Power { get; }

    /// <summary>a in <c>e^(at)</c>.</summary>
    public RationalFunction Rate { get; }

    /// <summary>The factor: none, cos, sin, cosh or sinh.</summary>
    public WaveShape Shape { get; }

    /// <summary>ω (b for the hyperbolic functions), zero for a plain term.</summary>
    public RationalFunction Frequency { get; }

    /// <summary>The same entry of the program's solutions (no delay, no hyperbolic functions).</summary>
    public static TimeWave From(ParamTimeTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        WaveShape shape = term.Shape switch
        {
            TimeShape.Sine => WaveShape.Sine,
            TimeShape.Cosine => WaveShape.Cosine,
            _ => WaveShape.Plain,
        };
        return new TimeWave(term.Coefficient, term.Power, term.Rate, shape, term.Frequency);
    }

    /// <inheritdoc/>
    internal override int KindOrder => 1;

    /// <inheritdoc/>
    public override TimeExprTerm WithCoefficient(RationalFunction coefficient) => new TimeWave(coefficient, Power, Rate, Shape, Frequency, Delay);

    /// <summary>
    /// d/dt of c·tⁿe^(at)f(ωt): n·c·tⁿ⁻¹e^(at)f + a·c·tⁿe^(at)f + ω·c·tⁿe^(at)f′ with sin′ = cos, cos′ = −sin, sinh′ = cosh,
    /// cosh′ = sinh. With a delay τ &gt; 0 the value g(0) jumps in at τ: + g(0)·δ(t − τ).
    /// </summary>
    public override IEnumerable<TimeExprTerm> Differentiate()
    {
        var terms = new List<TimeExprTerm>();
        if (Power > 0)
        {
            terms.Add(new TimeWave(Coefficient * ParamValue.Of(Power), Power - 1, Rate, Shape, Frequency, Delay));
        }

        if (!Rate.IsZero)
        {
            terms.Add(new TimeWave(Coefficient * Rate, Power, Rate, Shape, Frequency, Delay));
        }

        if (Shape != WaveShape.Plain)
        {
            (WaveShape shape, RationalFunction sign) = Shape switch
            {
                WaveShape.Sine => (WaveShape.Cosine, RationalFunction.One),
                WaveShape.Cosine => (WaveShape.Sine, -RationalFunction.One),
                WaveShape.HyperbolicSine => (WaveShape.HyperbolicCosine, RationalFunction.One),
                _ => (WaveShape.HyperbolicSine, RationalFunction.One),
            };
            terms.Add(new TimeWave(sign * Coefficient * Frequency, Power, Rate, shape, Frequency, Delay));
        }

        if (!Delay.IsZero && ValueAtStart(this) is { IsZero: false } jump)
        {
            terms.Add(new TimeImpulse(jump, 0, Delay));
        }

        return terms;
    }

    /// <summary>
    /// ∫₀ᵗ: the antiderivative G minus G(0). For tⁿe^(λt): G = e^(λt)·Σₖ (−1)ᵏ·n!/(n − k)!·tⁿ⁻ᵏ/λᵏ⁺¹ (tⁿ⁺¹/(n + 1) for λ = 0);
    /// a sine or a cosine as the imaginary or real part with λ = a + jω, a hyperbolic function as two exponentials
    /// e^((a ± b)t) = e^(at)(cosh bt ± sinh bt). With a delay τ the whole integral starts at τ.
    /// </summary>
    public override IEnumerable<TimeExprTerm> Integrate()
    {
        TimeWave undelayed = new(Coefficient, Power, Rate, Shape, Frequency);
        List<TimeWave> antiderivative = [.. undelayed.Antiderivative()];
        RationalFunction start = antiderivative.Aggregate(RationalFunction.Zero, (sum, term) => sum + ValueAtStart(term));
        antiderivative.Add(new TimeWave(-start, 0, RationalFunction.Zero));
        return antiderivative.Select(term => new TimeWave(term.Coefficient, term.Power, term.Rate, term.Shape, term.Frequency, Delay));
    }

    // g(0) for the term without its delay: the coefficient of a term with t⁰ and cos, cosh or nothing.
    private static RationalFunction ValueAtStart(TimeWave term) =>
        term.Power == 0 && term.Shape is WaveShape.Plain or WaveShape.Cosine or WaveShape.HyperbolicCosine ? term.Coefficient : RationalFunction.Zero;

    private IEnumerable<TimeWave> Antiderivative()
    {
        switch (Shape)
        {
            case WaveShape.Plain:
                foreach ((int power, ExactPair c) in PowerTimesExponential(new ExactPair(Rate, RationalFunction.Zero)))
                {
                    yield return new TimeWave(Coefficient * c.Re, power, Rate);
                }

                break;
            case WaveShape.Cosine or WaveShape.Sine:
                // Re or Im of e^(at)(cos ωt + j sin ωt)(X + jY): X cos − Y sin, or X sin + Y cos.
                foreach ((int power, ExactPair c) in PowerTimesExponential(new ExactPair(Rate, Frequency)))
                {
                    bool cosine = Shape == WaveShape.Cosine;
                    yield return new TimeWave(Coefficient * c.Re, power, Rate, cosine ? WaveShape.Cosine : WaveShape.Sine, Frequency);
                    yield return new TimeWave(Coefficient * (cosine ? -c.Im : c.Im), power, Rate, cosine ? WaveShape.Sine : WaveShape.Cosine, Frequency);
                }

                break;
            default:
                RationalFunction half = ParamValue.Of(new BigRational(1, 2));
                RationalFunction lower = Shape == WaveShape.HyperbolicCosine ? half : -half;
                foreach ((RationalFunction weight, RationalFunction side) in new[] { (half, RationalFunction.One), (lower, -RationalFunction.One) })
                {
                    foreach ((int power, ExactPair c) in PowerTimesExponential(new ExactPair(Rate + (side * Frequency), RationalFunction.Zero)))
                    {
                        // P(t)·e^((a ± b)t) = P(t)·e^(at)(cosh bt ± sinh bt).
                        yield return new TimeWave(Coefficient * weight * c.Re, power, Rate, WaveShape.HyperbolicCosine, Frequency);
                        yield return new TimeWave(Coefficient * weight * c.Re * side, power, Rate, WaveShape.HyperbolicSine, Frequency);
                    }
                }

                break;
        }
    }

    // ∫ tⁿe^(λt) dt = e^(λt)·Σ cₖtⁿ⁻ᵏ: the powers with their (complex) coefficients.
    private IEnumerable<(int Power, ExactPair Coefficient)> PowerTimesExponential(ExactPair lambda)
    {
        if (lambda.IsZero)
        {
            yield return (Power + 1, new ExactPair(ParamValue.Of(new BigRational(1, Power + 1)), RationalFunction.Zero));
            yield break;
        }

        ExactPair inverse = lambda.Inverse();
        ExactPair power = inverse;
        BigRational falling = BigRational.One;
        for (int k = 0; k <= Power; k++)
        {
            yield return (Power - k, power.Times(ParamValue.Of(k % 2 == 0 ? falling : -falling)));
            falling *= Power - k;
            power = power * inverse;
        }
    }

    /// <inheritdoc/>
    public override MathNode Magnitude()
    {
        List<MathNode> factors = [.. Factors()];
        if (!Delay.IsZero)
        {
            factors.Add(new MathNode.Step(Argument(grouped: false)));
        }

        RationalFunction magnitude = ParamValue.Abs(Coefficient);
        if (factors.Count == 0)
        {
            return ParamValue.Node(magnitude);
        }

        if (!ParamValue.IsOne(magnitude))
        {
            factors.Insert(0, ParamValue.Factor(magnitude));
        }

        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    /// <summary>The factors after the coefficient and before the step: tⁿ, e^(at), the function.</summary>
    internal IEnumerable<MathNode> Factors()
    {
        MathNode time = Argument(grouped: true);
        if (Power > 0)
        {
            yield return Power == 1 ? time : new MathNode.Power(time, new MathNode.Number(Power));
        }

        if (!Rate.IsZero)
        {
            yield return TimeDisplay.Exponential(Rate, time);
        }

        if (Shape != WaveShape.Plain)
        {
            yield return TimeDisplay.FunctionOf(FunctionName(Shape), Frequency, time);
        }
    }

    private static string FunctionName(WaveShape shape) => shape switch
    {
        WaveShape.Cosine => "cos",
        WaveShape.Sine => "sin",
        WaveShape.HyperbolicCosine => "cosh",
        _ => "sinh",
    };
}
