// Atrybuty null, BigInteger; potem przestrzenie nazw projektu.
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A step times a function written in the form the time-shift theorem (W3) needs (LTR-008): a polynomial g(t)·1(t − τ) as a
/// polynomial of t − τ, e.g. t·1(t − 2) = (t − 2)·1(t − 2) + 2·1(t − 2), by t = (t − τ) + τ and the binomial formula.
/// Exponentials and sines of t cannot be moved exactly (e^(−2τ) is not a fraction): they must be written with (t − τ) already.
/// </summary>
// Przepisywanie wyrazów do postaci f(t − τ)·1(t − τ); klasa statyczna.
public static class ShiftRewriting
{
    /// <summary>
    /// c·1(t − τ) · g: a polynomial term g (started at σ &lt; τ, also σ = 0) rewritten in t − τ; a term started at σ ≥ τ is
    /// already zero before τ, so the step only multiplies it by c. False when <paramref name="step"/> is not a step or g cannot be moved.
    /// </summary>
    // Iloczyn skoku 1(t − τ) z wyrazem.
    public static bool TryMultiplyByStep(TimeWave step, TimeWave other, [NotNullWhen(true)] out IEnumerable<TimeWave>? product)
    {
        // Skok nie null.
        ArgumentNullException.ThrowIfNull(step);
        // Wyraz nie null.
        ArgumentNullException.ThrowIfNull(other);
        // Na razie brak.
        product = null;
        // Nie skok…
        if (step is not { Power: 0, Shape: WaveShape.Plain } || !step.Rate.IsZero || step.Delay.IsZero && other.Delay.IsZero)
        {
            // …nie.
            return false;
        }

        // Wyraz zaczyna się nie wcześniej…
        if (other.Delay >= step.Delay)
        {
            // …zostaje, przemnożony…
            product = [new TimeWave(step.Coefficient * other.Coefficient, other.Power, other.Rate, other.Shape, other.Frequency, other.Delay)];
            // …sukces.
            return true;
        }

        // Nie wielomian w t…
        if (other.Shape != WaveShape.Plain || !other.Rate.IsZero)
        {
            // …nie.
            return false;
        }

        // Wielomian przepisany od τ.
        product = Rewrite(other, step.Delay).Select(term => new TimeWave(step.Coefficient * term.Coefficient, term.Power, term.Rate, term.Shape, term.Frequency, term.Delay));
        // Sukces.
        return true;
    }

    /// <summary>c·(t − σ)ⁿ moved to start at τ ≥ σ: c·Σ C(n, k)·(t − τ)ᵏ·(τ − σ)ⁿ⁻ᵏ, every term with 1(t − τ).</summary>
    // tⁿ zapisane w potęgach (t − τ) (dwumian Newtona).
    public static IEnumerable<TimeWave> Rewrite(TimeWave polynomial, BigRational delay)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Nie potęga t albo wcześniejszy start…
        if (polynomial.Shape != WaveShape.Plain || !polynomial.Rate.IsZero || delay < polynomial.Delay)
        {
            // …błąd programu.
            throw new ArgumentException("Only a power of t can be moved to a later start.", nameof(polynomial));
        }

        // Odległość.
        BigRational distance = delay - polynomial.Delay;
        // Potęga.
        int n = polynomial.Power;
        // Dwumian.
        BigInteger binomial = BigInteger.One;
        // Wyrazy.
        var terms = new List<TimeWave>();
        // Od najwyższej potęgi…
        for (int k = n; k >= 0; k--)
        {
            // …współczynnik…
            BigRational factor = new BigRational(binomial) * Enumerable.Repeat(distance, n - k).Aggregate(BigRational.One, (product, x) => product * x);
            // …niezerowy…
            if (!factor.IsZero)
            {
                // …wyraz…
                terms.Add(new TimeWave(polynomial.Coefficient * ParamValue.Of(factor), k, RationalFunction.Zero, delay: delay));
            }

            // …następny dwumian.
            binomial = binomial * k / (n - k + 1);
        }

        // Wynik.
        return terms;
    }

    /// <summary>
    /// The step „Postać do twierdzenia o przesunięciu”: g(t)·1(t − τ) = Σ cₖ(t − τ)ᵏ·1(t − τ), with t = (t − τ) + τ.
    /// </summary>
    // Krok z przepisaniem.
    public static SolutionStep Step(int number, TimeExpr polynomial, BigRational delay)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Postać przepisana.
        var rewritten = TimeExpr.Of(polynomial.Terms.OfType<TimeWave>().SelectMany(term => Rewrite(term, delay)));
        // 1(t − τ).
        MathNode step = LinearOde.ShiftedNode(delay, impulse: false);
        // Postać wyjściowa.
        MathNode original = MathNode.ProductOf(new MathNode.Group(polynomial.ToMathNode()), step);
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Twierdzenie o przesunięciu (W3) wymaga funkcji argumentu t − τ pomnożonej przez 1(t − τ). Zapisujemy t = (t − τ) + τ i rozwijamy potęgi, tak aby każdy składnik był potęgą (t − τ).")
            .Build();
        // Krok.
        return new SolutionStep(number, "Postać do twierdzenia o przesunięciu", "laplace.forward.shift-form", body, [MathNode.EquationOf(original, rewritten.ToMathNode())]);
    }
}
