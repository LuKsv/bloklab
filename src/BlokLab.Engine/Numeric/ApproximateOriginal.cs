using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// f(t) = ℒ⁻¹[F(s)] with numeric poles (LTR-018): the impulses of the whole part (exact) plus K·Σ residues. It is evaluated in
/// full double precision and written with 4 significant digits: c·tᵐ·e^(pt) for a real pole, tᵐ·e^(σt)(A cos ωt + B sin ωt)
/// for a complex pair (D28), the powers of t descending within a pole.
/// </summary>
/// <param name="Impulses">ℒ⁻¹ of the whole part of F(s), exact.</param>
/// <param name="Constant">K, the constant in front of ℒ⁻¹.</param>
/// <param name="Poles">All poles; a complex pair as two poles, the upper member first.</param>
public sealed record ApproximateOriginal(TimeExpr Impulses, BigRational Constant, ImmutableArray<ApproximatePole> Poles)
{
    // A coefficient this much smaller than the largest one is rounding noise and is not written.
    private const double Negligible = 1e-12;

    /// <summary>f(t) for t &gt; 0, without the impulses at t = 0.</summary>
    public double Evaluate(double t)
    {
        Complex sum = Complex.Zero;
        foreach (ApproximatePole pole in Poles)
        {
            Complex exponential = Complex.Exp(pole.Value * t);
            double power = 1;
            for (int m = 0; m < pole.Coefficients.Length; m++)
            {
                sum += pole.Coefficients[m] * power * exponential;
                power *= t;
            }
        }

        return Constant.ToDouble() * sum.Real;
    }

    /// <summary>The transform of f(t) without the impulses: K·Σ cₘ·m!/(s − sₖ)^(m+1).</summary>
    public Complex Transform(Complex s)
    {
        Complex sum = Complex.Zero;
        foreach (ApproximatePole pole in Poles)
        {
            Complex inverse = Complex.One / (s - pole.Value);
            Complex power = inverse;
            double factorial = 1;
            for (int m = 0; m < pole.Coefficients.Length; m++)
            {
                factorial *= Math.Max(1, m);
                sum += pole.Coefficients[m] * factorial * power;
                power *= inverse;
            }
        }

        return Constant.ToDouble() * sum;
    }

    /// <summary>f(t) with 4 significant digits.</summary>
    public MathNode ToMathNode()
    {
        List<MathNode.SumTerm> terms = [];
        if (!Impulses.IsZero)
        {
            MathNode impulses = Impulses.ToMathNode();
            if (impulses is MathNode.Sum sum)
            {
                terms.AddRange(sum.Terms);
            }
            else
            {
                terms.Add(MathNode.Plus(impulses));
            }
        }

        double scale = Scale(Constant.ToDouble());
        foreach (ApproximatePole pole in Poles)
        {
            terms.AddRange(TermsOf(pole, Constant.ToDouble(), scale));
        }

        return ApproximateDisplay.Sum(terms);
    }

    /// <summary>The largest |factor·cₘ| over all poles: the scale for dropping noise.</summary>
    internal double Scale(double factor) => Poles.SelectMany(pole => pole.Coefficients).Select(c => Math.Abs(factor) * c.Magnitude).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The written terms of factor·Res at the pole: c·tᵐ·e^(pt) for a real pole, 2·Re for the upper member of a complex pair
    /// (tᵐ·e^(σt)(A cos ωt + B sin ωt) with A = 2·factor·Re cₘ, B = −2·factor·Im cₘ), nothing for the lower member.
    /// </summary>
    internal static IEnumerable<MathNode.SumTerm> TermsOf(ApproximatePole pole, double factor, double scale)
    {
        ArgumentNullException.ThrowIfNull(pole);
        double threshold = Negligible * scale;
        Complex p = pole.Value;
        if (p.Imaginary < 0)
        {
            yield break;
        }

        for (int m = pole.Coefficients.Length - 1; m >= 0; m--)
        {
            Complex c = pole.Coefficients[m] * factor;
            List<MathNode> time = [.. ApproximateDisplay.PowerOfT(m), .. ApproximateDisplay.Exponential(p.Real)];
            if (p.Imaginary == 0)
            {
                if (Math.Abs(c.Real) > threshold)
                {
                    yield return ApproximateDisplay.Term(c.Real, time);
                }

                continue;
            }

            double a = 2 * c.Real;
            double b = -2 * c.Imaginary;
            List<MathNode.SumTerm> waves = [];
            if (Math.Abs(a) > threshold)
            {
                waves.Add(ApproximateDisplay.Term(a, [ApproximateDisplay.Wave("cos", p.Imaginary)]));
            }

            if (Math.Abs(b) > threshold)
            {
                waves.Add(ApproximateDisplay.Term(b, [ApproximateDisplay.Wave("sin", p.Imaginary)]));
            }

            if (waves.Count == 1)
            {
                // One wave: its sign goes in front, tᵐ·e^(σt) between the number and the function.
                double only = Math.Abs(a) > threshold ? a : b;
                string name = Math.Abs(a) > threshold ? "cos" : "sin";
                yield return ApproximateDisplay.Term(only, [.. time, ApproximateDisplay.Wave(name, p.Imaginary)]);
            }
            else if (waves.Count == 2 && time.Count == 0)
            {
                yield return waves[0];
                yield return waves[1];
            }
            else if (waves.Count == 2)
            {
                yield return MathNode.Plus(MathNode.ProductOf([.. time, new MathNode.Group(MathNode.SumOf(waves))]));
            }
        }
    }
}
