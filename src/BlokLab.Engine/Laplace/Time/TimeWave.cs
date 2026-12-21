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
