using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// One term of a function of time (<see cref="TimeExpr"/>): a coefficient, a delay τ ≥ 0 and what is multiplied.
/// The kinds are the derived records: <see cref="TimeWave"/> (a table entry switched on at τ) and <see cref="TimeImpulse"/> (δ or δ′ at τ).
/// </summary>
public abstract record TimeExprTerm
{
    /// <summary>Sets the common parts; the coefficient is kept in the reduced form with roots (D26).</summary>
    protected TimeExprTerm(RationalFunction coefficient, BigRational delay)
    {
        ArgumentNullException.ThrowIfNull(coefficient);
        if (delay.Sign < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delay), "A delay is not negative.");
        }

        Coefficient = Equations.Surds.Reduce(coefficient);
        Delay = delay;
    }

    /// <summary>The factor in front.</summary>
    public RationalFunction Coefficient { get; }

    /// <summary>τ: the term starts at t = τ (0 for no delay).</summary>
    public BigRational Delay { get; }

    /// <summary>The same term with another coefficient.</summary>
    public abstract TimeExprTerm WithCoefficient(RationalFunction coefficient);

    /// <summary>The term without its sign (the magnitude of the coefficient is shown when it is not 1).</summary>
    public abstract MathNode Magnitude();

    /// <summary>The derivative of the term (a jump at τ &gt; 0 gives an impulse there), as terms to be combined.</summary>
    public abstract IEnumerable<TimeExprTerm> Differentiate();

    /// <summary>The integral of the term from 0 to t, as terms to be combined.</summary>
    public abstract IEnumerable<TimeExprTerm> Integrate();

    /// <summary>Where the term stands in the canonical order (impulses first, then the waves).</summary>
    internal abstract int KindOrder { get; }

    /// <summary>The argument <c>t</c> or <c>(t − τ)</c> for a factor of a product.</summary>
    protected MathNode Argument(bool grouped)
    {
        MathNode time = new MathNode.Symbol("t");
        if (Delay.IsZero)
        {
            return time;
        }

        MathNode shifted = MathNode.SumOf(MathNode.Plus(time), MathNode.Minus(new MathNode.Number(Delay)));
        return grouped ? new MathNode.Group(shifted) : shifted;
    }
}
