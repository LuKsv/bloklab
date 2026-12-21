using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>An impulse <c>c·δ(t − τ)</c> or its derivatives <c>c·δ′(t − τ)</c>, <c>c·δ″(t − τ)</c> (from an improper fraction, T16, LTR-010).</summary>
public sealed record TimeImpulse : TimeExprTerm
{
    /// <summary>Creates the impulse; <paramref name="order"/> is 0 for δ, 1 for δ′ and so on.</summary>
    public TimeImpulse(RationalFunction coefficient, int order = 0, BigRational delay = default)
        : base(coefficient, delay)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);

        Order = order;
    }

    /// <summary>0 for δ, 1 for δ′, 2 for δ″.</summary>
    public int Order { get; }

    /// <inheritdoc/>
    internal override int KindOrder => 0;

    /// <inheritdoc/>
    public override TimeExprTerm WithCoefficient(RationalFunction coefficient) => new TimeImpulse(coefficient, Order, Delay);

    /// <inheritdoc/>
    public override IEnumerable<TimeExprTerm> Differentiate() => [new TimeImpulse(Coefficient, Order + 1, Delay)];

    /// <summary>∫₀ᵗ δ(s − τ) ds = 1(t − τ) (the impulse at 0 is inside the interval: the transform starts at 0⁻); ∫ δ⁽ᵏ⁾ = δ⁽ᵏ⁻¹⁾.</summary>
    public override IEnumerable<TimeExprTerm> Integrate() =>
        [Order == 0 ? new TimeWave(Coefficient, 0, RationalFunction.Zero, delay: Delay) : new TimeImpulse(Coefficient, Order - 1, Delay)];

    /// <inheritdoc/>
    public override MathNode Magnitude()
    {
        MathNode delta = new MathNode.Delta(Argument(grouped: false));
        MathNode impulse = Order == 0 ? delta : new MathNode.Derivative(delta, Order);
        return ParamValue.Times(ParamValue.Abs(Coefficient), impulse);
    }
}
