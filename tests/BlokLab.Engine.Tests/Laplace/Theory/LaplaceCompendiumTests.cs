using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Laplace.Theory;

/// <summary>
/// The formulas of the compendium checked by the engine (LWZ-012), with a fixed seed: every entry T1…T20 against the
/// definition (a numeric integral) for several random parameters, and every property W1…W12 on random functions of the model.
/// A wrong formula of the table or a property without its check breaks the test.
/// </summary>
[Collection(PerfCollection.Name)]
public sealed class LaplaceCompendiumTests
{
    private const int ParameterSets = 3;
    private const int Cases = 25;

    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);
    private static readonly BigRational[] Points = [3, new(9, 2), 6];

    private static RationalFunction N(BigRational value) => RationalFunction.Constant(value);

    private static T Pick<T>(Random random, params T[] values) => values[random.Next(values.Length)];

    private static double At(RationalFunction function, BigRational s) => function.Evaluate(new Dictionary<Symbol, BigRational> { [Symbol.S] = s }).ToDouble();

    private static double Value(RationalFunction number) => TimeSamples.Number(number);

    private static void Close(double expected, double actual, string what, double tolerance = 1e-6) =>
        Assert.True(Math.Abs(expected - actual) <= tolerance * (1 + Math.Abs(expected)), $"{what}: oczekiwane {expected}, jest {actual}");

    private static bool Same(RationalFunction left, RationalFunction right) => Surds.Reduce(left - right).IsZero;

    // ∫ g(t) dt from a to b by Simpson's rule.
    private static double Integral(Func<double, double> g, double a, double b, int steps = 6000)
    {
        double h = (b - a) / steps;
        double sum = g(a) + g(b);
        for (int k = 1; k < steps; k++)
        {
            sum += g(a + (k * h)) * (k % 2 == 1 ? 4 : 2);
        }

        return sum * h / 3;
    }

    // ∫ f(t)e^(−st) dt from the start of the original to far enough.
    private static double Definition(TimeExpr f, double s, double start = 0) =>
        Integral(t => TimeSamples.ValueAt(f, t) * Math.Exp(-s * t), start + 1e-12, start + 40);

    private static RationalFunction Image(TimeExpr f)
    {
        Assert.True(PropertyTransform.TryTransform(f, out DelayedImage? image), $"brak transformaty {f}");
        Assert.True(image.Delay.IsZero, $"{f} ma opóźnienie");
        return image.Function;
    }

    private static TimeWave Wave(TimeWave wave, RationalFunction? coefficient = null, int? power = null, RationalFunction? rate = null, RationalFunction? frequency = null, BigRational? delay = null) =>
        new(coefficient ?? wave.Coefficient, power ?? wave.Power, rate ?? wave.Rate, wave.Shape, wave.Shape == WaveShape.Plain ? null : frequency ?? wave.Frequency, delay ?? wave.Delay);

    private static TimeExpr Map(TimeExpr f, Func<TimeWave, TimeWave> change) => TimeExpr.Of(f.Terms.Cast<TimeWave>().Select(change));

    // A random function of the model: up to three terms c·tⁿ·e^(rt)·(1, sin ωt, cos ωt), r ≤ 0 unless said otherwise.
    private static TimeExpr RandomFunction(Random random, bool decaying = false)
    {
        var terms = new List<TimeWave>();
        int count = random.Next(1, 4);
        for (int i = 0; i < count; i++)
        {
            WaveShape shape = Pick(random, WaveShape.Plain, WaveShape.Sine, WaveShape.Cosine);
            BigRational rate = decaying ? Pick<BigRational>(random, -1, -2, new(-1, 2), -3) : Pick<BigRational>(random, 0, -1, -2, new(-1, 2), new(1, 2));
            BigRational coefficient = new(Pick(random, -3, -2, -1, 1, 2, 3), Pick(random, 1, 1, 2));
            terms.Add(new TimeWave(N(coefficient), random.Next(0, 2), N(rate), shape, shape == WaveShape.Plain ? null : N(random.Next(1, 4))));
        }

        TimeExpr function = TimeExpr.Of(terms);
        return function.IsZero ? TimeExpr.Of(new TimeWave(N(1), 0, N(-1))) : function;
    }

    // The original of the entry with random parameters, or null for an impulse (checked by a narrow pulse).
    private static (TimeExpr? Original, TableParameter[] Parameters, double Delay) Entry(int number, Random random)
    {
        BigRational a = Pick<BigRational>(random, -2, new(-3, 2), -1, new(-1, 2), 0, new(1, 2));
        BigRational b = Pick<BigRational>(random, new(1, 2), 1, new(3, 4));
        BigRational omega = Pick<BigRational>(random, new(1, 2), 1, 2, 3);
        BigRational tau = Pick<BigRational>(random, new(1, 2), 1, 2);
        int n = random.Next(2, 5);
        TableParameter A = new("a", N(a));
        TableParameter B = new("b", N(b));
        TableParameter W = new("ω", N(omega));
        TableParameter T = new("τ", N(tau));
        TableParameter P = new("n", N(n));
        TimeWave Plain(int power, BigRational rate, BigRational delay = default) => new(N(1), power, N(rate), WaveShape.Plain, null, delay);
        TimeWave Shape(WaveShape shape, BigRational frequency, int power = 0, BigRational rate = default) => new(N(1), power, N(rate), shape, N(frequency));
        double delay = tau.ToDouble();
        return number switch
        {
            1 => (null, [], 0),
            2 => (TimeExpr.Of(Plain(0, 0)), [], 0),
            3 => (TimeExpr.Of(Plain(1, 0)), [], 0),
            4 => (TimeExpr.Of(Plain(n, 0)), [P], 0),
            5 => (TimeExpr.Of(Plain(0, a)), [A], 0),
            6 => (TimeExpr.Of(Plain(n, a)), [P, A], 0),
            7 => (TimeExpr.Of(Shape(WaveShape.Sine, omega)), [W], 0),
            8 => (TimeExpr.Of(Shape(WaveShape.Cosine, omega)), [W], 0),
            9 => (TimeExpr.Of(Shape(WaveShape.Sine, omega, rate: a)), [A, W], 0),
            10 => (TimeExpr.Of(Shape(WaveShape.Cosine, omega, rate: a)), [A, W], 0),
            11 => (TimeExpr.Of(Shape(WaveShape.HyperbolicSine, b)), [B], 0),
            12 => (TimeExpr.Of(Shape(WaveShape.HyperbolicCosine, b)), [B], 0),
            13 => (TimeExpr.Of(Shape(WaveShape.Sine, omega, power: 1)), [W], 0),
            14 => (TimeExpr.Of(Shape(WaveShape.Cosine, omega, power: 1)), [W], 0),
            15 => (TimeExpr.Of(Plain(0, 0, tau)), [T], delay),
            16 => (null, [T], delay),
            17 => (TimeExpr.Of(Shape(WaveShape.Sine, omega), new TimeWave(N(-omega), 1, N(0), WaveShape.Cosine, N(omega))), [W], 0),
            18 => (TimeExpr.Of(Shape(WaveShape.HyperbolicSine, b, rate: a)), [A, B], 0),
            19 => (TimeExpr.Of(Shape(WaveShape.HyperbolicCosine, b, rate: a)), [A, B], 0),
            20 => a == b ? Entry(number, random) : (TimeExpr.Of(new TimeWave(N(1 / (a - b)), 0, N(a)), new TimeWave(N(-1 / (a - b)), 0, N(b))), [A, B], 0),
            _ => throw new ArgumentOutOfRangeException(nameof(number), "Pozycja bez sprawdzenia w teście."),
        };
    }

    [Fact]
    public void EveryEntryOfTheTable_AgreesWithTheDefinition_ForSeveralParameters()
    {
        var random = new Random(41_000);
        foreach (LaplaceTableEntry entry in LaplaceTable.Entries)
        {
            for (int set = 0; set < ParameterSets; set++)
            {
                (TimeExpr? original, TableParameter[] parameters, double delay) = Entry(entry.Number, random);
                RationalFunction transform = LaplaceTable.TransformOf(entry.Number, parameters);
                string what = $"{entry.Label} ({string.Join(", ", parameters.Select(p => $"{p.Name} = {p.Value}"))})";
                foreach (BigRational point in Points)
                {
                    double s = point.ToDouble();
                    double table = At(transform, point) * Math.Exp(-delay * s);
                    // An impulse: the definition with a pulse of width ε and area 1 at τ.
                    const double Width = 1e-5;
                    double definition = original is null
                        ? (Math.Exp(-s * delay) - Math.Exp(-s * (delay + Width))) / (s * Width)
                        : Definition(original, s, delay);
                    Close(definition, table, $"{what}, s = {s}", original is null ? 1e-4 : 1e-6);
                }
            }
        }
    }

    // The checks of the properties by their numbers.
    private static readonly Dictionary<int, Action<Random>> PropertyChecks = new()
    {
        [1] = Linearity,
        [2] = ShiftInS,
        [3] = TimeShift,
        [4] = Scale,
        [5] = DerivativeOfTheOriginal,
        [6] = IntegralOfTheOriginal,
        [7] = MultiplicationByT,
        [8] = DivisionByT,
        [9] = TheConvolution,
        [10] = InitialValue,
        [11] = FinalValue,
        [12] = Periodic,
    };

    [Fact]
    public void EveryPropertyOfTheCompendium_HasACheck()
    {
        Assert.Equal(LaplaceProperties.Entries.Select(entry => entry.Number), PropertyChecks.Keys.Order());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    public void TheProperty_HoldsForRandomFunctions(int number)
    {
        for (int i = 0; i < Cases; i++)
        {
            int seed = 42_000 + (100 * number) + i;
            try
            {
                PropertyChecks[number](new Random(seed));
            }
            catch (Exception error) when (error is Xunit.Sdk.XunitException)
            {
                throw new Xunit.Sdk.XunitException($"{LaplaceProperties.Entry(number).Label}, ziarno {seed}: {error.Message}");
            }
        }
    }

    // W1: ℒ[αf + βg] = αF + βG.
    private static void Linearity(Random random)
    {
        (TimeExpr f, TimeExpr g) = (RandomFunction(random), RandomFunction(random));
        (BigRational alpha, BigRational beta) = (Pick<BigRational>(random, -2, new(1, 2), 3), Pick<BigRational>(random, -1, 2, new(-3, 2)));
        TimeExpr sum = Map(f, wave => Wave(wave, coefficient: wave.Coefficient * alpha)) + Map(g, wave => Wave(wave, coefficient: wave.Coefficient * beta));
        if (!sum.IsZero)
        {
            Assert.True(Same(Image(sum), (alpha * Image(f)) + (beta * Image(g))), $"f = {f}, g = {g}");
        }
    }

    // W2: ℒ[e^(at)f] = F(s − a).
    private static void ShiftInS(Random random)
    {
        TimeExpr f = RandomFunction(random);
        BigRational a = Pick<BigRational>(random, -2, -1, new(1, 2), 1);
        TimeExpr damped = Map(f, wave => Wave(wave, rate: wave.Rate + a));
        Assert.True(Same(Image(damped), Image(f).Substitute(Symbol.S, S - a)), $"f = {f}, a = {a}");
    }

    // W3: ℒ[f(t − τ)1(t − τ)] = e^(−τs)F(s), with the definition.
    private static void TimeShift(Random random)
    {
        TimeExpr f = RandomFunction(random);
        BigRational tau = Pick<BigRational>(random, new(1, 2), 1, 2);
        TimeExpr delayed = Map(f, wave => Wave(wave, delay: tau));
        Assert.True(PropertyTransform.TryTransform(delayed, out DelayedImage? image), $"brak transformaty {delayed}");
        Assert.Equal(tau, image.Delay);
        foreach (BigRational point in Points)
        {
            Close(Definition(delayed, point.ToDouble(), tau.ToDouble()), Math.Exp(-tau.ToDouble() * point.ToDouble()) * At(Image(f), point), $"f = {f}, τ = {tau}");
        }
    }

    // W4: ℒ[f(at)] = (1/a)F(s/a), a > 0.
    private static void Scale(Random random)
    {
        TimeExpr f = RandomFunction(random);
        BigRational a = Pick<BigRational>(random, new(1, 2), 2, 3);
        TimeExpr scaled = Map(f, wave => Wave(wave, coefficient: wave.Coefficient * N(a).Pow(wave.Power), rate: wave.Rate * a, frequency: wave.Frequency * a));
        foreach (BigRational point in Points)
        {
            Assert.Equal(At(Image(f), point / a) / a.ToDouble(), At(Image(scaled), point), 12);
        }
    }

    // W5: ℒ[f′] = sF − f(0⁺) and ℒ[f″] = s²F − sf(0⁺) − f′(0⁺).
    private static void DerivativeOfTheOriginal(Random random)
    {
        TimeExpr f = RandomFunction(random);
        RationalFunction F = Image(f);
        RationalFunction f0 = TimeCalculus.ValueAtZero(f.ToTerms()!.Value);
        RationalFunction f1 = TimeCalculus.ValueAtZero(f.Derivative().ToTerms()!.Value);
        TimeExpr first = f.Derivative();
        TimeExpr second = f.Derivative(2);
        Assert.True(Same(first.IsZero ? RationalFunction.Zero : Image(first), (S * F) - f0), $"f = {f}: ℒ[f′]");
        Assert.True(Same(second.IsZero ? RationalFunction.Zero : Image(second), (S * S * F) - (S * f0) - f1), $"f = {f}: ℒ[f″]");
    }

    // W6: ℒ[∫₀ᵗ f(u)du] = F/s: the original of F/s is the integral of f, computed numerically.
    private static void IntegralOfTheOriginal(Random random)
    {
        TimeExpr f = RandomFunction(random);
        Assert.True(DelayedInverse.TrySolve([new DelayedImage(Image(f) / S, BigRational.Zero)], out TimeExpr? g, out string? message), message);
        foreach (double t in new[] { 0.5, 1.0, 2.0 })
        {
            Close(Integral(u => TimeSamples.ValueAt(f, u), 0, t, 2000), TimeSamples.ValueAt(g, t), $"f = {f}, t = {t}");
        }
    }

    // W7: ℒ[t·f] = −F′(s) and ℒ[t²·f] = F″(s), the derivatives by central differences.
    private static void MultiplicationByT(Random random)
    {
        TimeExpr f = RandomFunction(random);
        RationalFunction F = Image(f);
        TimeExpr once = Map(f, wave => Wave(wave, power: wave.Power + 1));
        TimeExpr twice = Map(f, wave => Wave(wave, power: wave.Power + 2));
        BigRational h = new(1, 1000);
        foreach (BigRational point in Points)
        {
            double first = (At(F, point + h) - At(F, point - h)) / (2 * h.ToDouble());
            double second = (At(F, point + h) - (2 * At(F, point)) + At(F, point - h)) / (h.ToDouble() * h.ToDouble());
            Close(-first, At(Image(once), point), $"f = {f}: ℒ[t·f]", 1e-5);
            Close(second, At(Image(twice), point), $"f = {f}: ℒ[t²·f]", 1e-4);
        }
    }

    // W8: ℒ[f(t)/t] = ∫ₛ^∞ F(u)du for f(0⁺) = 0, both sides numerically (u = s + v/(1 − v)).
    private static void DivisionByT(Random random)
    {
        BigRational a = Pick<BigRational>(random, -1, new(-1, 2), 0);
        BigRational b = Pick<BigRational>(random, -2, -3, new(-5, 2));
        TimeExpr f = random.Next(2) == 0
            ? TimeExpr.Of(new TimeWave(N(1), 0, N(a)), new TimeWave(N(-1), 0, N(b)))
            : TimeExpr.Of(new TimeWave(N(1), 0, N(b), WaveShape.Sine, N(random.Next(1, 4))));
        RationalFunction F = Image(f);
        foreach (BigRational point in Points)
        {
            double s = point.ToDouble();
            double left = Integral(t => TimeSamples.ValueAt(f, t) / t * Math.Exp(-s * t), 1e-9, 40, 8000);
            double right = Integral(v => v >= 1 ? 0 : At(F, new BigRational((long)((s + (v / (1 - v))) * 1e9), 1_000_000_000)) / ((1 - v) * (1 - v)), 0, 1 - 1e-6, 2000);
            Close(left, right, $"f = {f}, s = {s}", 1e-4);
        }
    }

    // W9: ℒ[f∗g] = F·G, the convolution by the integral.
    private static void TheConvolution(Random random)
    {
        (TimeExpr f, TimeExpr g) = (RandomFunction(random), RandomFunction(random));
        TimeExpr? convolution = Convolution.TryOf(f, g);
        Assert.True(convolution is not null, $"splot {f} ∗ {g} nie wyszedł");
        Assert.True(Same(convolution.IsZero ? RationalFunction.Zero : Image(convolution), Image(f) * Image(g)), $"f = {f}, g = {g}");
    }

    // W10: f(0⁺) = lim sF(s) for s → ∞.
    private static void InitialValue(Random random)
    {
        TimeExpr f = RandomFunction(random);
        double limit = At(S * Image(f), new BigRational(1_000_000_000));
        Close(Value(TimeCalculus.ValueAtZero(f.ToTerms()!.Value)), limit, $"f = {f}", 1e-6);
    }

    // W11: lim f(t) = lim sF(s) for s → 0 when the poles of sF(s) have Re < 0: a constant plus decaying terms.
    private static void FinalValue(Random random)
    {
        BigRational constant = Pick<BigRational>(random, -2, new(1, 2), 3, 0);
        TimeExpr f = RandomFunction(random, decaying: true) + (constant.IsZero ? TimeExpr.Zero : TimeExpr.Of(new TimeWave(N(constant), 0, N(0))));
        double limit = At(S * Image(f), new BigRational(1, 1_000_000_000));
        Close(constant.ToDouble(), limit, $"f = {f}", 1e-6);
        Close(constant.ToDouble(), TimeSamples.ValueAt(f, 60), $"f = {f}: f(60)", 1e-6);
    }

    // W12: a periodic original (sin ωt + c·cos kωt, T = 2π/ω): F = ∫₀ᵀ f e^(−st)dt / (1 − e^(−sT)).
    private static void Periodic(Random random)
    {
        BigRational omega = Pick<BigRational>(random, 1, 2, 3);
        int k = random.Next(1, 4);
        TimeExpr f = TimeExpr.Of(new TimeWave(N(1), 0, N(0), WaveShape.Sine, N(omega)), new TimeWave(N(Pick(random, -2, 1, 3)), 0, N(0), WaveShape.Cosine, N(k * omega)));
        double period = 2 * Math.PI / omega.ToDouble();
        foreach (BigRational point in Points)
        {
            double s = point.ToDouble();
            double onePeriod = Integral(t => TimeSamples.ValueAt(f, t) * Math.Exp(-s * t), 0, period);
            Close(onePeriod / (1 - Math.Exp(-s * period)), At(Image(f), point), $"f = {f}, s = {s}");
        }
    }
}
