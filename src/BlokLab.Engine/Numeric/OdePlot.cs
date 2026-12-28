// Niezmienne tablice.
using System.Collections.Immutable;
// Liczby wymierne.
using BlokLab.Algebra;
// Kształty wyrazów w czasie.
using BlokLab.Engine.Laplace;
// Równania różniczkowe i wyrazy w czasie.
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw obliczeń przybliżonych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The data of the plot of a solution (LDZ-011): the time range from the slowest pole (5 time constants, at least 3 periods
/// of an oscillation), the exact curve, the points of the simulation, and the values f(0⁺) and f(∞).
/// </summary>
// Dane wykresu rozwiązania (klasa statyczna).
public static class OdePlot
{
    /// <summary>The number of intervals of the exact curve.</summary>
    // Liczba odcinków krzywej dokładnej.
    public const int CurvePoints = 400;

    /// <summary>The number of intervals between the points of the simulation.</summary>
    // Liczba odcinków symulacji.
    public const int SimulationPoints = 40;

    /// <summary>
    /// The end of the time axis: 5 time constants of the slowest decaying term, at least 3 periods of the slowest oscillation;
    /// 10 s when nothing decays or oscillates; null when a term has parameters.
    /// </summary>
    // Koniec osi czasu.
    public static double? EndTime(IEnumerable<ParamTimeTerm> result)
    {
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Najdłuższy czas.
        double longest = 0;
        // Każdy wyraz…
        foreach (ParamTimeTerm term in result)
        {
            // …liczby…
            if (ParamValue.AsNumber(term.Rate) is not { } rate || ParamValue.AsNumber(term.Frequency) is not { } frequency)
            {
                // …parametr: nie rysujemy.
                return null;
            }

            // Zanik: pięć stałych czasowych.
            if (rate < BigRational.Zero)
            {
                // Stała czasowa 1/|σ|.
                longest = Math.Max(longest, 5 / -rate.ToDouble());
            }

            // Drganie: trzy okresy.
            if (term.Shape != TimeShape.Plain && frequency != BigRational.Zero)
            {
                // Okres 2π/ω.
                longest = Math.Max(longest, 3 * 2 * Math.PI / Math.Abs(frequency.ToDouble()));
            }
        }

        // Bez zaniku i drgań: 10 s; rozsądne granice.
        return longest == 0 ? 10 : Math.Clamp(longest, 0.1, 10000);
    }

    /// <summary>Like the other overload for a whole solution: a delayed part adds its delay to its own time range (LRR-013).</summary>
    // Koniec osi czasu dla rozwiązania z częściami opóźnionymi.
    public static double? EndTime(OdeSolution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Część główna (pusta: bez ograniczenia).
        double? end = solution.Result.IsEmpty ? 0 : EndTime(solution.Result);
        // Każda część opóźniona…
        foreach (ShiftedPart part in solution.Shifted)
        {
            // …jej zakres po opóźnieniu.
            end = end is { } e && EndTime(part.Terms) is { } own ? Math.Max(e, part.Delay.ToDouble() + own) : null;
        }

        // Koniec (bez niczego: 10 s).
        return end is 0 ? 10 : end;
    }

    /// <summary>The exact curve of a whole solution: the main part plus every delayed part from its delay on.</summary>
    // Krzywa dokładna z częściami opóźnionymi.
    public static IReadOnlyList<(double Time, double Value)>? Curve(OdeSolution solution, double end)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Liczby: część główna i części…
        if (Numbers(solution.Result) is not { } main || solution.Shifted.Select(p => Numbers(p.Terms)).ToArray() is var parts && parts.Any(p => p is null))
        {
            // …parametry.
            return null;
        }

        // Punkty: część główna i włączone części.
        return [.. Enumerable.Range(0, CurvePoints + 1).Select(i => i * end / CurvePoints).Select(t => (t, Value(main, t)
            + solution.Shifted.Select((p, k) => t >= p.Delay.ToDouble() ? Value(parts[k]!.Value, t - p.Delay.ToDouble()) : 0).Sum()))];
    }

    /// <summary>x(∞) of a whole solution: the main part and every delayed part must have a limit.</summary>
    // Wartość końcowa z częściami opóźnionymi.
    public static double? Final(OdeSolution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Granice części.
        double?[] limits = [Final(solution.Result), .. solution.Shifted.Select(p => Final(p.Terms))];
        // Wszystkie istnieją: suma.
        return limits.All(l => l is not null) ? limits.Sum() : null;
    }

    /// <summary>The exact curve at <see cref="CurvePoints"/> + 1 evenly spaced times from 0 to <paramref name="end"/>; null with parameters.</summary>
    // Krzywa dokładna.
    public static IReadOnlyList<(double Time, double Value)>? Curve(IEnumerable<ParamTimeTerm> result, double end)
    {
        // Wyrazy jako liczby.
        if (Numbers(result) is not { } waves)
        {
            // Parametry.
            return null;
        }

        // Punkty.
        return [.. Enumerable.Range(0, CurvePoints + 1).Select(i => i * end / CurvePoints).Select(t => (t, Value(waves, t)))];
    }

    /// <summary>f(0⁺) of the result.</summary>
    // Wartość początkowa.
    public static double? Initial(IEnumerable<ParamTimeTerm> result) => Numbers(result) is { } waves ? Value(waves, 0) : null;

    /// <summary>f(∞) when every term but the constants decays (then it is the sum of the constants); otherwise null.</summary>
    // Wartość końcowa.
    public static double? Final(IEnumerable<ParamTimeTerm> result)
    {
        // Wyrazy jako liczby.
        if (Numbers(result) is not { } waves)
        {
            // Parametry.
            return null;
        }

        // Stałe: bez t, bez wykładnika, bez drgań.
        bool Constant((double C, int P, double R, TimeShape S, double W) wave) => wave.P == 0 && wave.R == 0 && wave.S == TimeShape.Plain;
        // Coś nie zanika: brak granicy.
        if (waves.Any(wave => !Constant(wave) && wave.R >= 0))
        {
            // Bez wartości końcowej.
            return null;
        }

        // Suma stałych.
        return waves.Where(Constant).Sum(wave => wave.C);
    }

    // Wartość sumy fal.
    private static double Value(ImmutableArray<(double C, int P, double R, TimeShape S, double W)> waves, double t) =>
        // c·tᵖ·e^(rt)·(sin|cos|1).
        waves.Sum(w => w.C * Math.Pow(t, w.P) * Math.Exp(w.R * t) * w.S switch { TimeShape.Sine => Math.Sin(w.W * t), TimeShape.Cosine => Math.Cos(w.W * t), _ => 1 });

    // Wyrazy jako liczby (null, gdy jest parametr).
    private static ImmutableArray<(double C, int P, double R, TimeShape S, double W)>? Numbers(IEnumerable<ParamTimeTerm> result)
    {
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Lista.
        var waves = ImmutableArray.CreateBuilder<(double, int, double, TimeShape, double)>();
        // Każdy wyraz…
        foreach (ParamTimeTerm term in result)
        {
            // …liczby…
            if (ParamValue.AsNumber(term.Coefficient) is not { } c || ParamValue.AsNumber(term.Rate) is not { } r || ParamValue.AsNumber(term.Frequency) is not { } w)
            {
                // …parametr.
                return null;
            }

            // Fala.
            waves.Add((c.ToDouble(), term.Power, r.ToDouble(), term.Shape, w.ToDouble()));
        }

        // Fale.
        return waves.ToImmutable();
    }
}
