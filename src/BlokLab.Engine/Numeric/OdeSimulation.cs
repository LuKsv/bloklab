// Biblioteki: algebra, kształty wyrazów i równania.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw obliczeń przybliżonych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// A numeric check of an exact solution of a linear equation (ELE-006): the equation integrated by the Runge-Kutta method of
/// order 4 from the initial values, compared with the exact result at the sample times. Only for numeric coefficients.
/// </summary>
// Symulacja równania liniowego metodą Rungego-Kutty i porównanie z wynikiem dokładnym.
public static class OdeSimulation
{
    /// <summary>True when the simulation agrees with the exact result to 10⁻⁶ on [0, 10]; null when a coefficient is not a number.</summary>
    // Czy symulacja zgadza się z wynikiem (null, gdy są parametry).
    public static bool? Agrees(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IEnumerable<ParamTimeTerm> exact) =>
        MaxDifference(ode, conditions, exact) is { } difference ? difference < 1e-6 : null;

    /// <summary>The largest relative difference between the simulation and the exact result on [0, horizon]; null when a coefficient is not a number.</summary>
    // Największa różnica względna symulacji i wyniku (null, gdy są parametry).
    public static double? MaxDifference(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IEnumerable<ParamTimeTerm> exact, double horizon = 10, int steps = 20000)
    {
        // Równanie musi być podane.
        ArgumentNullException.ThrowIfNull(ode);
        // Warunki też.
        ArgumentNullException.ThrowIfNull(conditions);
        // Wynik też.
        ArgumentNullException.ThrowIfNull(exact);
        // Współczynniki jako liczby.
        double[]? a = Numbers(ode.Coefficients);
        // Warunki jako liczby.
        double[]? start = Numbers(conditions);
        // Wyrazy wymuszenia i wyniku jako liczby.
        Wave[]? forcing = Waves(ode.Forcing);
        // Wynik dokładny.
        Wave[]? result = Waves(exact);
        // Parametry: bez symulacji.
        if (a is null || start is null || forcing is null || result is null || start.Length != ode.Order || !ode.Integral.IsZero)
        {
            // Brak.
            return null;
        }

        // Rząd.
        int n = ode.Order;
        // Pochodne stanu: y′ = y₁, …, y⁽ⁿ⁾ z równania.
        double[] Rate(double t, double[] y)
        {
            // Pochodne.
            double[] rate = new double[n];
            // Przesunięcie.
            for (int k = 0; k < n - 1; k++)
            {
                // Następna pochodna.
                rate[k] = y[k + 1];
            }

            // Najwyższa pochodna z równania.
            rate[n - 1] = (Value(forcing, t) - Enumerable.Range(0, n).Sum(k => a[k] * y[k])) / a[n];
            // Wynik.
            return rate;
        }

        // Krok czasu.
        double h = horizon / steps;
        // Stan.
        double[] state = [.. start];
        // Największa różnica.
        double worst = Difference(state[0], Value(result, 0));
        // Kroki.
        for (int i = 0; i < steps; i++)
        {
            // Czas.
            double t = i * h;
            // Cztery nachylenia.
            double[] k1 = Rate(t, state);
            // Drugie.
            double[] k2 = Rate(t + (h / 2), Add(state, k1, h / 2));
            // Trzecie.
            double[] k3 = Rate(t + (h / 2), Add(state, k2, h / 2));
            // Czwarte.
            double[] k4 = Rate(t + h, Add(state, k3, h));
            // Nowy stan.
            for (int k = 0; k < n; k++)
            {
                // Średnia ważona.
                state[k] += h / 6 * (k1[k] + (2 * k2[k]) + (2 * k3[k]) + k4[k]);
            }

            // Porównanie co setny krok.
            if ((i + 1) % 100 == 0)
            {
                // Różnica.
                worst = Math.Max(worst, Difference(state[0], Value(result, t + h)));
            }
        }

        // Wynik.
        return worst;
    }

    // Różnica względna (bezwzględna przy małych wartościach).
    private static double Difference(double simulated, double exact) => Math.Abs(simulated - exact) / Math.Max(1, Math.Abs(exact));

    // Stan przesunięty o h·nachylenie.
    private static double[] Add(double[] state, double[] rate, double h) => [.. state.Select((value, k) => value + (h * rate[k]))];

    // Liczby z funkcji wymiernych (null, gdy któraś ma parametr).
    private static double[]? Numbers(IEnumerable<RationalFunction> values)
    {
        // Lista.
        List<double> numbers = [];
        // Każda wartość.
        foreach (RationalFunction value in values)
        {
            // Liczba.
            if (ParamValue.AsNumber(value) is not { } number)
            {
                // Parametr.
                return null;
            }

            // Dopisujemy.
            numbers.Add(number.ToDouble());
        }

        // Wynik.
        return [.. numbers];
    }

    // Wyrazy jako liczby (null, gdy któryś ma parametr).
    private static Wave[]? Waves(IEnumerable<ParamTimeTerm> terms)
    {
        // Lista.
        List<Wave> waves = [];
        // Każdy wyraz.
        foreach (ParamTimeTerm term in terms)
        {
            // Liczby wyrazu.
            if (Numbers([term.Coefficient, term.Rate, term.Frequency]) is not [double coefficient, double rate, double frequency])
            {
                // Parametr.
                return null;
            }

            // Dopisujemy.
            waves.Add(new Wave(coefficient, term.Power, rate, term.Shape, frequency));
        }

        // Wynik.
        return [.. waves];
    }

    // Wartość sumy wyrazów w chwili t.
    private static double Value(Wave[] waves, double t) => waves.Sum(wave => wave.At(t));

    // Wyraz c·tᵏ·e^(pt)·(sin|cos)(ωt) w liczbach.
    private sealed record Wave(double Coefficient, int Power, double Rate, TimeShape Shape, double Frequency)
    {
        // Wartość w chwili t.
        public double At(double t) => Coefficient * Math.Pow(t, Power) * Math.Exp(Rate * t) * Shape switch
        {
            // Sinus.
            TimeShape.Sine => Math.Sin(Frequency * t),
            // Cosinus.
            TimeShape.Cosine => Math.Cos(Frequency * t),
            // Bez drgań.
            _ => 1,
        };
    }
}
