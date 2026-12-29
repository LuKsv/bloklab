// Atrybuty null, BigInteger; potem przestrzenie nazw projektu.
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The convolution (f ∗ g)(t) = ∫₀ᵗ f(τ)g(t − τ)dτ (W9, LTR-019) in two ways: the integral, computed exactly with every term
/// written as tⁿe^(λt) with a complex λ (sin, cos, sinh and cosh as sums of exponentials), and the transform ℒ⁻¹[F(s)·G(s)].
/// Both ways must give the same function. δ(t − τ) ∗ g = g(t − τ)·1(t − τ).
/// </summary>
// Splot funkcji czasu (W9) liczony dwiema drogami; klasa statyczna.
public static class Convolution
{
    // 1/2.
    private static readonly RationalFunction Half = ParamValue.Of(new BigRational(1, 2));

    /// <summary>f ∗ g by the integral; null when a function has a delayed term other than δ(t − τ), or δ′.</summary>
    // Splot całką albo null, gdy się nie da.
    public static TimeExpr? TryOf(TimeExpr f, TimeExpr g)
    {
        // f nie null.
        ArgumentNullException.ThrowIfNull(f);
        // g nie null.
        ArgumentNullException.ThrowIfNull(g);
        // Części wyniku.
        var parts = new List<TimeExprTerm>();
        // Każdy wyraz f…
        foreach (TimeExprTerm a in f.Terms)
        {
            // …z każdym wyrazem g…
            foreach (TimeExprTerm b in g.Terms)
            {
                // …splot pary; nie da się…
                if (Pair(a, b) is not { } part)
                {
                    // …null.
                    return null;
                }

                // …dodajemy.
                parts.AddRange(part);
            }
        }

        // Wynik.
        return TimeExpr.Of(parts);
    }

    /// <summary>f ∗ g by the transform: ℒ⁻¹[F(s)·G(s)] from the table or by residues (numbers only; false for parameters or delays).</summary>
    // Splot przez transformatę: ℒ⁻¹[F·G].
    public static bool TryByTransform(TimeExpr f, TimeExpr g, [NotNullWhen(true)] out TimeExpr? result)
    {
        // f nie null.
        ArgumentNullException.ThrowIfNull(f);
        // g nie null.
        ArgumentNullException.ThrowIfNull(g);
        // Na razie brak.
        result = null;
        // Brak transformat albo opóźnienia…
        if (!PropertyTransform.TryTransform(f, out DelayedImage? first) || !PropertyTransform.TryTransform(g, out DelayedImage? second)
            || !first.Delay.IsZero || !second.Delay.IsZero)
        {
            // …nie.
            return false;
        }

        // Iloczyn transformat.
        RationalFunction product = Surds.Reduce(first.Function * second.Function);
        // Odwrotna iloczynu z tablicy, a gdy ta nie wystarcza: residua albo ułamki proste z dopełnieniem do kwadratu (s/(s² + 1)², LWZ-005).
        return TableInverse.TryOf(product, out result) || ResidueInverse.TrySolve(product, out _, out _, out result, out _) || CompletingSquare.TrySolve(product, out result);
    }

    /// <summary>ℒ⁻¹[F(s)·G(s)] „przez splot”: f = ℒ⁻¹[F], g = ℒ⁻¹[G], then f ∗ g by the integral.</summary>
    // Odwrotna iloczynu F·G przez splot oryginałów.
    public static bool TryInverseOfProduct(RationalFunction first, RationalFunction second, [NotNullWhen(true)] out TimeExpr? result)
    {
        // F nie null.
        ArgumentNullException.ThrowIfNull(first);
        // G nie null.
        ArgumentNullException.ThrowIfNull(second);
        // Na razie brak.
        result = null;
        // Brak oryginałów…
        if (!TableInverse.TryOf(first, out TimeExpr? f) || !TableInverse.TryOf(second, out TimeExpr? g))
        {
            // …nie.
            return false;
        }

        // Splot.
        result = TryOf(f, g);
        // Czy się udało.
        return result is not null;
    }

    /// <summary>
    /// The solution of „oblicz f ∗ g”: the data, the convolution integral with the substitution, its value, the second way by the
    /// transform and the check that both agree. False when one of the ways cannot be done.
    /// </summary>
    // Rozwiązanie krok po kroku (całka i transformata).
    public static bool TryExplain(TimeExpr f, TimeExpr g, [NotNullWhen(true)] out Solution? solution)
    {
        // f nie null.
        ArgumentNullException.ThrowIfNull(f);
        // g nie null.
        ArgumentNullException.ThrowIfNull(g);
        // Na razie brak.
        solution = null;
        // Któraś droga się nie udała…
        if (TryOf(f, g) is not { } integral || !TryByTransform(f, g, out TimeExpr? transform)
            || !PropertyTransform.TryTransform(f, out DelayedImage? first) || !PropertyTransform.TryTransform(g, out DelayedImage? second))
        {
            // …nie.
            return false;
        }

        // (f∗g)(t).
        MathNode convolution = MathNode.RowOf(new MathNode.Group(MathNode.ProductOf(new MathNode.Symbol("f"), new MathNode.Text("∗"), new MathNode.Symbol("g"))), new MathNode.Group(new MathNode.Symbol("t")));
        // τ.
        MathNode tau = new MathNode.Symbol("τ");
        // (t − τ).
        MathNode shifted = new MathNode.Group(MathNode.SumOf(MathNode.Plus(new MathNode.Symbol("t")), MathNode.Minus(tau)));
        // f(τ)·g(t − τ).
        MathNode integrand = MathNode.ProductOf(Grouped(Replace(f.ToMathNode(), tau)), Grouped(Replace(g.ToMathNode(), shifted)));
        // Kroki:
        var steps = new List<SolutionStep>
        {
            // …dane…
            Step(1, "Dane", "laplace.convolution.data", "Obliczamy splot dwóch funkcji czasu.",
                MathNode.EquationOf(Named("f"), f.ToMathNode()), MathNode.EquationOf(Named("g"), g.ToMathNode())),
            // …całka splotowa…
            Step(2, "Całka splotowa", "laplace.convolution.integral", "Z definicji splotu (W9) podstawiamy f(τ) i g(t − τ) i całkujemy po τ od 0 do t; t jest tu stałą.",
                MathNode.EquationOf(convolution, MathNode.RowOf(new MathNode.Text("∫₀ᵗ "), integrand, new MathNode.Text(" dτ"))),
                MathNode.EquationOf(convolution, integral.ToMathNode())),
            // …transformata…
            Step(3, "Druga droga: transformata", "laplace.convolution.transform", "Transformata splotu to iloczyn transformat (W9): ℒ[f ∗ g] = F(s)·G(s). Odwracamy iloczyn.",
                MathNode.EquationOf(MathNode.ProductOf(Image("F"), Image("G")), MathNode.ProductOf(Grouped(ForwardTransform.Image(first)), Grouped(ForwardTransform.Image(second)))),
                MathNode.EquationOf(convolution, transform.ToMathNode())),
            // …sprawdzenie.
            Step(4, "Sprawdzenie", "laplace.convolution.check", integral == transform ? "Obie drogi dają tę samą funkcję: wynik jest sprawdzony." : "Drogi dają różne wyniki: to błąd programu.",
                MathNode.EquationOf(integral.ToMathNode(), transform.ToMathNode())),
        };
        // Drogi różne…
        if (integral != transform)
        {
            // …nie (błąd programu).
            return false;
        }

        // Rozwiązanie.
        solution = new Solution("Splot funkcji", "całka splotowa i transformata", steps, MathNode.EquationOf(convolution, integral.ToMathNode()), verifiedBy: ["transformata iloczynu (W9)"]);
        // Sukces.
        return true;
    }

    // Splot pary wyrazów…
    private static IEnumerable<TimeExprTerm>? Pair(TimeExprTerm a, TimeExprTerm b) => (a, b) switch
    {
        // …impuls z falą: przesunięta fala…
        (TimeImpulse { Order: 0 } x, TimeWave y) when y.Delay.IsZero => [Delayed(y, x.Delay, x.Coefficient)],
        // …fala z impulsem…
        (TimeWave x, TimeImpulse { Order: 0 } y) when x.Delay.IsZero => [Delayed(x, y.Delay, y.Coefficient)],
        // …dwa impulsy…
        (TimeImpulse { Order: 0 } x, TimeImpulse { Order: 0 } y) => [new TimeImpulse(x.Coefficient * y.Coefficient, 0, x.Delay + y.Delay)],
        // …dwie fale…
        (TimeWave { Delay.IsZero: true } x, TimeWave { Delay.IsZero: true } y) => Waves(x, y),
        // …inne: brak.
        _ => null,
    };

    // Fala przesunięta i przemnożona.
    private static TimeWave Delayed(TimeWave wave, BigRational delay, RationalFunction factor) =>
        new(wave.Coefficient * factor, wave.Power, wave.Rate, wave.Shape, wave.Frequency, delay);

    // Σ over the exponentials of both terms of ∫₀ᵗ A·uⁿe^(λ₁u)·B·(t − u)ᵐe^(λ₂(t − u)) du, then the real part.
    private static IEnumerable<TimeExprTerm> Waves(TimeWave x, TimeWave y)
    {
        // Suma.
        var sum = new List<(ExactPair Coefficient, int Power, ExactPair Rate)>();
        // Wykładnicze pierwszego…
        foreach ((ExactPair a, int n, ExactPair first) in Exponentials(x))
        {
            // …i drugiego…
            foreach ((ExactPair b, int m, ExactPair second) in Exponentials(y))
            {
                // …μ = λ₁ − λ₂…
                ExactPair mu = first - second;
                // …dwumian…
                BigInteger binomial = BigInteger.One;
                // …dla k…
                for (int k = 0; k <= m; k++)
                {
                    // C(m, k)·t^(m−k)·(−u)ᵏ from (t − u)ᵐ.
                    ExactPair factor = (a * b).Times(ParamValue.Of(new BigRational(k % 2 == 0 ? binomial : -binomial)));
                    // …potęga u…
                    int q = n + k;
                    // …μ = 0…
                    if (mu.IsZero)
                    {
                        // …całka potęgi…
                        sum.Add((factor.Times(ParamValue.Of(new BigRational(1, q + 1))), m - k + q + 1, second));
                    }
                    // …inaczej…
                    else
                    {
                        // …1/μ…
                        ExactPair inverse = mu.Inverse();
                        // …potęga…
                        ExactPair power = inverse;
                        // …silnia malejąca…
                        BigRational falling = BigRational.One;
                        // …całkowanie przez części…
                        for (int j = 0; j <= q; j++)
                        {
                            // …składnik…
                            sum.Add((factor * power.Times(ParamValue.Of(j % 2 == 0 ? falling : -falling)), m - k + q - j, first));
                            // …ostatni…
                            if (j == q)
                            {
                                // The lower limit u = 0: −(−1)^q·q!/μ^(q+1), times e^(λ₂t)·t^(m−k).
                                sum.Add(((factor * power).Times(ParamValue.Of(q % 2 == 0 ? -falling : falling)), m - k, second));
                            }

                            // …silnia…
                            falling *= q - j;
                            // …potęga.
                            power = power * inverse;
                        }
                    }

                    // …następny dwumian.
                    binomial = binomial * (m - k) / (k + 1);
                }
            }
        }

        // Re[Z·tᵖ·e^((a + jω)t)] = tᵖe^(at)(X cos ωt − Y sin ωt).
        foreach ((ExactPair z, int p, ExactPair rate) in sum)
        {
            // Rzeczywisty wykładnik…
            if (rate.Im.IsZero)
            {
                // …zwykły wyraz…
                yield return new TimeWave(z.Re, p, rate.Re);
            }
            // …zespolony…
            else
            {
                // …cos…
                yield return new TimeWave(z.Re, p, rate.Re, WaveShape.Cosine, rate.Im);
                // …sin.
                yield return new TimeWave(-z.Im, p, rate.Re, WaveShape.Sine, rate.Im);
            }
        }
    }

    // c·tⁿe^(at)·shape as Σ Z·tⁿ·e^(λt) with complex Z and λ.
    private static IEnumerable<(ExactPair Coefficient, int Power, ExactPair Rate)> Exponentials(TimeWave wave)
    {
        // c.
        RationalFunction c = wave.Coefficient;
        // 0.
        RationalFunction zero = RationalFunction.Zero;
        // a + jω.
        ExactPair up = new(wave.Rate, wave.Frequency);
        // a − jω.
        ExactPair down = new(wave.Rate, -wave.Frequency);
        // a + ω.
        ExactPair realUp = new(wave.Rate + wave.Frequency, zero);
        // a − ω.
        ExactPair realDown = new(wave.Rate - wave.Frequency, zero);
        // c/2.
        RationalFunction half = c * Half;
        // Według kształtu…
        return wave.Shape switch
        {
            // …zwykły…
            WaveShape.Plain => [(new ExactPair(c, zero), wave.Power, new ExactPair(wave.Rate, zero))],
            // …cos…
            WaveShape.Cosine => [(new ExactPair(half, zero), wave.Power, up), (new ExactPair(half, zero), wave.Power, down)],
            // …sin…
            WaveShape.Sine => [(new ExactPair(zero, -half), wave.Power, up), (new ExactPair(zero, half), wave.Power, down)],
            // …cosh…
            WaveShape.HyperbolicCosine => [(new ExactPair(half, zero), wave.Power, realUp), (new ExactPair(half, zero), wave.Power, realDown)],
            // …sinh.
            _ => [(new ExactPair(half, zero), wave.Power, realUp), (new ExactPair(-half, zero), wave.Power, realDown)],
        };
    }

    // Zamienia t na inny argument.
    private static MathNode Replace(MathNode node, MathNode time) =>
        MathNodeMap.Map(node, leaf => leaf is MathNode.Symbol { Letter: "t", Subscript: null } ? time : null);

    // Suma w nawiasie.
    private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

    // f(t).
    private static MathNode Named(string name) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(new MathNode.Symbol("t")));

    // F(s).
    private static MathNode Image(string name) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(new MathNode.Symbol("s")));

    // Krok z tekstem i wzorami.
    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
