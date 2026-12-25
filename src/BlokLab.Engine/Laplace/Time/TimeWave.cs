// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A table entry switched on at τ: <c>c·(t − τ)ⁿ·e^(a(t − τ))·f(ω(t − τ))·1(t − τ)</c> with f one of <see cref="WaveShape"/>.
/// The rate a and the frequency ω may hold parameters and roots (D26); without a delay the step 1(t) is not written.
/// </summary>
// Fala: c·tⁿ·e^(at)·kształt(ωt)·1(t − τ) (dziedziczy po TimeExprTerm).
public sealed record TimeWave : TimeExprTerm
{
    /// <summary>Creates the term; a plain term has no frequency, the others need one.</summary>
    // Konstruktor: sprawdza i upraszcza.
    public TimeWave(RationalFunction coefficient, int power, RationalFunction rate, WaveShape shape = WaveShape.Plain, RationalFunction? frequency = null, BigRational delay = default)
        : base(coefficient, delay)
    {
        // Wykładnik nie null.
        ArgumentNullException.ThrowIfNull(rate);
        // Potęga nieujemna.
        ArgumentOutOfRangeException.ThrowIfNegative(power);
        // Brak ω to 0.
        frequency ??= RationalFunction.Zero;
        // Kształt bez ω albo zwykły z ω…
        if (shape == WaveShape.Plain ? !frequency.IsZero : frequency.IsZero)
        {
            // …błąd.
            throw new ArgumentException("A sine, a cosine or a hyperbolic function needs a frequency; a plain term has no frequency.");
        }

        // Potęga.
        Power = power;
        // Wykładnik.
        Rate = Surds.Reduce(rate);
        // Kształt.
        Shape = shape;
        // ω.
        Frequency = Surds.Reduce(frequency);
    }

    /// <summary>The power of t (or of t − τ).</summary>
    // Potęga t.
    public int Power { get; }

    /// <summary>a in <c>e^(at)</c>.</summary>
    // Wykładnik e.
    public RationalFunction Rate { get; }

    /// <summary>The factor: none, cos, sin, cosh or sinh.</summary>
    // Kształt.
    public WaveShape Shape { get; }

    /// <summary>ω (b for the hyperbolic functions), zero for a plain term.</summary>
    // ω.
    public RationalFunction Frequency { get; }

    /// <summary>The same entry of the program's solutions (no delay, no hyperbolic functions).</summary>
    // Z wyrazu równań.
    public static TimeWave From(ParamTimeTerm term)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(term);
        // Kształt…
        WaveShape shape = term.Shape switch
        {
            // …sin…
            TimeShape.Sine => WaveShape.Sine,
            // …cos…
            TimeShape.Cosine => WaveShape.Cosine,
            // …zwykły.
            _ => WaveShape.Plain,
        };
        // Fala.
        return new TimeWave(term.Coefficient, term.Power, term.Rate, shape, term.Frequency);
    }

    /// <inheritdoc/>
    // Fale po impulsach.
    internal override int KindOrder => 1;

    /// <inheritdoc/>
    // Z innym współczynnikiem.
    public override TimeExprTerm WithCoefficient(RationalFunction coefficient) => new TimeWave(coefficient, Power, Rate, Shape, Frequency, Delay);

    /// <summary>
    /// d/dt of c·tⁿe^(at)f(ωt): n·c·tⁿ⁻¹e^(at)f + a·c·tⁿe^(at)f + ω·c·tⁿe^(at)f′ with sin′ = cos, cos′ = −sin, sinh′ = cosh,
    /// cosh′ = sinh. With a delay τ &gt; 0 the value g(0) jumps in at τ: + g(0)·δ(t − τ).
    /// </summary>
    // Pochodna.
    public override IEnumerable<TimeExprTerm> Differentiate()
    {
        // Wyrazy.
        var terms = new List<TimeExprTerm>();
        // Potęga t…
        if (Power > 0)
        {
            // …n·tⁿ⁻¹.
            terms.Add(new TimeWave(Coefficient * ParamValue.Of(Power), Power - 1, Rate, Shape, Frequency, Delay));
        }

        // Wykładnik…
        if (!Rate.IsZero)
        {
            // …a·…
            terms.Add(new TimeWave(Coefficient * Rate, Power, Rate, Shape, Frequency, Delay));
        }

        // Kształt…
        if (Shape != WaveShape.Plain)
        {
            // …pochodna kształtu…
            (WaveShape shape, RationalFunction sign) = Shape switch
            {
                // …sin → cos…
                WaveShape.Sine => (WaveShape.Cosine, RationalFunction.One),
                // …cos → −sin…
                WaveShape.Cosine => (WaveShape.Sine, -RationalFunction.One),
                // …sinh → cosh…
                WaveShape.HyperbolicSine => (WaveShape.HyperbolicCosine, RationalFunction.One),
                // …cosh → sinh…
                _ => (WaveShape.HyperbolicSine, RationalFunction.One),
            };
            // …ω·…
            terms.Add(new TimeWave(sign * Coefficient * Frequency, Power, Rate, shape, Frequency, Delay));
        }

        // Przesunięta z wartością w starcie…
        if (!Delay.IsZero && ValueAtStart(this) is { IsZero: false } jump)
        {
            // …impuls skoku.
            terms.Add(new TimeImpulse(jump, 0, Delay));
        }

        // Wynik.
        return terms;
    }

    /// <summary>
    /// ∫₀ᵗ: the antiderivative G minus G(0). For tⁿe^(λt): G = e^(λt)·Σₖ (−1)ᵏ·n!/(n − k)!·tⁿ⁻ᵏ/λᵏ⁺¹ (tⁿ⁺¹/(n + 1) for λ = 0);
    /// a sine or a cosine as the imaginary or real part with λ = a + jω, a hyperbolic function as two exponentials
    /// e^((a ± b)t) = e^(at)(cosh bt ± sinh bt). With a delay τ the whole integral starts at τ.
    /// </summary>
    // Całka od 0.
    public override IEnumerable<TimeExprTerm> Integrate()
    {
        // Bez przesunięcia.
        TimeWave undelayed = new(Coefficient, Power, Rate, Shape, Frequency);
        // Funkcja pierwotna.
        List<TimeWave> antiderivative = [.. undelayed.Antiderivative()];
        // Wartość w starcie.
        RationalFunction start = antiderivative.Aggregate(RationalFunction.Zero, (sum, term) => sum + ValueAtStart(term));
        // Odejmujemy ją.
        antiderivative.Add(new TimeWave(-start, 0, RationalFunction.Zero));
        // Z przesunięciem.
        return antiderivative.Select(term => new TimeWave(term.Coefficient, term.Power, term.Rate, term.Shape, term.Frequency, Delay));
    }

    // g(0) for the term without its delay: the coefficient of a term with t⁰ and cos, cosh or nothing.
    private static RationalFunction ValueAtStart(TimeWave term) =>
        term.Power == 0 && term.Shape is WaveShape.Plain or WaveShape.Cosine or WaveShape.HyperbolicCosine ? term.Coefficient : RationalFunction.Zero;

    // Funkcja pierwotna bez stałej.
    private IEnumerable<TimeWave> Antiderivative()
    {
        // Według kształtu…
        switch (Shape)
        {
            // …zwykły…
            case WaveShape.Plain:
                // …wzór na ∫tⁿe^(λt)…
                foreach ((int power, ExactPair c) in PowerTimesExponential(new ExactPair(Rate, RationalFunction.Zero)))
                {
                    // …wyraz…
                    yield return new TimeWave(Coefficient * c.Re, power, Rate);
                }

                // …dalej.
                break;
            // …cos albo sin…
            case WaveShape.Cosine or WaveShape.Sine:
                // Re or Im of e^(at)(cos ωt + j sin ωt)(X + jY): X cos − Y sin, or X sin + Y cos.
                // …zespolony wykładnik…
                foreach ((int power, ExactPair c) in PowerTimesExponential(new ExactPair(Rate, Frequency)))
                {
                    // …cos…
                    bool cosine = Shape == WaveShape.Cosine;
                    // …część…
                    yield return new TimeWave(Coefficient * c.Re, power, Rate, cosine ? WaveShape.Cosine : WaveShape.Sine, Frequency);
                    // …druga część…
                    yield return new TimeWave(Coefficient * (cosine ? -c.Im : c.Im), power, Rate, cosine ? WaveShape.Sine : WaveShape.Cosine, Frequency);
                }

                // …dalej.
                break;
            // …hiperboliczny…
            default:
                // …1/2…
                RationalFunction half = ParamValue.Of(new BigRational(1, 2));
                // …znak drugiej…
                RationalFunction lower = Shape == WaveShape.HyperbolicCosine ? half : -half;
                // …dwie wykładnicze…
                foreach ((RationalFunction weight, RationalFunction side) in new[] { (half, RationalFunction.One), (lower, -RationalFunction.One) })
                {
                    // …każda…
                    foreach ((int power, ExactPair c) in PowerTimesExponential(new ExactPair(Rate + (side * Frequency), RationalFunction.Zero)))
                    {
                        // P(t)·e^((a ± b)t) = P(t)·e^(at)(cosh bt ± sinh bt).
                        yield return new TimeWave(Coefficient * weight * c.Re, power, Rate, WaveShape.HyperbolicCosine, Frequency);
                        // …sinh.
                        yield return new TimeWave(Coefficient * weight * c.Re * side, power, Rate, WaveShape.HyperbolicSine, Frequency);
                    }
                }

                // …dalej.
                break;
        }
    }

    // ∫ tⁿe^(λt) dt = e^(λt)·Σ cₖtⁿ⁻ᵏ: the powers with their (complex) coefficients.
    private IEnumerable<(int Power, ExactPair Coefficient)> PowerTimesExponential(ExactPair lambda)
    {
        // λ = 0…
        if (lambda.IsZero)
        {
            // …tⁿ⁺¹/(n+1)…
            yield return (Power + 1, new ExactPair(ParamValue.Of(new BigRational(1, Power + 1)), RationalFunction.Zero));
            // …koniec.
            yield break;
        }

        // 1/λ.
        ExactPair inverse = lambda.Inverse();
        // Potęga.
        ExactPair power = inverse;
        // Silnia malejąca.
        BigRational falling = BigRational.One;
        // Dla każdego k…
        for (int k = 0; k <= Power; k++)
        {
            // …składnik…
            yield return (Power - k, power.Times(ParamValue.Of(k % 2 == 0 ? falling : -falling)));
            // …silnia…
            falling *= Power - k;
            // …potęga.
            power = power * inverse;
        }
    }

    /// <inheritdoc/>
    // Wyraz bez znaku jako wzór.
    public override MathNode Magnitude()
    {
        // Czynniki.
        List<MathNode> factors = [.. Factors()];
        // Przesunięty…
        if (!Delay.IsZero)
        {
            // …1(t − τ).
            factors.Add(new MathNode.Step(Argument(grouped: false)));
        }

        // Moduł.
        RationalFunction magnitude = ParamValue.Abs(Coefficient);
        // Bez czynników…
        if (factors.Count == 0)
        {
            // …liczba.
            return ParamValue.Node(magnitude);
        }

        // Nie 1…
        if (!ParamValue.IsOne(magnitude))
        {
            // …na początku.
            factors.Insert(0, ParamValue.Factor(magnitude));
        }

        // Iloczyn.
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    /// <summary>The factors after the coefficient and before the step: tⁿ, e^(at), the function.</summary>
    // Czynniki kształtu.
    internal IEnumerable<MathNode> Factors()
    {
        // Argument.
        MathNode time = Argument(grouped: true);
        // Potęga…
        if (Power > 0)
        {
            // …t albo tⁿ.
            yield return Power == 1 ? time : new MathNode.Power(time, new MathNode.Number(Power));
        }

        // Wykładnik…
        if (!Rate.IsZero)
        {
            // …e^(at).
            yield return TimeDisplay.Exponential(Rate, time);
        }

        // Kształt…
        if (Shape != WaveShape.Plain)
        {
            // …funkcja.
            yield return TimeDisplay.FunctionOf(FunctionName(Shape), Frequency, time);
        }
    }

    // Nazwa funkcji…
    private static string FunctionName(WaveShape shape) => shape switch
    {
        // …cos…
        WaveShape.Cosine => "cos",
        // …sin…
        WaveShape.Sine => "sin",
        // …cosh…
        WaveShape.HyperbolicCosine => "cosh",
        // …sinh.
        _ => "sinh",
    };
}
