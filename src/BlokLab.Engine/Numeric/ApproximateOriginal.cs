// Biblioteki: niezmienne tablice, Complex, ułamki dokładne, wzory i funkcje czasu.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// f(t) = ℒ⁻¹[F(s)] with numeric poles (LTR-018): the impulses of the whole part (exact) plus K·Σ residues. It is evaluated in
/// full double precision and written with 4 significant digits: c·tᵐ·e^(pt) for a real pole, tᵐ·e^(σt)(A cos ωt + B sin ωt)
/// for a complex pair (D28), the powers of t descending within a pole.
/// </summary>
/// <param name="Impulses">ℒ⁻¹ of the whole part of F(s), exact.</param>
/// <param name="Constant">K, the constant in front of ℒ⁻¹.</param>
/// <param name="Poles">All poles; a complex pair as two poles, the upper member first.</param>
// Oryginał przybliżony: impulsy, stała i bieguny z residuami.
public sealed record ApproximateOriginal(TimeExpr Impulses, BigRational Constant, ImmutableArray<ApproximatePole> Poles)
{
    // A coefficient this much smaller than the largest one is rounding noise and is not written.
    private const double Negligible = 1e-12;

    /// <summary>f(t) for t &gt; 0, without the impulses at t = 0.</summary>
    // Wartość oryginału w chwili t.
    public double Evaluate(double t)
    {
        // Suma residuów.
        Complex sum = Complex.Zero;
        // Dla każdego bieguna.
        foreach (ApproximatePole pole in Poles)
        {
            // e^(pt).
            Complex exponential = Complex.Exp(pole.Value * t);
            // tᵐ, zaczynamy od t⁰.
            double power = 1;
            // Dla każdego współczynnika.
            for (int m = 0; m < pole.Coefficients.Length; m++)
            {
                // cₘ·tᵐ·e^(pt).
                sum += pole.Coefficients[m] * power * exponential;
                // Następna potęga t.
                power *= t;
            }
        }

        // Część rzeczywista razy stała.
        return Constant.ToDouble() * sum.Real;
    }

    /// <summary>The transform of f(t) without the impulses: K·Σ cₘ·m!/(s − sₖ)^(m+1).</summary>
    // Transformata oryginału w punkcie s: Σ cₘ·m!/(s − p)ᵐ⁺¹.
    public Complex Transform(Complex s)
    {
        // Suma.
        Complex sum = Complex.Zero;
        // Dla każdego bieguna.
        foreach (ApproximatePole pole in Poles)
        {
            // 1/(s − p).
            Complex inverse = Complex.One / (s - pole.Value);
            // Potęga 1/(s − p).
            Complex power = inverse;
            // Silnia m.
            double factorial = 1;
            // Dla każdego współczynnika.
            for (int m = 0; m < pole.Coefficients.Length; m++)
            {
                // Następna silnia.
                factorial *= Math.Max(1, m);
                // cₘ·m!/(s − p)ᵐ⁺¹.
                sum += pole.Coefficients[m] * factorial * power;
                // Następna potęga.
                power *= inverse;
            }
        }

        // Suma razy stała.
        return Constant.ToDouble() * sum;
    }

    /// <summary>f(t) with 4 significant digits.</summary>
    // Oryginał jako wzór.
    public MathNode ToMathNode()
    {
        // Składniki sumy.
        List<MathNode.SumTerm> terms = [];
        // Najpierw impulsy, gdy są.
        if (!Impulses.IsZero)
        {
            // Wzór impulsów.
            MathNode impulses = Impulses.ToMathNode();
            // Suma impulsów: dodajemy jej składniki.
            if (impulses is MathNode.Sum sum)
            {
                // Składniki sumy.
                terms.AddRange(sum.Terms);
            }
            // Jeden impuls.
            else
            {
                // Dodajemy go.
                terms.Add(MathNode.Plus(impulses));
            }
        }

        // Skala współczynników.
        double scale = Scale(Constant.ToDouble());
        // Dla każdego bieguna.
        foreach (ApproximatePole pole in Poles)
        {
            // Jego składniki.
            terms.AddRange(TermsOf(pole, Constant.ToDouble(), scale));
        }

        // Suma składników.
        return ApproximateDisplay.Sum(terms);
    }

    /// <summary>The largest |factor·cₘ| over all poles: the scale for dropping noise.</summary>
    // Największy moduł współczynnika razy czynnik (do pomijania szumu).
    internal double Scale(double factor) => Poles.SelectMany(pole => pole.Coefficients).Select(c => Math.Abs(factor) * c.Magnitude).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The written terms of factor·Res at the pole: c·tᵐ·e^(pt) for a real pole, 2·Re for the upper member of a complex pair
    /// (tᵐ·e^(σt)(A cos ωt + B sin ωt) with A = 2·factor·Re cₘ, B = −2·factor·Im cₘ), nothing for the lower member.
    /// </summary>
    // Składniki jednego bieguna; para sprzężona daje cos i sin przy górnym biegunie.
    internal static IEnumerable<MathNode.SumTerm> TermsOf(ApproximatePole pole, double factor, double scale)
    {
        // Biegun musi być podany.
        ArgumentNullException.ThrowIfNull(pole);
        // Próg, poniżej którego współczynnik to szum.
        double threshold = Negligible * scale;
        // Biegun.
        Complex p = pole.Value;
        // Dolny biegun pary jest liczony z górnym.
        if (p.Imaginary < 0)
        {
            // Bez składników.
            yield break;
        }

        // Od najwyższej potęgi t.
        for (int m = pole.Coefficients.Length - 1; m >= 0; m--)
        {
            // Współczynnik razy czynnik.
            Complex c = pole.Coefficients[m] * factor;
            // Czynniki czasu: tᵐ i e^(σt).
            List<MathNode> time = [.. ApproximateDisplay.PowerOfT(m), .. ApproximateDisplay.Exponential(p.Real)];
            // Biegun rzeczywisty.
            if (p.Imaginary == 0)
            {
                // Pomijamy szum.
                if (Math.Abs(c.Real) > threshold)
                {
                    // Składnik c·tᵐ·e^(pt).
                    yield return ApproximateDisplay.Term(c.Real, time);
                }

                // Dalej.
                continue;
            }

            // 2·Re c przy cosinusie.
            double a = 2 * c.Real;
            // −2·Im c przy sinusie.
            double b = -2 * c.Imaginary;
            // Składniki cos i sin.
            List<MathNode.SumTerm> waves = [];
            // Cosinus, gdy nie jest szumem.
            if (Math.Abs(a) > threshold)
            {
                // a·cos ωt.
                waves.Add(ApproximateDisplay.Term(a, [ApproximateDisplay.Wave("cos", p.Imaginary)]));
            }

            // Sinus, gdy nie jest szumem.
            if (Math.Abs(b) > threshold)
            {
                // b·sin ωt.
                waves.Add(ApproximateDisplay.Term(b, [ApproximateDisplay.Wave("sin", p.Imaginary)]));
            }

            // Jedna fala: znak z przodu, tᵐ·e^(σt) między liczbą a funkcją.
            if (waves.Count == 1)
            {
                // One wave: its sign goes in front, tᵐ·e^(σt) between the number and the function.
                double only = Math.Abs(a) > threshold ? a : b;
                // Nazwa tej funkcji.
                string name = Math.Abs(a) > threshold ? "cos" : "sin";
                // Składnik liczba·tᵐ·e^(σt)·funkcja.
                yield return ApproximateDisplay.Term(only, [.. time, ApproximateDisplay.Wave(name, p.Imaginary)]);
            }
            // Dwie fale bez czynników czasu: dwa osobne składniki.
            else if (waves.Count == 2 && time.Count == 0)
            {
                // Składnik z cosinusem.
                yield return waves[0];
                // Składnik z sinusem.
                yield return waves[1];
            }
            // Dwie fale z czynnikami czasu: tᵐ·e^(σt)·(a cos + b sin).
            else if (waves.Count == 2)
            {
                // Iloczyn czynników czasu i nawiasu z falami.
                yield return MathNode.Plus(MathNode.ProductOf([.. time, new MathNode.Group(MathNode.SumOf(waves))]));
            }
        }
    }
}
