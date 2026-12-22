using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A function of time for t ≥ 0 in the canonical form (LTR-003): a sum of table entries switched on at their delays
/// (<see cref="TimeWave"/>) and impulses (<see cref="TimeImpulse"/>), like terms combined, no zero terms, in the order of
/// <see cref="TimeTermOrder"/>. Coefficients, rates and frequencies are exact, with parameters and roots (D26). Two functions
/// written in the same canonical form are equal.
/// </summary>
public sealed class TimeExpr : IEquatable<TimeExpr>
{
    private TimeExpr(ImmutableArray<TimeExprTerm> terms) => Terms = terms;

    /// <summary>The zero function.</summary>
    public static TimeExpr Zero { get; } = new([]);

    /// <summary>The terms in the canonical order; empty for zero.</summary>
    public ImmutableArray<TimeExprTerm> Terms { get; }

    /// <summary>True for the zero function.</summary>
    public bool IsZero => Terms.IsEmpty;

    /// <summary>The canonical form of a sum of terms: like terms combined, zeros dropped, sorted.</summary>
    public static TimeExpr Of(IEnumerable<TimeExprTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var sorted = terms.Select(Normalized).Where(term => !term.Coefficient.IsZero).ToList();
        sorted.Sort(TimeTermOrder.Instance);
        var result = ImmutableArray.CreateBuilder<TimeExprTerm>();
        foreach (TimeExprTerm term in sorted)
        {
            if (result.Count > 0 && TimeTermOrder.Instance.Compare(result[^1], term) == 0)
            {
                RationalFunction sum = result[^1].Coefficient + term.Coefficient;
                if (sum.IsZero)
                {
                    result.RemoveAt(result.Count - 1);
                }
                else
                {
                    result[^1] = result[^1].WithCoefficient(sum);
                }
            }
            else
            {
                result.Add(term);
            }
        }

        return new TimeExpr(result.ToImmutable());
    }

    /// <summary>The canonical form of a sum of terms.</summary>
    public static TimeExpr Of(params TimeExprTerm[] terms) => Of(terms.AsEnumerable());

    /// <summary>A solution of the program (sum of table entries without delays) in the canonical form.</summary>
    public static TimeExpr From(IEnumerable<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        return Of(terms.Select(TimeWave.From));
    }

    /// <summary>The sum.</summary>
    public static TimeExpr operator +(TimeExpr left, TimeExpr right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return Of(left.Terms.Concat(right.Terms));
    }

    /// <summary>The opposite function.</summary>
    public static TimeExpr operator -(TimeExpr value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Times(-RationalFunction.One);
    }

    /// <summary>The difference.</summary>
    public static TimeExpr operator -(TimeExpr left, TimeExpr right) => left + (-right);

    /// <summary>Equal canonical forms.</summary>
    public static bool operator ==(TimeExpr? left, TimeExpr? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Different canonical forms.</summary>
    public static bool operator !=(TimeExpr? left, TimeExpr? right) => !(left == right);

    /// <summary>Every coefficient multiplied by a constant.</summary>
    public TimeExpr Times(RationalFunction factor)
    {
        ArgumentNullException.ThrowIfNull(factor);
        return Of(Terms.Select(term => term.WithCoefficient(term.Coefficient * factor)));
    }

    /// <summary>The derivative for t ≥ 0 (LTR-004): term by term, a jump of a delayed term at τ &gt; 0 gives c·δ(t − τ).</summary>
    public TimeExpr Derivative() => Of(Terms.SelectMany(term => term.Differentiate()));

    /// <summary>The derivative of the given order (0: the function itself).</summary>
    public TimeExpr Derivative(int order)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        TimeExpr result = this;
        for (int i = 0; i < order; i++)
        {
            result = result.Derivative();
        }

        return result;
    }

    /// <summary>The integral from 0 to t (LTR-004, W6): ∫₀ᵗ f(s) ds, zero at t = 0 unless there is an impulse at 0.</summary>
    public TimeExpr Integral() => Of(Terms.SelectMany(term => term.Integrate()));

    /// <summary>True when the function is a constant c (no t, no delay, no impulse); <paramref name="value"/> is c.</summary>
    public bool IsConstant(out RationalFunction value)
    {
        value = RationalFunction.Zero;
        if (IsZero)
        {
            return true;
        }

        if (Terms is [TimeWave { Power: 0, Shape: WaveShape.Plain, Delay.IsZero: true } wave] && wave.Rate.IsZero)
        {
            value = wave.Coefficient;
            return true;
        }

        return false;
    }

    /// <summary>
    /// The product when it is again in the table: a constant times anything, products of entries without delays
    /// (<c>t·e^(−t)</c>, <c>t·sinh 2t</c>; two sines or cosines by the product-to-sum formulas, hyperbolic functions as
    /// exponentials) and a step 1(t − τ) times a polynomial or a term already switched on at τ (<see cref="ShiftRewriting"/>).
    /// Otherwise null (e.g. 1(t − 2)·e^(−t): e^(−2) is not exact, or an impulse times a function of t).
    /// </summary>
    public TimeExpr? TryMultiply(TimeExpr other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (IsConstant(out RationalFunction left))
        {
            return other.Times(left);
        }

        if (other.IsConstant(out RationalFunction right))
        {
            return Times(right);
        }

        var product = new List<TimeExprTerm>();
        foreach (TimeExprTerm a in Terms)
        {
            foreach (TimeExprTerm b in other.Terms)
            {
                if (a is not TimeWave x || b is not TimeWave y)
                {
                    return null;
                }

                if (x.Delay.IsZero && y.Delay.IsZero)
                {
                    product.AddRange(Multiply(x, y));
                }
                else if (ShiftRewriting.TryMultiplyByStep(x, y, out IEnumerable<TimeWave>? shifted) || ShiftRewriting.TryMultiplyByStep(y, x, out shifted))
                {
                    product.AddRange(shifted);
                }
                else
                {
                    return null;
                }
            }
        }

        return Of(product);
    }

    /// <summary>
    /// The function as written by hand: terms in the canonical order, a cosine and a sine with the same e^(σt) and ω written
    /// together as <c>e^(σt)(A cos ωt + B sin ωt)</c> with A taken out (D28), e.g. <c>e^(−2t)(cos 3t + ⅔ sin 3t)</c>.
    /// </summary>
    public MathNode ToMathNode()
    {
        var parts = new List<MathNode.SumTerm>();
        for (int i = 0; i < Terms.Length; i++)
        {
            if (i + 1 < Terms.Length && Terms[i] is TimeWave cos && Terms[i + 1] is TimeWave sin && ArePair(cos, sin))
            {
                parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(cos.Coefficient), Pair(cos, sin)));
                i++;
                continue;
            }

            parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(Terms[i].Coefficient), Terms[i].Magnitude()));
        }

        MathNode sum = parts switch
        {
            [] => new MathNode.Number(BigRational.Zero),
            [{ Negative: false } single] => single.Node,
            _ => MathNode.SumOf(parts),
        };
        return Surds.Rewrite(sum);
    }

    /// <inheritdoc/>
    public bool Equals(TimeExpr? other) => other is not null && Terms.SequenceEqual(other.Terms);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as TimeExpr);

    /// <inheritdoc/>
    public override int GetHashCode() => Terms.Aggregate(Terms.Length, (hash, term) => HashCode.Combine(hash, term));

    /// <inheritdoc/>
    public override string ToString() => TextFormatter.Format(ToMathNode());

    // Two entries without delays: at most one shape directly, two sines or cosines by product-to-sum, hyperbolic as exponentials.
    private static IEnumerable<TimeExprTerm> Multiply(TimeWave x, TimeWave y)
    {
        if (x.Shape == WaveShape.Plain || y.Shape == WaveShape.Plain)
        {
            (TimeWave plain, TimeWave other) = x.Shape == WaveShape.Plain ? (x, y) : (y, x);
            return [new TimeWave(x.Coefficient * y.Coefficient, plain.Power + other.Power, plain.Rate + other.Rate, other.Shape, other.Frequency)];
        }

        if (IsHyperbolic(x) || IsHyperbolic(y))
        {
            return Exponentials(x).SelectMany(a => Exponentials(y).SelectMany(b => Multiply(a, b)));
        }

        return TimeCalculus.Product(ToTableTerm(x), ToTableTerm(y)).Select(TimeWave.From);
    }

    private static bool IsHyperbolic(TimeWave wave) => wave.Shape is WaveShape.HyperbolicSine or WaveShape.HyperbolicCosine;

    // cosh bt = ½(e^(bt) + e^(−bt)), sinh bt = ½(e^(bt) − e^(−bt)); other entries unchanged.
    private static TimeWave[] Exponentials(TimeWave wave)
    {
        if (!IsHyperbolic(wave))
        {
            return [wave];
        }

        RationalFunction half = wave.Coefficient * ParamValue.Of(new BigRational(1, 2));
        RationalFunction second = wave.Shape == WaveShape.HyperbolicSine ? -half : half;
        return
        [
            new TimeWave(half, wave.Power, wave.Rate + wave.Frequency),
            new TimeWave(second, wave.Power, wave.Rate - wave.Frequency),
        ];
    }

    private static ParamTimeTerm ToTableTerm(TimeWave wave) =>
        new(wave.Coefficient, wave.Power, wave.Rate, wave.Shape == WaveShape.Sine ? TimeShape.Sine : TimeShape.Cosine, wave.Frequency);

    // sin(−ωt) = −sin ωt, cos(−ωt) = cos ωt (and so for sinh, cosh): a numeric frequency is kept positive.
    private static TimeExprTerm Normalized(TimeExprTerm term)
    {
        if (term is not TimeWave { Shape: not WaveShape.Plain } wave || ParamValue.AsNumber(wave.Frequency) is not { Sign: < 0 })
        {
            return term;
        }

        bool odd = wave.Shape is WaveShape.Sine or WaveShape.HyperbolicSine;
        return new TimeWave(odd ? -wave.Coefficient : wave.Coefficient, wave.Power, wave.Rate, wave.Shape, -wave.Frequency, wave.Delay);
    }

    private static bool ArePair(TimeWave cos, TimeWave sin) =>
        cos is { Shape: WaveShape.Cosine, Power: 0 } && sin is { Shape: WaveShape.Sine, Power: 0 }
        && !cos.Rate.IsZero && cos.Rate == sin.Rate && cos.Frequency == sin.Frequency && cos.Delay == sin.Delay;

    // c·e^(σt)(cos ωt + k sin ωt)·1(t − τ) with c the coefficient of the cosine.
    private static MathNode Pair(TimeWave cos, TimeWave sin)
    {
        RationalFunction ratio = sin.Coefficient / cos.Coefficient;
        MathNode[] cosFactors = [.. cos.Factors()];
        MathNode[] sinFactors = [.. sin.Factors()];
        MathNode inner = MathNode.SumOf(
            new MathNode.SumTerm(false, cosFactors[^1]),
            ParamValue.Term(ratio, sinFactors[^1]));
        List<MathNode> factors = [];
        RationalFunction magnitude = ParamValue.Abs(cos.Coefficient);
        if (!ParamValue.IsOne(magnitude))
        {
            factors.Add(ParamValue.Factor(magnitude));
        }

        factors.Add(cosFactors[0]);
        factors.Add(new MathNode.Group(inner));
        if (!cos.Delay.IsZero)
        {
            factors.Add(LinearOde.ShiftedNode(cos.Delay, impulse: false));
        }

        return MathNode.ProductOf(factors);
    }
}
