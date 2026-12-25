// Przestrzenie nazw algebry i wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// One term of a function of time (<see cref="TimeExpr"/>): a coefficient, a delay τ ≥ 0 and what is multiplied.
/// The kinds are the derived records: <see cref="TimeWave"/> (a table entry switched on at τ) and <see cref="TimeImpulse"/> (δ or δ′ at τ).
/// </summary>
// Wyraz funkcji czasu: klasa bazowa (abstrakcyjna) dla fali i impulsu.
public abstract record TimeExprTerm
{
    /// <summary>Sets the common parts; the coefficient is kept in the reduced form with roots (D26).</summary>
    // Konstruktor chroniony: współczynnik i opóźnienie.
    protected TimeExprTerm(RationalFunction coefficient, BigRational delay)
    {
        // Współczynnik nie null.
        ArgumentNullException.ThrowIfNull(coefficient);
        // Ujemne opóźnienie…
        if (delay.Sign < 0)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(delay), "A delay is not negative.");
        }

        // Współczynnik.
        Coefficient = Equations.Surds.Reduce(coefficient);
        // Opóźnienie.
        Delay = delay;
    }

    /// <summary>The factor in front.</summary>
    // Współczynnik.
    public RationalFunction Coefficient { get; }

    /// <summary>τ: the term starts at t = τ (0 for no delay).</summary>
    // Opóźnienie.
    public BigRational Delay { get; }

    /// <summary>The same term with another coefficient.</summary>
    // Ten sam wyraz z innym współczynnikiem (każda klasa po swojemu).
    public abstract TimeExprTerm WithCoefficient(RationalFunction coefficient);

    /// <summary>The term without its sign (the magnitude of the coefficient is shown when it is not 1).</summary>
    // Wyraz bez znaku jako wzór.
    public abstract MathNode Magnitude();

    /// <summary>The derivative of the term (a jump at τ &gt; 0 gives an impulse there), as terms to be combined.</summary>
    // Pochodna.
    public abstract IEnumerable<TimeExprTerm> Differentiate();

    /// <summary>The integral of the term from 0 to t, as terms to be combined.</summary>
    // Całka.
    public abstract IEnumerable<TimeExprTerm> Integrate();

    /// <summary>Where the term stands in the canonical order (impulses first, then the waves).</summary>
    // Kolejność rodzaju przy sortowaniu.
    internal abstract int KindOrder { get; }

    /// <summary>The argument <c>t</c> or <c>(t − τ)</c> for a factor of a product.</summary>
    // Argument t albo (t − τ).
    protected MathNode Argument(bool grouped)
    {
        // t.
        MathNode time = new MathNode.Symbol("t");
        // Bez opóźnienia…
        if (Delay.IsZero)
        {
            // …t.
            return time;
        }

        // t − τ.
        MathNode shifted = MathNode.SumOf(MathNode.Plus(time), MathNode.Minus(new MathNode.Number(Delay)));
        // W nawiasie albo bez.
        return grouped ? new MathNode.Group(shifted) : shifted;
    }
}
