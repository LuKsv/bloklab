using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A step times a function written in the form the time-shift theorem (W3) needs (LTR-008): a polynomial g(t)·1(t − τ) as a
/// polynomial of t − τ, e.g. t·1(t − 2) = (t − 2)·1(t − 2) + 2·1(t − 2), by t = (t − τ) + τ and the binomial formula.
/// Exponentials and sines of t cannot be moved exactly (e^(−2τ) is not a fraction): they must be written with (t − τ) already.
/// </summary>
public static class ShiftRewriting
{
    /// <summary>
    /// c·1(t − τ) · g: a polynomial term g (started at σ &lt; τ, also σ = 0) rewritten in t − τ; a term started at σ ≥ τ is
    /// already zero before τ, so the step only multiplies it by c. False when <paramref name="step"/> is not a step or g cannot be moved.
    /// </summary>
    public static bool TryMultiplyByStep(TimeWave step, TimeWave other, [NotNullWhen(true)] out IEnumerable<TimeWave>? product)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(other);
        product = null;
        if (step is not { Power: 0, Shape: WaveShape.Plain } || !step.Rate.IsZero || step.Delay.IsZero && other.Delay.IsZero)
        {
            return false;
        }

        if (other.Delay >= step.Delay)
        {
            product = [new TimeWave(step.Coefficient * other.Coefficient, other.Power, other.Rate, other.Shape, other.Frequency, other.Delay)];
            return true;
        }

        if (other.Shape != WaveShape.Plain || !other.Rate.IsZero)
        {
            return false;
        }

        product = Rewrite(other, step.Delay).Select(term => new TimeWave(step.Coefficient * term.Coefficient, term.Power, term.Rate, term.Shape, term.Frequency, term.Delay));
        return true;
    }

    /// <summary>c·(t − σ)ⁿ moved to start at τ ≥ σ: c·Σ C(n, k)·(t − τ)ᵏ·(τ − σ)ⁿ⁻ᵏ, every term with 1(t − τ).</summary>
    public static IEnumerable<TimeWave> Rewrite(TimeWave polynomial, BigRational delay)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.Shape != WaveShape.Plain || !polynomial.Rate.IsZero || delay < polynomial.Delay)
        {
            throw new ArgumentException("Only a power of t can be moved to a later start.", nameof(polynomial));
        }

        BigRational distance = delay - polynomial.Delay;
        int n = polynomial.Power;
        BigInteger binomial = BigInteger.One;
        var terms = new List<TimeWave>();
        for (int k = n; k >= 0; k--)
        {
            BigRational factor = new BigRational(binomial) * Enumerable.Repeat(distance, n - k).Aggregate(BigRational.One, (product, x) => product * x);
            if (!factor.IsZero)
            {
                terms.Add(new TimeWave(polynomial.Coefficient * ParamValue.Of(factor), k, RationalFunction.Zero, delay: delay));
            }

            binomial = binomial * k / (n - k + 1);
        }

        return terms;
    }

    /// <summary>
    /// The step „Postać do twierdzenia o przesunięciu”: g(t)·1(t − τ) = Σ cₖ(t − τ)ᵏ·1(t − τ), with t = (t − τ) + τ.
    /// </summary>
    public static SolutionStep Step(int number, TimeExpr polynomial, BigRational delay)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        var rewritten = TimeExpr.Of(polynomial.Terms.OfType<TimeWave>().SelectMany(term => Rewrite(term, delay)));
        MathNode step = LinearOde.ShiftedNode(delay, impulse: false);
        MathNode original = MathNode.ProductOf(new MathNode.Group(polynomial.ToMathNode()), step);
        RichText body = new RichTextBuilder()
            .AddText("Twierdzenie o przesunięciu (W3) wymaga funkcji argumentu t − τ pomnożonej przez 1(t − τ). Zapisujemy t = (t − τ) + τ i rozwijamy potęgi, tak aby każdy składnik był potęgą (t − τ).")
            .Build();
        return new SolutionStep(number, "Postać do twierdzenia o przesunięciu", "laplace.forward.shift-form", body, [MathNode.EquationOf(original, rewritten.ToMathNode())]);
    }
}
