using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>An impulse <c>c·δ(t − τ)</c> or its derivative <c>c·δ′(t − τ)</c> (from an improper fraction, T16, LTR-010).</summary>
public sealed record TimeImpulse : TimeExprTerm
{
    /// <summary>Creates the impulse; <paramref name="order"/> is 0 for δ and 1 for δ′.</summary>
    public TimeImpulse(RationalFunction coefficient, int order = 0, BigRational delay = default)
        : base(coefficient, delay)
    {
        if (order is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Only δ and δ′ are used.");
        }

        Order = order;
    }

    /// <summary>0 for δ, 1 for δ′.</summary>
    public int Order { get; }

    /// <inheritdoc/>
    internal override int KindOrder => 0;

    /// <inheritdoc/>
    public override TimeExprTerm WithCoefficient(RationalFunction coefficient) => new TimeImpulse(coefficient, Order, Delay);

    /// <inheritdoc/>
    public override MathNode Magnitude()
    {
        MathNode delta = new MathNode.Delta(Argument(grouped: false));
        MathNode impulse = Order == 0 ? delta : new MathNode.Derivative(delta);
        return ParamValue.Times(ParamValue.Abs(Coefficient), impulse);
    }
}
