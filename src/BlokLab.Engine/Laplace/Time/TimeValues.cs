// BigInteger; potem przestrzenie nazw projektu.
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// Exact values of a function of time (LTR-005): f(0⁺) and the limit for t → ∞. Numbers for plots are in
/// <see cref="Numeric.TimeSamples"/>.
/// </summary>
// Wartości funkcji czasu: w zerze i granica w nieskończoności; klasa statyczna.
public static class TimeValues
{
    /// <summary>
    /// f(0⁺): the terms without a delay with t⁰ and cos, cosh or nothing give their coefficient; sines, powers of t, delayed
    /// terms and impulses give 0.
    /// </summary>
    // f(0⁺).
    public static RationalFunction AtZero(TimeExpr function)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Wyrazy bez t, bez przesunięcia, z 1, cos albo cosh.
        return Surds.Reduce(function.Terms.OfType<TimeWave>()
            .Where(wave => wave.Delay.IsZero && wave.Power == 0 && wave.Shape is WaveShape.Plain or WaveShape.Cosine or WaveShape.HyperbolicCosine)
            .Aggregate(RationalFunction.Zero, (sum, wave) => sum + wave.Coefficient));
    }

    /// <summary>
    /// The limit for t → ∞, decided by the rates: e^(at) with a &lt; 0 vanishes, a &gt; 0 grows, a = 0 leaves a constant,
    /// a power of t (grows) or sin and cos (oscillate). Hyperbolic functions count as their two exponentials, delayed terms
    /// as the same terms started later (a delayed ramp can cancel a ramp: t − (t − 1)·1(t − 1) → 1). Impulses do not count.
    /// </summary>
    // Granica dla t → ∞.
    public static TimeLimit Limit(TimeExpr function)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Wielomian w t.
        var polynomial = new SortedDictionary<int, RationalFunction>();
        // Czy rośnie.
        bool unbounded = false;
        // Czy zależy od parametrów.
        bool unknown = false;
        // Czy drga.
        bool oscillates = false;
        // Dla każdej grupy opóźnienia…
        foreach (IGrouping<BigRational, TimeWave> group in function.Terms.OfType<TimeWave>().GroupBy(wave => wave.Delay))
        {
            // …wyrazy jako wykładnicze…
            foreach (TimeExprTerm term in TimeExpr.Of(group.SelectMany(Exponentials)).Terms)
            {
                // …fala…
                var wave = (TimeWave)term;
                // …wielomian…
                if (wave.Rate.IsZero && wave.Shape == WaveShape.Plain)
                {
                    // …dodajemy…
                    AddShiftedPower(polynomial, wave.Coefficient, wave.Power, group.Key);
                    // …dalej.
                    continue;
                }

                // …według znaku wykładnika…
                switch (SignOf(wave.Rate))
                {
                    // …nie wiadomo…
                    case null:
                        // …zależy od parametrów…
                        unknown = true;
                        // …dalej.
                        break;
                    // …dodatni…
                    case > 0:
                        // …rośnie…
                        unbounded = true;
                        // …dalej.
                        break;
                    // …zero z t…
                    case 0 when wave.Power > 0:
                        // …rośnie…
                        unbounded = true;
                        // …dalej.
                        break;
                    // …zero bez t…
                    case 0:
                        // …drga…
                        oscillates = true;
                        // …dalej.
                        break;
                }
            }
        }

        // Stała.
        RationalFunction constant = RationalFunction.Zero;
        // Dla każdej potęgi…
        foreach ((int power, RationalFunction coefficient) in polynomial)
        {
            // …uproszczony…
            RationalFunction reduced = Surds.Reduce(coefficient);
            // …niezerowa potęga t…
            if (power > 0 && !reduced.IsZero)
            {
                // …rośnie…
                unbounded = true;
            }
            // …stała…
            else if (power == 0)
            {
                // …zapisujemy.
                constant = reduced;
            }
        }

        // Rodzaj granicy.
        return unbounded ? new TimeLimit(TimeLimitKind.Unbounded, null)
            : unknown ? new TimeLimit(TimeLimitKind.DependsOnParameters, null)
            : oscillates ? new TimeLimit(TimeLimitKind.Oscillates, null)
            : new TimeLimit(TimeLimitKind.Finite, constant);
    }

    /// <summary>The exact sign of a number with at most one square root (a + b√d); null when it holds parameters.</summary>
    // Znak wartości albo null.
    public static int? SignOf(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Liczba…
        if (ParamValue.AsNumber(value) is { } number)
        {
            // …jej znak.
            return number.Sign;
        }

        // Uproszczona.
        value = Surds.Reduce(value);
        // Nie liczba z jednym pierwiastkiem…
        if (value.Variables is not [Symbol root] || Surds.RadicandOf(root) is not { } radicand || !value.Denominator.IsConstant || value.Numerator.Degree(root) > 1)
        {
            // …null.
            return null;
        }

        // Pusty słownik.
        var none = new Dictionary<Symbol, BigRational>();
        // Mianownik.
        BigRational below = RationalFunction.FromPolynomial(value.Denominator).Evaluate(none);
        // Licznik.
        RationalFunction top = RationalFunction.FromPolynomial(value.Numerator);
        // a.
        BigRational a = top.Evaluate(new Dictionary<Symbol, BigRational> { [root] = BigRational.Zero });
        // b.
        BigRational b = top.Evaluate(new Dictionary<Symbol, BigRational> { [root] = BigRational.One }) - a;
        // Znak a + b√d.
        return QuadraticSurd.Create(a / below, b / below, radicand).Sign;
    }

    // c·(t − τ)ⁿ = c·Σ C(n, k)·tᵏ·(−τ)ⁿ⁻ᵏ.
    private static void AddShiftedPower(SortedDictionary<int, RationalFunction> polynomial, RationalFunction coefficient, int power, BigRational delay)
    {
        // Dwumian.
        BigInteger binomial = BigInteger.One;
        // Dla każdej potęgi…
        for (int k = power; k >= 0; k--)
        {
            // …współczynnik…
            BigRational factor = new BigRational(binomial) * Enumerable.Repeat(-delay, power - k).Aggregate(BigRational.One, (product, x) => product * x);
            // …część…
            RationalFunction part = coefficient * ParamValue.Of(factor);
            // …dodajemy…
            polynomial[k] = polynomial.TryGetValue(k, out RationalFunction? sum) ? sum + part : part;
            // …następny dwumian.
            binomial = binomial * k / (power - k + 1);
        }
    }

    // cosh bt·e^(at) = ½e^((a + b)t) + ½e^((a − b)t), sinh with −½; other terms unchanged, all without the delay.
    private static IEnumerable<TimeWave> Exponentials(TimeWave wave)
    {
        // Nie hiperboliczna…
        if (wave.Shape is not (WaveShape.HyperbolicCosine or WaveShape.HyperbolicSine))
        {
            // …bez przesunięcia…
            yield return new TimeWave(wave.Coefficient, wave.Power, wave.Rate, wave.Shape, wave.Frequency);
            // …koniec.
            yield break;
        }

        // Połowa.
        RationalFunction half = wave.Coefficient * ParamValue.Of(new BigRational(1, 2));
        // e^((a + b)t).
        yield return new TimeWave(half, wave.Power, wave.Rate + wave.Frequency);
        // e^((a − b)t).
        yield return new TimeWave(wave.Shape == WaveShape.HyperbolicSine ? -half : half, wave.Power, wave.Rate - wave.Frequency);
    }
}
