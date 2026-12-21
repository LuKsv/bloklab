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
