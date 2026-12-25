// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The second form of a result with irrational real poles a ± b√d (D28, LTR-016): a pair c₁e^((a + b√d)t) + c₂e^((a − b√d)t) is
/// e^(at)((c₁ + c₂)cosh(b√d·t) + (c₁ − c₂)sinh(b√d·t)). Both forms are the same function; the main form is the sum of exponentials.
/// </summary>
// Pary e^((a ± b√d)t) zapisane jako cosh i sinh; klasa statyczna.
public static class HyperbolicForm
{
    /// <summary>The function with every pair of conjugate irrational rates written with cosh and sinh; other terms unchanged.</summary>
    // Funkcja z parami zamienionymi na cosh/sinh.
    public static TimeExpr Of(TimeExpr function)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Wyrazy.
        var waves = function.Terms.ToList();
        // Wynik.
        var result = new List<TimeExprTerm>();
        // Dopóki są wyrazy…
        while (waves.Count > 0)
        {
            // …pierwszy…
            TimeExprTerm term = waves[0];
            // …usuwamy…
            waves.RemoveAt(0);
            // …wykładniczy z pierwiastkiem…
            if (term is TimeWave { Shape: WaveShape.Plain } found && Split(found.Rate) is { } split && TimeValues.SignOf(split.Irrational) is { } sign && sign != 0)
            {
                // …sprzężony wykładnik…
                RationalFunction conjugate = Surds.Reduce(split.Rational - split.Irrational);
                // …szukamy pary…
                int index = waves.FindIndex(other => other is TimeWave { Shape: WaveShape.Plain } o && o.Power == found.Power && o.Delay == found.Delay && o.Rate == conjugate);
                // …jest…
                if (index >= 0)
                {
                    // wave has the rate a + b√d with b√d > 0, partner a − b√d.
                    var other = (TimeWave)waves[index];
                    // …usuwamy…
                    waves.RemoveAt(index);
                    // …kolejność…
                    (TimeWave wave, TimeWave partner) = sign > 0 ? (found, other) : (other, found);
                    // …części…
                    var parts = (split.Rational, Irrational: sign > 0 ? split.Irrational : Surds.Reduce(-split.Irrational));
                    // …suma współczynników…
                    RationalFunction even = Surds.Reduce(wave.Coefficient + partner.Coefficient);
                    // …różnica…
                    RationalFunction odd = Surds.Reduce(wave.Coefficient - partner.Coefficient);
                    // …cosh…
                    result.Add(new TimeWave(even, wave.Power, parts.Rational, WaveShape.HyperbolicCosine, parts.Irrational, wave.Delay));
                    // …sinh…
                    result.Add(new TimeWave(odd, wave.Power, parts.Rational, WaveShape.HyperbolicSine, parts.Irrational, wave.Delay));
                    // …dalej.
                    continue;
                }
            }

            // Bez pary: bez zmian.
            result.Add(term);
        }

        // Wynik.
        return TimeExpr.Of(result);
    }

    /// <summary>True when the function has a pair of exponentials with conjugate irrational rates.</summary>
    // Czy funkcja ma takie pary.
    public static bool HasIrrationalPair(TimeExpr function) => Of(function).Terms.OfType<TimeWave>().Any(wave => wave.Shape is WaveShape.HyperbolicCosine or WaveShape.HyperbolicSine)
        && !function.Terms.OfType<TimeWave>().Any(wave => wave.Shape is WaveShape.HyperbolicCosine or WaveShape.HyperbolicSine);

    // a + b√d → (a, b√d) for a number with one square root.
    private static (RationalFunction Rational, RationalFunction Irrational)? Split(RationalFunction rate)
    {
        // Pierwiastki.
        Symbol[] roots = [.. rate.Variables.Where(Surds.IsSurd)];
        // Nie jeden…
        if (roots.Length != 1 || rate.Variables.Count != 1)
        {
            // …null.
            return null;
        }

        // Część wymierna.
        RationalFunction rational = rate.Substitute(roots[0], RationalFunction.Zero);
        // Części.
        return (rational, Surds.Reduce(rate - rational));
    }
}
