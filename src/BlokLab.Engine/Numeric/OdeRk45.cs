// Funkcje wymierne (współczynniki równania).
using BlokLab.Algebra;
// Kształty wyrazów w czasie.
using BlokLab.Engine.Laplace;
// Równania różniczkowe i wyrazy w czasie.
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw obliczeń przybliżonych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The third method for an equation (LRR-010): the equation as a first-order system, integrated by the Dormand–Prince
/// pair RK5(4) with error control, and compared with the exact result at evenly spaced points (relative error).
/// </summary>
// Symulacja RK45 (klasa statyczna).
public static class OdeRk45
{
    /// <summary>The relative threshold of agreement with the exact result.</summary>
    // Próg zgodności (względny).
    public const double Threshold = 1e-8;

    /// <summary>
    /// The most steps (accepted and rejected) of one simulation (LRR-022); a stiff equation that needs more is not simulated
    /// (null), so the check takes a bounded time.
    /// </summary>
    // Limit kroków jednej symulacji.
    public const int MaxSteps = 20_000;

    // Tolerancja względna kroku.
    private const double RelativeTolerance = 1e-12;

    // Tolerancja bezwzględna kroku.
    private const double AbsoluteTolerance = 1e-14;

    // Współczynniki Dormanda–Prince’a: węzły c.
    private static readonly double[] C = [0, 1.0 / 5, 3.0 / 10, 4.0 / 5, 8.0 / 9, 1, 1];

    // Macierz a (dolny trójkąt).
    private static readonly double[][] A =
    [
        // Etap 1.
        [],
        // Etap 2.
        [1.0 / 5],
        // Etap 3.
        [3.0 / 40, 9.0 / 40],
        // Etap 4.
        [44.0 / 45, -56.0 / 15, 32.0 / 9],
        // Etap 5.
        [19372.0 / 6561, -25360.0 / 2187, 64448.0 / 6561, -212.0 / 729],
        // Etap 6.
        [9017.0 / 3168, -355.0 / 33, 46732.0 / 5247, 49.0 / 176, -5103.0 / 18656],
        // Etap 7.
        [35.0 / 384, 0, 500.0 / 1113, 125.0 / 192, -2187.0 / 6784, 11.0 / 84],
    ];

    // Wagi rzędu 5.
    private static readonly double[] B5 = [35.0 / 384, 0, 500.0 / 1113, 125.0 / 192, -2187.0 / 6784, 11.0 / 84, 0];

    // Wagi rzędu 4 (do oszacowania błędu).
    private static readonly double[] B4 = [5179.0 / 57600, 0, 7571.0 / 16695, 393.0 / 640, -92097.0 / 339200, 187.0 / 2100, 1.0 / 40];

    /// <summary>
    /// x(t) at <paramref name="points"/> + 1 evenly spaced times from 0 to <paramref name="horizon"/> (for the plot, LDZ-011);
    /// null when the equation or the conditions have parameters.
    /// </summary>
    // Przebieg x(t) z symulacji.
    public static IReadOnlyList<(double Time, double Value)>? Simulate(LinearOde ode, IReadOnlyList<RationalFunction> conditions, double horizon = 10, int points = 200)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Warunki nie mogą być null.
        ArgumentNullException.ThrowIfNull(conditions);
        // Liczby: współczynniki, warunki, wymuszenie; skoki opóźnione tak, impulsy nie…
        if (ode.Shifted.Any(s => s.Impulse) || !ode.Integral.IsZero || Numbers(ode.Coefficients) is not { } a || Numbers(conditions) is not { } start || start.Length != ode.Order || Waves(ode.Forcing) is not { } forcing
            || Numbers(ode.Shifted.Select(s => s.Coefficient)) is not { } stepSizes)
        {
            // …z parametrami albo impulsem: nie symulujemy.
            return null;
        }

        // Chwile włączenia skoków 1(t − τ).
        double[] stepTimes = [.. ode.Shifted.Select(s => s.Delay.ToDouble())];

        // Rząd.
        int n = ode.Order;
        // Prawa strona układu: y₀′ = y₁, …, yₙ₋₁′ = (f − Σ aₖyₖ)/aₙ.
        double[] Rate(double t, double[] y)
        {
            // Pochodne.
            double[] rate = new double[n];
            // Przesunięcie stanu.
            for (int k = 0; k < n - 1; k++)
            {
                // Następna pochodna.
                rate[k] = y[k + 1];
            }

            // Wymuszenie w chwili t.
            double input = 0;
            // Każda fala…
            foreach (var wave in forcing)
            {
                // …dodana.
                input += wave.At(t);
            }

            // Włączone skoki.
            double steps = 0;
            // Każdy skok…
            for (int i = 0; i < stepTimes.Length; i++)
            {
                // …po swojej chwili dodany.
                steps += t >= stepTimes[i] ? stepSizes[i] : 0;
            }

            // Σ aₖyₖ.
            double left = 0;
            // Każdy rząd…
            for (int k = 0; k < n; k++)
            {
                // …współczynnik razy stan.
                left += a[k] * y[k];
            }

            // Najwyższa pochodna z równania.
            rate[n - 1] = (input + steps - left) / a[n];
            // Wynik.
            return rate;
        }

        // Przebieg.
        var samples = new List<(double Time, double Value)>(points + 1) { (0, start[0]) };
        // Stan.
        double[] state = [.. start];
        // Pierwszy krok.
        double h = horizon / points / 10;
        // Licznik prób kroku.
        int tries = 0;
        // Od punktu do punktu…
        for (int i = 1; i <= points; i++)
        {
            // …początek i koniec odcinka…
            (double t, double end) = ((i - 1) * horizon / points, i * horizon / points);
            // …kroki z kontrolą błędu aż do końca odcinka…
            while (t < end)
            {
                // …za dużo kroków (równanie sztywne): bez symulacji…
                if (++tries > MaxSteps)
                {
                    // …nie da się w rozsądnym czasie.
                    return null;
                }

                // …krok nie dalej niż koniec ani niż najbliższe włączenie skoku (nieciągłość)…
                double step = Math.Min(h, Math.Min(end, stepTimes.Where(tau => tau > t + 1e-15).DefaultIfEmpty(end).Min()) - t);
                // …próba…
                (double[] next, double error) = Try(Rate, t, state, step);
                // …błąd w normie…
                if (error <= 1)
                {
                    // …przyjmujemy krok.
                    (t, state) = (t + step, next);
                }

                // Nowa długość kroku (wzór standardowy, ograniczony).
                h = step * Math.Clamp(0.9 * Math.Pow(Math.Max(error, 1e-16), -0.2), 0.2, 5);
            }

            // …punkt przebiegu.
            samples.Add((end, state[0]));
        }

        // Przebieg.
        return samples;
    }

    /// <summary>
    /// The largest relative difference |x_sim − x| / max(1, |x|) at the points of <see cref="Simulate"/>; null when it cannot be simulated.
    /// </summary>
    // Największa różnica względna.
    public static double? MaxRelativeDifference(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IEnumerable<ParamTimeTerm> exact, double horizon = 10, int points = 200)
    {
        // Wynik dokładny nie może być null.
        ArgumentNullException.ThrowIfNull(exact);
        // Przebieg i wynik jako liczby…
        if (Simulate(ode, conditions, horizon, points) is not { } samples || Waves(exact) is not { } result)
        {
            // …nie da się.
            return null;
        }

        // Największa różnica względna.
        return samples.Max(sample => Math.Abs(sample.Value - result.Sum(wave => wave.At(sample.Time))) / Math.Max(1, Math.Abs(result.Sum(wave => wave.At(sample.Time)))));
    }

    /// <summary>True when the simulation agrees with <paramref name="exact"/> below <see cref="Threshold"/>; null when it cannot be simulated.</summary>
    // Czy zgodne.
    public static bool? Agrees(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IEnumerable<ParamTimeTerm> exact) =>
        // Porównanie z progiem.
        MaxRelativeDifference(ode, conditions, exact) is { } difference ? difference < Threshold : null;

    // Jeden krok Dormanda–Prince’a: nowy stan i błąd w normie tolerancji (≤ 1 to krok dobry).
    private static (double[] Next, double Error) Try(Func<double, double[], double[]> rate, double t, double[] y, double h)
    {
        // Etapy.
        double[][] k = new double[7][];
        // Rozmiar stanu.
        int n = y.Length;
        // Dla każdego etapu (pętle zamiast LINQ: siedem wywołań na krok, LRR-022)…
        for (int stage = 0; stage < 7; stage++)
        {
            // …punkt pośredni…
            double[] point = new double[n];
            // …każda współrzędna…
            for (int j = 0; j < n; j++)
            {
                // …suma poprzednich nachyleń z wagami…
                double sum = 0;
                // …po kolei…
                for (int m = 0; m < stage; m++)
                {
                    // …waga razy nachylenie.
                    sum += A[stage][m] * k[m][j];
                }

                // …współrzędna punktu.
                point[j] = y[j] + (h * sum);
            }

            // …nachylenie.
            k[stage] = rate(t + (C[stage] * h), point);
        }

        // Stan rzędu 5.
        double[] next = new double[n];
        // Błąd: największy względem tolerancji.
        double error = 0;
        // Każda współrzędna…
        for (int j = 0; j < n; j++)
        {
            // …sumy rzędu 5 i różnicy rzędów 5 i 4…
            (double fifth, double difference) = (0, 0);
            // …po etapach…
            for (int m = 0; m < 7; m++)
            {
                // …rząd 5…
                fifth += B5[m] * k[m][j];
                // …różnica.
                difference += (B5[m] - B4[m]) * k[m][j];
            }

            // Nowa współrzędna.
            next[j] = y[j] + (h * fifth);
            // Skala.
            double scale = AbsoluteTolerance + (RelativeTolerance * Math.Max(Math.Abs(y[j]), Math.Abs(next[j])));
            // Największy względny błąd.
            error = Math.Max(error, Math.Abs(h * difference) / scale);
        }

        // Wynik.
        return (next, error);
    }

    // Liczby z funkcji wymiernych (null, gdy jest parametr).
    private static double[]? Numbers(IEnumerable<RationalFunction> values)
    {
        // Lista.
        List<double> numbers = [];
        // Każda wartość…
        foreach (RationalFunction value in values)
        {
            // …parametr…
            if (ParamValue.AsNumber(value) is not { } number)
            {
                // …nie da się.
                return null;
            }

            // …liczba.
            numbers.Add(number.ToDouble());
        }

        // Liczby.
        return [.. numbers];
    }

    // Wyrazy w czasie jako fale liczbowe.
    private static (double C, int P, double R, TimeShape S, double W)[]? Waves(IEnumerable<ParamTimeTerm> terms)
    {
        // Lista.
        List<(double, int, double, TimeShape, double)> waves = [];
        // Każdy wyraz…
        foreach (ParamTimeTerm term in terms)
        {
            // …z parametrem…
            if (Numbers([term.Coefficient, term.Rate, term.Frequency]) is not [double c, double r, double w])
            {
                // …nie da się.
                return null;
            }

            // …fala.
            waves.Add((c, term.Power, r, term.Shape, w));
        }

        // Fale.
        return [.. waves];
    }

    // Wartość fali w chwili t.
    private static double At(this (double C, int P, double R, TimeShape S, double W) wave, double t) =>
        // c·tᵖ·e^(rt)·(sin|cos|1).
        wave.C * Math.Pow(t, wave.P) * Math.Exp(wave.R * t) * wave.S switch { TimeShape.Sine => Math.Sin(wave.W * t), TimeShape.Cosine => Math.Cos(wave.W * t), _ => 1 };
}
