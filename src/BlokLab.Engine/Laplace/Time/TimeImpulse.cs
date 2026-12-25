// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>An impulse <c>c·δ(t − τ)</c> or its derivatives <c>c·δ′(t − τ)</c>, <c>c·δ″(t − τ)</c> (from an improper fraction, T16, LTR-010).</summary>
// Impuls δ i jego pochodne (dziedziczy po TimeExprTerm).
public sealed record TimeImpulse : TimeExprTerm
{
    /// <summary>Creates the impulse; <paramref name="order"/> is 0 for δ, 1 for δ′ and so on.</summary>
    // Konstruktor: współczynnik, rząd pochodnej, opóźnienie.
    public TimeImpulse(RationalFunction coefficient, int order = 0, BigRational delay = default)
        : base(coefficient, delay)
    {
        // Rząd nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(order);

        // Rząd.
        Order = order;
    }

    /// <summary>0 for δ, 1 for δ′, 2 for δ″.</summary>
    // Rząd pochodnej impulsu.
    public int Order { get; }

    /// <inheritdoc/>
    // Impulsy pierwsze.
    internal override int KindOrder => 0;

    /// <inheritdoc/>
    // Z innym współczynnikiem.
    public override TimeExprTerm WithCoefficient(RationalFunction coefficient) => new TimeImpulse(coefficient, Order, Delay);

    /// <inheritdoc/>
    // Pochodna: rząd w górę.
    public override IEnumerable<TimeExprTerm> Differentiate() => [new TimeImpulse(Coefficient, Order + 1, Delay)];

    /// <summary>∫₀ᵗ δ(s − τ) ds = 1(t − τ) (the impulse at 0 is inside the interval: the transform starts at 0⁻); ∫ δ⁽ᵏ⁾ = δ⁽ᵏ⁻¹⁾.</summary>
    // Całka: skok albo niższy rząd.
    public override IEnumerable<TimeExprTerm> Integrate() =>
        [Order == 0 ? new TimeWave(Coefficient, 0, RationalFunction.Zero, delay: Delay) : new TimeImpulse(Coefficient, Order - 1, Delay)];

    /// <inheritdoc/>
    // Wzór.
    public override MathNode Magnitude()
    {
        // δ(…).
        MathNode delta = new MathNode.Delta(Argument(grouped: false));
        // Z pochodną.
        MathNode impulse = Order == 0 ? delta : new MathNode.Derivative(delta, Order);
        // Razy moduł.
        return ParamValue.Times(ParamValue.Abs(Coefficient), impulse);
    }
}
