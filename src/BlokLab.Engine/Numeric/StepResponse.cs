// Biblioteki: niezmienne tablice, Complex, funkcje wymierne i pierwiastki.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// Unit step response of a proper transfer in <c>s</c>, simulated in the controllable canonical state-space form
/// with fixed-step RK4 (docs/MATH.md §11). The step comes from the fastest pole, the horizon from the slowest one;
/// an unstable system is simulated until its output passes <see cref="DivergenceThreshold"/>.
/// </summary>
// Symulacja odpowiedzi skokowej albo impulsowej metodą Rungego–Kutty 4. rzędu.
public sealed record StepResponse
{
    /// <summary>Output magnitude at which the simulation of an unstable system stops.</summary>
    // Próg, po którym symulację układu niestabilnego przerywamy.
    public const double DivergenceThreshold = 1000;

    // Liczba próbek do zapisania i największa liczba kroków.
    private const int SampleCount = 500;
    private const int MaximumSteps = 400_000;

    // Konstruktor prywatny: obiekty tylko z metod Of i Impulse.
    private StepResponse(ImmutableArray<double> times, ImmutableArray<double> values, double step, bool diverged, string? message, bool impulse = false, double diracWeight = 0)
    {
        // Zapamiętujemy chwile.
        Times = times;
        // Zapamiętujemy wartości.
        Values = values;
        // Zapamiętujemy krok.
        Step = step;
        // Zapamiętujemy, czy przerwano.
        Diverged = diverged;
        // Zapamiętujemy komunikat.
        Message = message;
        // Zapamiętujemy rodzaj odpowiedzi.
        IsImpulse = impulse;
        // Zapamiętujemy wagę impulsu Diraca.
        DiracWeight = diracWeight;
    }

    /// <summary>Sample times, from 0 (empty when there is a <see cref="Message"/>).</summary>
    // Chwile próbek.
    public ImmutableArray<double> Times { get; }

    /// <summary>The output at the sample times; at t = 0 it is the jump of a transfer with equal degrees.</summary>
    // Wartości odpowiedzi.
    public ImmutableArray<double> Values { get; }

    /// <summary>The RK4 step used.</summary>
    // Krok symulacji h.
    public double Step { get; }

    /// <summary>True when an unstable system was stopped because the output passed the threshold.</summary>
    // Czy przerwano po przekroczeniu progu.
    public bool Diverged { get; }

    /// <summary>Polish explanation when no response was computed (improper transfer), otherwise null.</summary>
    // Komunikat, gdy symulacja się nie udała.
    public string? Message { get; }

    /// <summary>True for an impulse response (<see cref="Impulse"/>), false for a step response.</summary>
    // Czy to odpowiedź impulsowa.
    public bool IsImpulse { get; }

    /// <summary>Weight of the Dirac impulse at t = 0 in the impulse response of a transfer with equal degrees (the direct term), otherwise 0.</summary>
    // Waga impulsu Diraca w chwili 0 (dla odpowiedzi impulsowej).
    public double DiracWeight { get; }

    /// <summary>Simulates the unit step response of a transfer without parameters.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    // Odpowiedź skokowa.
    public static StepResponse Of(RationalFunction transfer) => Compute(transfer, impulse: false);

    /// <summary>Simulates the unit impulse response (initial state B, no input); the direct term is reported as <see cref="DiracWeight"/>.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    // Odpowiedź impulsowa.
    public static StepResponse Impulse(RationalFunction transfer) => Compute(transfer, impulse: true);

    // Wspólne liczenie obu odpowiedzi.
    private static StepResponse Compute(RationalFunction transfer, bool impulse)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Każda zmienna inna niż s to parametr.
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Błąd: parametry trzeba podstawić.
            throw new ArgumentException("Odpowiedź skokową liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        // Licznik jako wielomian s.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        // Mianownik jako wielomian s.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        // Rząd układu.
        int order = denominator.Degree;
        // Transmitancja niewłaściwa nie ma odpowiedzi skokowej bez impulsów.
        if (numerator.Degree > order)
        {
            // Odpowiedź z komunikatem.
            return new StepResponse([], [], 0, false, "Transmitancja jest niewłaściwa (stopień licznika większy od stopnia mianownika): układ nie ma odpowiedzi skokowej do policzenia.");
        }

        // Coefficients lowest power first, the denominator made monic.
        BigRational lead = denominator.LeadingCoefficient;
        // Współczynniki mianownika po podzieleniu przez wiodący.
        double[] a = [.. denominator.Coefficients.Reverse().Select(c => (c / lead).ToDouble())];
        // Współczynniki licznika (uzupełnione zerami).
        double[] b = new double[order + 1];
        // Licznik od najniższej potęgi.
        double[] raw = [.. numerator.Coefficients.Reverse().Select(c => (c / lead).ToDouble())];
        // Kopiujemy do tablicy.
        raw.CopyTo(b, 0);
        // Bezpośrednie przejście (współczynnik przy sⁿ).
        double direct = b[order];
        // Wyjście ze stanu: c = b − d·a.
        double[] c = new double[order];
        // Dla każdego stanu.
        for (int i = 0; i < order; i++)
        {
            // Współczynnik wyjścia.
            c[i] = b[i] - (direct * a[i]);
        }

        // Bieguny (z krotnością) do doboru skali czasu.
        ImmutableArray<Complex> poles = order == 0 ? [] : [.. RootFinder.Roots(denominator).SelectMany(r => Enumerable.Repeat(r.Value, r.Multiplicity))];
        // Horyzont, krok i niestabilność.
        (double horizon, double step, bool unstable) = Scales(poles);
        // Stała transmitancja nie ma odpowiedzi impulsowej poza samym impulsem.
        if (order == 0 && impulse)
        {
            // Odpowiedź z komunikatem.
            return new StepResponse([], [], 0, false, "Transmitancja stała: odpowiedź impulsowa to tylko impuls Diraca w t = 0.", true, direct);
        }

        // Rząd zero: odpowiedź stała.
        if (order == 0)
        {
            // Stała wartość.
            return Constant(direct, horizon);
        }

        // Symulacja.
        return Simulate(a, c, direct, horizon, step, unstable, impulse);
    }

    // Odpowiedź stała przez cały horyzont.
    private static StepResponse Constant(double value, double horizon)
    {
        // Równe chwile.
        double[] times = [.. Enumerable.Range(0, SampleCount + 1).Select(i => horizon * i / SampleCount)];
        // Ta sama wartość w każdej chwili.
        return new StepResponse([.. times], [.. times.Select(_ => value)], horizon / SampleCount, false, null);
    }

    // Horizon and step from the poles: 8 time constants of the slowest decaying pole (marginal: 10 periods of the slowest
    // oscillation; unstable: 20 growth times, cut earlier by the threshold), step 1/100 of the fastest pole's time scale.
    private static (double Horizon, double Step, bool Unstable) Scales(ImmutableArray<Complex> poles)
    {
        // Bez biegunów: zakres domyślny.
        if (poles.Length == 0)
        {
            // 10 s co 0,01 s.
            return (10, 0.01, false);
        }

        // Najszybszy biegun.
        double fastest = poles.Max(p => p.Magnitude);
        // Krok: setna część najszybszej skali.
        double step = 0.01 / Math.Max(fastest, 1e-6);
        // Tolerancja osi urojonej.
        const double Axis = 1e-9;
        // Czy jest biegun w prawej półpłaszczyźnie.
        bool unstable = poles.Any(p => p.Real > Axis);
        // Horyzont.
        double horizon;
        // Niestabilny: 20 czasów narastania.
        if (unstable)
        {
            // Według najszybciej rosnącego bieguna.
            horizon = 20 / poles.Where(p => p.Real > Axis).Max(p => p.Real);
        }
        // Wszystkie bieguny zanikają: 8 stałych czasowych.
        else if (poles.Any(p => p.Real < -Axis) && poles.All(p => p.Real < -Axis))
        {
            // Według najwolniejszego bieguna.
            horizon = 8 / poles.Min(p => -p.Real);
        }
        // Na granicy stabilności.
        else
        {
            // Skale biegunów różnych od zera.
            double[] scales = [.. poles.Where(p => p.Magnitude > Axis).Select(p => p.Magnitude)];
            // Najwolniejsza oscylacja.
            double slowestOscillation = scales.Length == 0 ? 1 : scales.Min();
            // Zanikanie pozostałych biegunów.
            double decay = poles.Where(p => p.Real < -Axis).Select(p => 8 / -p.Real).DefaultIfEmpty(0).Max();
            // Co najmniej 10 okresów albo czas zaniku.
            horizon = Math.Max(10 / slowestOscillation, decay);
        }

        // Krok nie mniejszy niż horyzont przez największą liczbę kroków.
        return (horizon, Math.Max(step, horizon / MaximumSteps), unstable);
    }

    // Całkowanie RK4 w postaci sterowalnej (macierz towarzysząca).
    private static StepResponse Simulate(double[] a, double[] c, double direct, double horizon, double step, bool unstable, bool impulse)
    {
        // Rząd układu.
        int n = a.Length - 1;
        // Liczba kroków.
        int steps = (int)Math.Ceiling(horizon / step);
        // Krok dopasowany do horyzontu.
        step = horizon / steps;
        // Co który krok zapisujemy próbkę.
        int every = Math.Max(1, steps / SampleCount);
        // Stan układu.
        double[] x = new double[n];
        // Wejście: skok 1, impuls 0 (impuls daje stan początkowy).
        double input = impulse ? 0 : 1;
        // Przejście bezpośrednie tylko dla skoku.
        double offset = impulse ? 0 : direct;
        // Impuls: stan początkowy x(0⁺) = B.
        if (impulse)
        {
            // Ostatnia współrzędna stanu równa 1.
            x[n - 1] = 1;
        }

        // Chwile próbek.
        List<double> times = [0];
        // Wartości próbek (na start wyjście w zerze).
        List<double> values = [Output(x)];
        // Tablice robocze RK4.
        double[] k1 = new double[n], k2 = new double[n], k3 = new double[n], k4 = new double[n], tmp = new double[n];
        // Czy przerwano.
        bool diverged = false;

        // Kolejne kroki.
        for (int i = 1; i <= steps; i++)
        {
            // k₁ = f(x).
            Derivative(x, k1);
            // x + h/2·k₁.
            Combine(tmp, x, k1, step / 2);
            // k₂.
            Derivative(tmp, k2);
            // x + h/2·k₂.
            Combine(tmp, x, k2, step / 2);
            // k₃.
            Derivative(tmp, k3);
            // x + h·k₃.
            Combine(tmp, x, k3, step);
            // k₄.
            Derivative(tmp, k4);
            // Dla każdej współrzędnej.
            for (int j = 0; j < n; j++)
            {
                // x += h/6·(k₁ + 2k₂ + 2k₃ + k₄).
                x[j] += step / 6 * (k1[j] + (2 * k2[j]) + (2 * k3[j]) + k4[j]);
            }

            // Wyjście w tej chwili.
            double y = Output(x);
            // Niestabilny układ po przekroczeniu progu przerywamy.
            bool stop = unstable && Math.Abs(y) > DivergenceThreshold;
            // Zapisujemy co który krok, ostatni i przy przerwaniu.
            if (i % every == 0 || i == steps || stop)
            {
                // Chwila.
                times.Add(i * step);
                // Wartość.
                values.Add(y);
            }

            // Przerwanie.
            if (stop)
            {
                // Zapamiętujemy przerwanie.
                diverged = true;
                // Kończymy pętlę.
                break;
            }
        }

        // Gotowa odpowiedź.
        return new StepResponse([.. times], [.. values], step, diverged, null, impulse, impulse ? direct : 0);

        // x' = A x + B u with u = 1 (companion matrix, B = last unit vector).
        void Derivative(double[] state, double[] result)
        {
            // Pierwsze współrzędne: pochodna to następny stan.
            for (int j = 0; j < n - 1; j++)
            {
                // xⱼ′ = xⱼ₊₁.
                result[j] = state[j + 1];
            }

            // Ostatnia: wejście minus kombinacja stanów.
            double last = input;
            // Dla każdej współrzędnej.
            for (int j = 0; j < n; j++)
            {
                // Odejmujemy aⱼ·xⱼ.
                last -= a[j] * state[j];
            }

            // Ostatnia pochodna.
            result[n - 1] = last;
        }

        // Wyjście y = d·u + c·x.
        double Output(double[] state)
        {
            // Część bezpośrednia.
            double y = offset;
            // Dla każdej współrzędnej.
            for (int j = 0; j < n; j++)
            {
                // Dodajemy cⱼ·xⱼ.
                y += c[j] * state[j];
            }

            // Wyjście.
            return y;
        }

        // target = state + factor·slope.
        static void Combine(double[] target, double[] state, double[] slope, double factor)
        {
            // Dla każdej współrzędnej.
            for (int j = 0; j < target.Length; j++)
            {
                // Krok kombinacji.
                target[j] = state[j] + (factor * slope[j]);
            }
        }
    }
}
