using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The convolution (f ∗ g)(t) = ∫₀ᵗ f(τ)g(t − τ)dτ (W9, LTR-019) in two ways: the integral, computed exactly with every term
/// written as tⁿe^(λt) with a complex λ (sin, cos, sinh and cosh as sums of exponentials), and the transform ℒ⁻¹[F(s)·G(s)].
/// Both ways must give the same function. δ(t − τ) ∗ g = g(t − τ)·1(t − τ).
/// </summary>
public static class Convolution
{
    private static readonly RationalFunction Half = ParamValue.Of(new BigRational(1, 2));

    /// <summary>f ∗ g by the integral; null when a function has a delayed term other than δ(t − τ), or δ′.</summary>
    public static TimeExpr? TryOf(TimeExpr f, TimeExpr g)
    {
        ArgumentNullException.ThrowIfNull(f);
        ArgumentNullException.ThrowIfNull(g);
        var parts = new List<TimeExprTerm>();
        foreach (TimeExprTerm a in f.Terms)
        {
            foreach (TimeExprTerm b in g.Terms)
            {
                if (Pair(a, b) is not { } part)
                {
                    return null;
                }

                parts.AddRange(part);
            }
        }

        return TimeExpr.Of(parts);
    }

    /// <summary>f ∗ g by the transform: ℒ⁻¹[F(s)·G(s)] (numbers only; false for parameters, delays or poles that the inverse table does not take).</summary>
    public static bool TryByTransform(TimeExpr f, TimeExpr g, [NotNullWhen(true)] out TimeExpr? result)
    {
        ArgumentNullException.ThrowIfNull(f);
        ArgumentNullException.ThrowIfNull(g);
        result = null;
        if (!PropertyTransform.TryTransform(f, out DelayedImage? first) || !PropertyTransform.TryTransform(g, out DelayedImage? second)
            || !first.Delay.IsZero || !second.Delay.IsZero)
        {
            return false;
        }

        return TryInverse(Surds.Reduce(first.Function * second.Function), out result);
    }

    /// <summary>ℒ⁻¹[F(s)·G(s)] „przez splot”: f = ℒ⁻¹[F], g = ℒ⁻¹[G], then f ∗ g by the integral.</summary>
    public static bool TryInverseOfProduct(RationalFunction first, RationalFunction second, [NotNullWhen(true)] out TimeExpr? result)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        result = null;
        if (!TryInverse(first, out TimeExpr? f) || !TryInverse(second, out TimeExpr? g))
        {
            return false;
        }

        result = TryOf(f, g);
        return result is not null;
    }

    /// <summary>
    /// The solution of „oblicz f ∗ g”: the data, the convolution integral with the substitution, its value, the second way by the
    /// transform and the check that both agree. False when one of the ways cannot be done.
    /// </summary>
    public static bool TryExplain(TimeExpr f, TimeExpr g, [NotNullWhen(true)] out Solution? solution)
    {
        ArgumentNullException.ThrowIfNull(f);
        ArgumentNullException.ThrowIfNull(g);
        solution = null;
        if (TryOf(f, g) is not { } integral || !TryByTransform(f, g, out TimeExpr? transform)
            || !PropertyTransform.TryTransform(f, out DelayedImage? first) || !PropertyTransform.TryTransform(g, out DelayedImage? second))
        {
            return false;
        }

        MathNode convolution = MathNode.RowOf(new MathNode.Group(MathNode.ProductOf(new MathNode.Symbol("f"), new MathNode.Text("∗"), new MathNode.Symbol("g"))), new MathNode.Group(new MathNode.Symbol("t")));
        MathNode tau = new MathNode.Symbol("τ");
        MathNode shifted = new MathNode.Group(MathNode.SumOf(MathNode.Plus(new MathNode.Symbol("t")), MathNode.Minus(tau)));
        MathNode integrand = MathNode.ProductOf(Grouped(Replace(f.ToMathNode(), tau)), Grouped(Replace(g.ToMathNode(), shifted)));
        var steps = new List<SolutionStep>
        {
            Step(1, "Dane", "laplace.convolution.data", "Obliczamy splot dwóch funkcji czasu.",
                MathNode.EquationOf(Named("f"), f.ToMathNode()), MathNode.EquationOf(Named("g"), g.ToMathNode())),
            Step(2, "Całka splotowa", "laplace.convolution.integral", "Z definicji splotu (W9) podstawiamy f(τ) i g(t − τ) i całkujemy po τ od 0 do t; t jest tu stałą.",
                MathNode.EquationOf(convolution, MathNode.RowOf(new MathNode.Text("∫₀ᵗ "), integrand, new MathNode.Text(" dτ"))),
                MathNode.EquationOf(convolution, integral.ToMathNode())),
            Step(3, "Druga droga: transformata", "laplace.convolution.transform", "Transformata splotu to iloczyn transformat (W9): ℒ[f ∗ g] = F(s)·G(s). Odwracamy iloczyn.",
                MathNode.EquationOf(MathNode.ProductOf(Image("F"), Image("G")), MathNode.ProductOf(Grouped(ForwardTransform.Image(first)), Grouped(ForwardTransform.Image(second)))),
                MathNode.EquationOf(convolution, transform.ToMathNode())),
            Step(4, "Sprawdzenie", "laplace.convolution.check", integral == transform ? "Obie drogi dają tę samą funkcję: wynik jest sprawdzony." : "Drogi dają różne wyniki: to błąd programu.",
                MathNode.EquationOf(integral.ToMathNode(), transform.ToMathNode())),
        };
        if (integral != transform)
        {
            return false;
        }

        solution = new Solution("Splot funkcji", "całka splotowa i transformata", steps, MathNode.EquationOf(convolution, integral.ToMathNode()), verifiedBy: ["transformata iloczynu (W9)"]);
        return true;
    }

    private static IEnumerable<TimeExprTerm>? Pair(TimeExprTerm a, TimeExprTerm b) => (a, b) switch
    {
        (TimeImpulse { Order: 0 } x, TimeWave y) when y.Delay.IsZero => [Delayed(y, x.Delay, x.Coefficient)],
        (TimeWave x, TimeImpulse { Order: 0 } y) when x.Delay.IsZero => [Delayed(x, y.Delay, y.Coefficient)],
        (TimeImpulse { Order: 0 } x, TimeImpulse { Order: 0 } y) => [new TimeImpulse(x.Coefficient * y.Coefficient, 0, x.Delay + y.Delay)],
        (TimeWave { Delay.IsZero: true } x, TimeWave { Delay.IsZero: true } y) => Waves(x, y),
        _ => null,
    };

    private static TimeWave Delayed(TimeWave wave, BigRational delay, RationalFunction factor) =>
        new(wave.Coefficient * factor, wave.Power, wave.Rate, wave.Shape, wave.Frequency, delay);

    // Σ over the exponentials of both terms of ∫₀ᵗ A·uⁿe^(λ₁u)·B·(t − u)ᵐe^(λ₂(t − u)) du, then the real part.
    private static IEnumerable<TimeExprTerm> Waves(TimeWave x, TimeWave y)
    {
        var sum = new List<(ExactPair Coefficient, int Power, ExactPair Rate)>();
        foreach ((ExactPair a, int n, ExactPair first) in Exponentials(x))
        {
            foreach ((ExactPair b, int m, ExactPair second) in Exponentials(y))
            {
                ExactPair mu = first - second;
                BigInteger binomial = BigInteger.One;
                for (int k = 0; k <= m; k++)
                {
                    // C(m, k)·t^(m−k)·(−u)ᵏ from (t − u)ᵐ.
                    ExactPair factor = (a * b).Times(ParamValue.Of(new BigRational(k % 2 == 0 ? binomial : -binomial)));
                    int q = n + k;
                    if (mu.IsZero)
                    {
                        sum.Add((factor.Times(ParamValue.Of(new BigRational(1, q + 1))), m - k + q + 1, second));
                    }
                    else
                    {
                        ExactPair inverse = mu.Inverse();
                        ExactPair power = inverse;
                        BigRational falling = BigRational.One;
                        for (int j = 0; j <= q; j++)
                        {
                            sum.Add((factor * power.Times(ParamValue.Of(j % 2 == 0 ? falling : -falling)), m - k + q - j, first));
                            if (j == q)
                            {
                                // The lower limit u = 0: −(−1)^q·q!/μ^(q+1), times e^(λ₂t)·t^(m−k).
                                sum.Add(((factor * power).Times(ParamValue.Of(q % 2 == 0 ? -falling : falling)), m - k, second));
                            }

                            falling *= q - j;
                            power = power * inverse;
                        }
                    }

                    binomial = binomial * (m - k) / (k + 1);
                }
            }
        }

        // Re[Z·tᵖ·e^((a + jω)t)] = tᵖe^(at)(X cos ωt − Y sin ωt).
        foreach ((ExactPair z, int p, ExactPair rate) in sum)
        {
            if (rate.Im.IsZero)
            {
                yield return new TimeWave(z.Re, p, rate.Re);
            }
            else
            {
                yield return new TimeWave(z.Re, p, rate.Re, WaveShape.Cosine, rate.Im);
                yield return new TimeWave(-z.Im, p, rate.Re, WaveShape.Sine, rate.Im);
            }
        }
    }

    // c·tⁿe^(at)·shape as Σ Z·tⁿ·e^(λt) with complex Z and λ.
    private static IEnumerable<(ExactPair Coefficient, int Power, ExactPair Rate)> Exponentials(TimeWave wave)
    {
        RationalFunction c = wave.Coefficient;
        RationalFunction zero = RationalFunction.Zero;
        ExactPair up = new(wave.Rate, wave.Frequency);
        ExactPair down = new(wave.Rate, -wave.Frequency);
        ExactPair realUp = new(wave.Rate + wave.Frequency, zero);
        ExactPair realDown = new(wave.Rate - wave.Frequency, zero);
        RationalFunction half = c * Half;
        return wave.Shape switch
        {
            WaveShape.Plain => [(new ExactPair(c, zero), wave.Power, new ExactPair(wave.Rate, zero))],
            WaveShape.Cosine => [(new ExactPair(half, zero), wave.Power, up), (new ExactPair(half, zero), wave.Power, down)],
            WaveShape.Sine => [(new ExactPair(zero, -half), wave.Power, up), (new ExactPair(zero, half), wave.Power, down)],
            WaveShape.HyperbolicCosine => [(new ExactPair(half, zero), wave.Power, realUp), (new ExactPair(half, zero), wave.Power, realDown)],
            _ => [(new ExactPair(half, zero), wave.Power, realUp), (new ExactPair(-half, zero), wave.Power, realDown)],
        };
    }

    private static bool TryInverse(RationalFunction function, [NotNullWhen(true)] out TimeExpr? result)
    {
        result = null;
        if (function.Variables.Any(symbol => symbol != Symbol.S))
        {
            return false;
        }

        try
        {
            TimeFunction inverse = InverseLaplace.Of(function);
            result = TimeExpr.Of(inverse.Terms.Select(term => new TimeWave(
                ParamValue.Of(term.Coefficient), term.Power, ParamValue.Of(term.Rate),
                term.Shape switch { TimeShape.Sine => WaveShape.Sine, TimeShape.Cosine => WaveShape.Cosine, _ => WaveShape.Plain },
                ParamValue.Of(term.Frequency))));
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static MathNode Replace(MathNode node, MathNode time) =>
        MathNodeMap.Map(node, leaf => leaf is MathNode.Symbol { Letter: "t", Subscript: null } ? time : null);

    private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

    private static MathNode Named(string name) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(new MathNode.Symbol("t")));

    private static MathNode Image(string name) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(new MathNode.Symbol("s")));

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
