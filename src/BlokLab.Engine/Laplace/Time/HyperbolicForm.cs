using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The second form of a result with irrational real poles a ± b√d (D28, LTR-016): a pair c₁e^((a + b√d)t) + c₂e^((a − b√d)t) is
/// e^(at)((c₁ + c₂)cosh(b√d·t) + (c₁ − c₂)sinh(b√d·t)). Both forms are the same function; the main form is the sum of exponentials.
/// </summary>
public static class HyperbolicForm
{
    /// <summary>The function with every pair of conjugate irrational rates written with cosh and sinh; other terms unchanged.</summary>
    public static TimeExpr Of(TimeExpr function)
    {
        ArgumentNullException.ThrowIfNull(function);
        var waves = function.Terms.ToList();
        var result = new List<TimeExprTerm>();
        while (waves.Count > 0)
        {
            TimeExprTerm term = waves[0];
            waves.RemoveAt(0);
            if (term is TimeWave { Shape: WaveShape.Plain } found && Split(found.Rate) is { } split && TimeValues.SignOf(split.Irrational) is { } sign && sign != 0)
            {
                RationalFunction conjugate = Surds.Reduce(split.Rational - split.Irrational);
                int index = waves.FindIndex(other => other is TimeWave { Shape: WaveShape.Plain } o && o.Power == found.Power && o.Delay == found.Delay && o.Rate == conjugate);
                if (index >= 0)
                {
                    // wave has the rate a + b√d with b√d > 0, partner a − b√d.
                    var other = (TimeWave)waves[index];
                    waves.RemoveAt(index);
                    (TimeWave wave, TimeWave partner) = sign > 0 ? (found, other) : (other, found);
                    var parts = (split.Rational, Irrational: sign > 0 ? split.Irrational : Surds.Reduce(-split.Irrational));
                    RationalFunction even = Surds.Reduce(wave.Coefficient + partner.Coefficient);
                    RationalFunction odd = Surds.Reduce(wave.Coefficient - partner.Coefficient);
                    result.Add(new TimeWave(even, wave.Power, parts.Rational, WaveShape.HyperbolicCosine, parts.Irrational, wave.Delay));
                    result.Add(new TimeWave(odd, wave.Power, parts.Rational, WaveShape.HyperbolicSine, parts.Irrational, wave.Delay));
                    continue;
                }
            }

            result.Add(term);
        }

        return TimeExpr.Of(result);
    }

    /// <summary>True when the function has a pair of exponentials with conjugate irrational rates.</summary>
    public static bool HasIrrationalPair(TimeExpr function) => Of(function).Terms.OfType<TimeWave>().Any(wave => wave.Shape is WaveShape.HyperbolicCosine or WaveShape.HyperbolicSine)
        && !function.Terms.OfType<TimeWave>().Any(wave => wave.Shape is WaveShape.HyperbolicCosine or WaveShape.HyperbolicSine);

    // a + b√d → (a, b√d) for a number with one square root.
    private static (RationalFunction Rational, RationalFunction Irrational)? Split(RationalFunction rate)
    {
        Symbol[] roots = [.. rate.Variables.Where(Surds.IsSurd)];
        if (roots.Length != 1 || rate.Variables.Count != 1)
        {
            return null;
        }

        RationalFunction rational = rate.Substitute(roots[0], RationalFunction.Zero);
        return (rational, Surds.Reduce(rate - rational));
    }
}
