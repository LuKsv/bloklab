// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A function of time for t ≥ 0 in the canonical form (LTR-003): a sum of table entries switched on at their delays
/// (<see cref="TimeWave"/>) and impulses (<see cref="TimeImpulse"/>), like terms combined, no zero terms, in the order of
/// <see cref="TimeTermOrder"/>. Coefficients, rates and frequencies are exact, with parameters and roots (D26). Two functions
/// written in the same canonical form are equal.
/// </summary>
// Funkcja czasu: posortowana suma wyrazów (niezmienna).
public sealed class TimeExpr : IEquatable<TimeExpr>
{
    // Konstruktor prywatny.
    private TimeExpr(ImmutableArray<TimeExprTerm> terms) => Terms = terms;

    /// <summary>The zero function.</summary>
    // Zero.
    public static TimeExpr Zero { get; } = new([]);

    /// <summary>The terms in the canonical order; empty for zero.</summary>
    // Wyrazy.
    public ImmutableArray<TimeExprTerm> Terms { get; }

    /// <summary>True for the zero function.</summary>
    // Czy zero.
    public bool IsZero => Terms.IsEmpty;

    /// <summary>The canonical form of a sum of terms: like terms combined, zeros dropped, sorted.</summary>
    // Suma wyrazów: porządek i łączenie podobnych.
    public static TimeExpr Of(IEnumerable<TimeExprTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Bez zer, znormalizowane.
        var sorted = terms.Select(Normalized).Where(term => !term.Coefficient.IsZero).ToList();
        // Sortowanie.
        sorted.Sort(TimeTermOrder.Instance);
        // Wynik.
        var result = ImmutableArray.CreateBuilder<TimeExprTerm>();
        // Dla każdego wyrazu…
        foreach (TimeExprTerm term in sorted)
        {
            // …podobny do poprzedniego…
            if (result.Count > 0 && TimeTermOrder.Instance.Compare(result[^1], term) == 0)
            {
                // …suma…
                RationalFunction sum = result[^1].Coefficient + term.Coefficient;
                // …zero…
                if (sum.IsZero)
                {
                    // …usuwamy…
                    result.RemoveAt(result.Count - 1);
                }
                // …inaczej…
                else
                {
                    // …nowy współczynnik.
                    result[^1] = result[^1].WithCoefficient(sum);
                }
            }
            // …inny…
            else
            {
                // …dodajemy.
                result.Add(term);
            }
        }

        // Funkcja.
        return new TimeExpr(result.ToImmutable());
    }

    /// <summary>The canonical form of a sum of terms.</summary>
    // Z wyrazów.
    public static TimeExpr Of(params TimeExprTerm[] terms) => Of(terms.AsEnumerable());

    /// <summary>A solution of the program (sum of table entries without delays) in the canonical form.</summary>
    // Z wyrazów równań.
    public static TimeExpr From(IEnumerable<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Funkcja.
        return Of(terms.Select(TimeWave.From));
    }

    /// <summary>The terms in the form of the equations (sinh and cosh as exponentials); null when the function has impulses or delays.</summary>
    // Wyrazy w postaci równań (null, gdy są impulsy albo opóźnienia).
    public ImmutableArray<ParamTimeTerm>? ToTerms()
    {
        // Same fale bez opóźnienia.
        if (Terms.Any(term => term is not TimeWave { Delay.IsZero: true }))
        {
            // Nie da się.
            return null;
        }

        // Każda fala (hiperboliczne przez wykładnicze, zwykłe bez sinusa) w postaci równań.
        return [.. Terms.Cast<TimeWave>().SelectMany(Exponentials).Select(wave => wave.Shape == WaveShape.Plain ? new ParamTimeTerm(wave.Coefficient, wave.Power, wave.Rate) : ToTableTerm(wave))];
    }

    /// <summary>The sum.</summary>
    // Suma.
    public static TimeExpr operator +(TimeExpr left, TimeExpr right)
    {
        // Lewa nie null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawa nie null.
        ArgumentNullException.ThrowIfNull(right);
        // Wynik.
        return Of(left.Terms.Concat(right.Terms));
    }

    /// <summary>The opposite function.</summary>
    // Przeciwna.
    public static TimeExpr operator -(TimeExpr value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Wynik.
        return value.Times(-RationalFunction.One);
    }

    /// <summary>The difference.</summary>
    // Różnica.
    public static TimeExpr operator -(TimeExpr left, TimeExpr right) => left + (-right);

    /// <summary>Equal canonical forms.</summary>
    // Operator ==.
    public static bool operator ==(TimeExpr? left, TimeExpr? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Different canonical forms.</summary>
    // Operator !=.
    public static bool operator !=(TimeExpr? left, TimeExpr? right) => !(left == right);

    /// <summary>Every coefficient multiplied by a constant.</summary>
    // Razy stała.
    public TimeExpr Times(RationalFunction factor)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(factor);
        // Wynik.
        return Of(Terms.Select(term => term.WithCoefficient(term.Coefficient * factor)));
    }

    /// <summary>The derivative for t ≥ 0 (LTR-004): term by term, a jump of a delayed term at τ &gt; 0 gives c·δ(t − τ).</summary>
    // Pochodna.
    public TimeExpr Derivative() => Of(Terms.SelectMany(term => term.Differentiate()));

    /// <summary>The derivative of the given order (0: the function itself).</summary>
    // Pochodna danego rzędu.
    public TimeExpr Derivative(int order)
    {
        // Rząd nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        // Start.
        TimeExpr result = this;
        // Tyle razy…
        for (int i = 0; i < order; i++)
        {
            // …pochodna.
            result = result.Derivative();
        }

        // Wynik.
        return result;
    }

    /// <summary>The integral from 0 to t (LTR-004, W6): ∫₀ᵗ f(s) ds, zero at t = 0 unless there is an impulse at 0.</summary>
    // Całka od 0.
    public TimeExpr Integral() => Of(Terms.SelectMany(term => term.Integrate()));

    /// <summary>True when the function is a constant c (no t, no delay, no impulse); <paramref name="value"/> is c.</summary>
    // Czy stała (i jaka).
    public bool IsConstant(out RationalFunction value)
    {
        // Domyślnie 0.
        value = RationalFunction.Zero;
        // Zero…
        if (IsZero)
        {
            // …tak.
            return true;
        }

        // Jeden wyraz stały…
        if (Terms is [TimeWave { Power: 0, Shape: WaveShape.Plain, Delay.IsZero: true } wave] && wave.Rate.IsZero)
        {
            // …wartość…
            value = wave.Coefficient;
            // …tak.
            return true;
        }

        // Nie.
        return false;
    }

    /// <summary>
    /// The product when it is again in the table: a constant times anything, products of entries without delays
    /// (<c>t·e^(−t)</c>, <c>t·sinh 2t</c>; two sines or cosines by the product-to-sum formulas, hyperbolic functions as
    /// exponentials) and a step 1(t − τ) times a polynomial or a term already switched on at τ (<see cref="ShiftRewriting"/>).
    /// Otherwise null (e.g. 1(t − 2)·e^(−t): e^(−2) is not exact, or an impulse times a function of t).
    /// </summary>
    // Iloczyn albo null, gdy się nie da.
    public TimeExpr? TryMultiply(TimeExpr other)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(other);
        // Lewa stała…
        if (IsConstant(out RationalFunction left))
        {
            // …skalujemy prawą.
            return other.Times(left);
        }

        // Prawa stała…
        if (other.IsConstant(out RationalFunction right))
        {
            // …skalujemy lewą.
            return Times(right);
        }

        // Iloczyn.
        var product = new List<TimeExprTerm>();
        // Każdy z każdym…
        foreach (TimeExprTerm a in Terms)
        {
            // …wyrazem…
            foreach (TimeExprTerm b in other.Terms)
            {
                // …impuls…
                if (a is not TimeWave x || b is not TimeWave y)
                {
                    // …null.
                    return null;
                }

                // …bez przesunięć…
                if (x.Delay.IsZero && y.Delay.IsZero)
                {
                    // …iloczyn.
                    product.AddRange(Multiply(x, y));
                }
                // …skok przesunięty…
                else if (ShiftRewriting.TryMultiplyByStep(x, y, out IEnumerable<TimeWave>? shifted) || ShiftRewriting.TryMultiplyByStep(y, x, out shifted))
                {
                    // …przepisany.
                    product.AddRange(shifted);
                }
                // …oba z tym samym przesunięciem: f(t − τ)1(t − τ)·g(t − τ)1(t − τ) = (fg)(t − τ)1(t − τ)…
                else if (x.Delay == y.Delay)
                {
                    // …iloczyn bez przesunięcia, potem przesunięty.
                    product.AddRange(Multiply(x, y).OfType<TimeWave>().Select(w => new TimeWave(w.Coefficient, w.Power, w.Rate, w.Shape, w.Frequency, x.Delay)));
                }
                // …inne…
                else
                {
                    // …null.
                    return null;
                }
            }
        }

        // Wynik.
        return Of(product);
    }

    /// <summary>
    /// The function as written by hand: terms in the canonical order, a cosine and a sine with the same e^(σt) and ω written
    /// together as <c>e^(σt)(A cos ωt + B sin ωt)</c> with A taken out (D28), e.g. <c>e^(−2t)(cos 3t + ⅔ sin 3t)</c>.
    /// </summary>
    // Funkcja jako wzór.
    public MathNode ToMathNode()
    {
        // Składniki.
        var parts = new List<MathNode.SumTerm>();
        // Dla każdego wyrazu…
        for (int i = 0; i < Terms.Length; i++)
        {
            // …para cos + sin…
            if (i + 1 < Terms.Length && Terms[i] is TimeWave cos && Terms[i + 1] is TimeWave sin && ArePair(cos, sin))
            {
                // …wspólny zapis…
                parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(cos.Coefficient), Pair(cos, sin)));
                // …dalej…
                i++;
                // …następny.
                continue;
            }

            // …składnik.
            parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(Terms[i].Coefficient), Terms[i].Magnitude()));
        }

        // Postać…
        MathNode sum = parts switch
        {
            // …pusta: 0…
            [] => new MathNode.Number(BigRational.Zero),
            // …jeden dodatni…
            [{ Negative: false } single] => single.Node,
            // …suma.
            _ => MathNode.SumOf(parts),
        };
        // Pierwiastki jako √.
        return Surds.Rewrite(sum);
    }

    /// <inheritdoc/>
    // Równość.
    public bool Equals(TimeExpr? other) => other is not null && Terms.SequenceEqual(other.Terms);

    /// <inheritdoc/>
    // Równość z obiektem.
    public override bool Equals(object? obj) => Equals(obj as TimeExpr);

    /// <inheritdoc/>
    // Skrót.
    public override int GetHashCode() => Terms.Aggregate(Terms.Length, (hash, term) => HashCode.Combine(hash, term));

    /// <inheritdoc/>
    // Tekst.
    public override string ToString() => TextFormatter.Format(ToMathNode());

    // Two entries without delays: at most one shape directly, two sines or cosines by product-to-sum, hyperbolic as exponentials.
    private static IEnumerable<TimeExprTerm> Multiply(TimeWave x, TimeWave y)
    {
        // Jeden zwykły…
        if (x.Shape == WaveShape.Plain || y.Shape == WaveShape.Plain)
        {
            // …zwykły i drugi…
            (TimeWave plain, TimeWave other) = x.Shape == WaveShape.Plain ? (x, y) : (y, x);
            // …iloczyn.
            return [new TimeWave(x.Coefficient * y.Coefficient, plain.Power + other.Power, plain.Rate + other.Rate, other.Shape, other.Frequency)];
        }

        // Hiperboliczne…
        if (IsHyperbolic(x) || IsHyperbolic(y))
        {
            // …przez wykładnicze.
            return Exponentials(x).SelectMany(a => Exponentials(y).SelectMany(b => Multiply(a, b)));
        }

        // Inaczej wzory na iloczyn.
        return TimeCalculus.Product(ToTableTerm(x), ToTableTerm(y)).Select(TimeWave.From);
    }

    // Czy hiperboliczna.
    private static bool IsHyperbolic(TimeWave wave) => wave.Shape is WaveShape.HyperbolicSine or WaveShape.HyperbolicCosine;

    // cosh bt = ½(e^(bt) + e^(−bt)), sinh bt = ½(e^(bt) − e^(−bt)); other entries unchanged.
    private static TimeWave[] Exponentials(TimeWave wave)
    {
        // Nie hiperboliczna…
        if (!IsHyperbolic(wave))
        {
            // …bez zmian.
            return [wave];
        }

        // Połowa.
        RationalFunction half = wave.Coefficient * ParamValue.Of(new BigRational(1, 2));
        // Znak drugiej.
        RationalFunction second = wave.Shape == WaveShape.HyperbolicSine ? -half : half;
        // Dwie wykładnicze.
        return
        [
            new TimeWave(half, wave.Power, wave.Rate + wave.Frequency),
            new TimeWave(second, wave.Power, wave.Rate - wave.Frequency),
        ];
    }

    // Wyraz w postaci równań.
    private static ParamTimeTerm ToTableTerm(TimeWave wave) =>
        new(wave.Coefficient, wave.Power, wave.Rate, wave.Shape == WaveShape.Sine ? TimeShape.Sine : TimeShape.Cosine, wave.Frequency);

    // sin(−ωt) = −sin ωt, cos(−ωt) = cos ωt (and so for sinh, cosh): a numeric frequency is kept positive.
    private static TimeExprTerm Normalized(TimeExprTerm term)
    {
        // Nie fala z liczbą ujemną…
        if (term is not TimeWave { Shape: not WaveShape.Plain } wave || ParamValue.AsNumber(wave.Frequency) is not { Sign: < 0 })
        {
            // …bez zmian.
            return term;
        }

        // Nieparzysta.
        bool odd = wave.Shape is WaveShape.Sine or WaveShape.HyperbolicSine;
        // Dodatnia częstotliwość.
        return new TimeWave(odd ? -wave.Coefficient : wave.Coefficient, wave.Power, wave.Rate, wave.Shape, -wave.Frequency, wave.Delay);
    }

    // Czy cos i sin tworzą parę.
    private static bool ArePair(TimeWave cos, TimeWave sin) =>
        cos is { Shape: WaveShape.Cosine, Power: 0 } && sin is { Shape: WaveShape.Sine, Power: 0 }
        && !cos.Rate.IsZero && cos.Rate == sin.Rate && cos.Frequency == sin.Frequency && cos.Delay == sin.Delay;

    // c·e^(σt)(cos ωt + k sin ωt)·1(t − τ) with c the coefficient of the cosine.
    private static MathNode Pair(TimeWave cos, TimeWave sin)
    {
        // k.
        RationalFunction ratio = sin.Coefficient / cos.Coefficient;
        // Czynniki cos.
        MathNode[] cosFactors = [.. cos.Factors()];
        // Czynniki sin.
        MathNode[] sinFactors = [.. sin.Factors()];
        // cos + k sin.
        MathNode inner = MathNode.SumOf(
            new MathNode.SumTerm(false, cosFactors[^1]),
            ParamValue.Term(ratio, sinFactors[^1]));
        // Czynniki.
        List<MathNode> factors = [];
        // Moduł.
        RationalFunction magnitude = ParamValue.Abs(cos.Coefficient);
        // Nie 1…
        if (!ParamValue.IsOne(magnitude))
        {
            // …dodajemy.
            factors.Add(ParamValue.Factor(magnitude));
        }

        // e^(σt).
        factors.Add(cosFactors[0]);
        // Nawias.
        factors.Add(new MathNode.Group(inner));
        // Przesunięte…
        if (!cos.Delay.IsZero)
        {
            // …1(t − τ).
            factors.Add(LinearOde.ShiftedNode(cos.Delay, impulse: false));
        }

        // Iloczyn.
        return MathNode.ProductOf(factors);
    }
}
