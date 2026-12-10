using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// Unit step response of a proper transfer in <c>s</c>, simulated in the controllable canonical state-space form
/// with fixed-step RK4 (docs/MATH.md §11). The step comes from the fastest pole, the horizon from the slowest one;
/// an unstable system is simulated until its output passes <see cref="DivergenceThreshold"/>.
/// </summary>
public sealed record StepResponse
{
    /// <summary>Output magnitude at which the simulation of an unstable system stops.</summary>
    public const double DivergenceThreshold = 1000;

    private const int SampleCount = 500;
    private const int MaximumSteps = 400_000;

    private StepResponse(ImmutableArray<double> times, ImmutableArray<double> values, double step, bool diverged, string? message, bool impulse = false, double diracWeight = 0)
    {
        Times = times;
        Values = values;
        Step = step;
        Diverged = diverged;
        Message = message;
        IsImpulse = impulse;
        DiracWeight = diracWeight;
    }

    /// <summary>Sample times, from 0 (empty when there is a <see cref="Message"/>).</summary>
    public ImmutableArray<double> Times { get; }

    /// <summary>The output at the sample times; at t = 0 it is the jump of a transfer with equal degrees.</summary>
    public ImmutableArray<double> Values { get; }

    /// <summary>The RK4 step used.</summary>
    public double Step { get; }

    /// <summary>True when an unstable system was stopped because the output passed the threshold.</summary>
    public bool Diverged { get; }

    /// <summary>Polish explanation when no response was computed (improper transfer), otherwise null.</summary>
    public string? Message { get; }

    /// <summary>True for an impulse response (<see cref="Impulse"/>), false for a step response.</summary>
    public bool IsImpulse { get; }

    /// <summary>Weight of the Dirac impulse at t = 0 in the impulse response of a transfer with equal degrees (the direct term), otherwise 0.</summary>
    public double DiracWeight { get; }

    /// <summary>Simulates the unit step response of a transfer without parameters.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    public static StepResponse Of(RationalFunction transfer) => Compute(transfer, impulse: false);

    /// <summary>Simulates the unit impulse response (initial state B, no input); the direct term is reported as <see cref="DiracWeight"/>.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    public static StepResponse Impulse(RationalFunction transfer) => Compute(transfer, impulse: true);

    private static StepResponse Compute(RationalFunction transfer, bool impulse)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Odpowiedź skokową liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        int order = denominator.Degree;
        if (numerator.Degree > order)
        {
            return new StepResponse([], [], 0, false, "Transmitancja jest niewłaściwa (stopień licznika większy od stopnia mianownika): układ nie ma odpowiedzi skokowej do policzenia.");
        }

        // Coefficients lowest power first, the denominator made monic.
        BigRational lead = denominator.LeadingCoefficient;
        double[] a = [.. denominator.Coefficients.Reverse().Select(c => (c / lead).ToDouble())];
        double[] b = new double[order + 1];
        double[] raw = [.. numerator.Coefficients.Reverse().Select(c => (c / lead).ToDouble())];
        raw.CopyTo(b, 0);
        double direct = b[order];
        double[] c = new double[order];
        for (int i = 0; i < order; i++)
        {
            c[i] = b[i] - (direct * a[i]);
        }

        ImmutableArray<Complex> poles = order == 0 ? [] : [.. RootFinder.Roots(denominator).SelectMany(r => Enumerable.Repeat(r.Value, r.Multiplicity))];
        (double horizon, double step, bool unstable) = Scales(poles);
        if (order == 0 && impulse)
        {
            return new StepResponse([], [], 0, false, "Transmitancja stała: odpowiedź impulsowa to tylko impuls Diraca w t = 0.", true, direct);
        }

        if (order == 0)
        {
            return Constant(direct, horizon);
        }

        return Simulate(a, c, direct, horizon, step, unstable, impulse);
    }

    private static StepResponse Constant(double value, double horizon)
    {
        double[] times = [.. Enumerable.Range(0, SampleCount + 1).Select(i => horizon * i / SampleCount)];
        return new StepResponse([.. times], [.. times.Select(_ => value)], horizon / SampleCount, false, null);
    }

    // Horizon and step from the poles: 8 time constants of the slowest decaying pole (marginal: 10 periods of the slowest
    // oscillation; unstable: 20 growth times, cut earlier by the threshold), step 1/100 of the fastest pole's time scale.
    private static (double Horizon, double Step, bool Unstable) Scales(ImmutableArray<Complex> poles)
    {
        if (poles.Length == 0)
        {
            return (10, 0.01, false);
        }

        double fastest = poles.Max(p => p.Magnitude);
        double step = 0.01 / Math.Max(fastest, 1e-6);
        const double Axis = 1e-9;
        bool unstable = poles.Any(p => p.Real > Axis);
        double horizon;
        if (unstable)
        {
            horizon = 20 / poles.Where(p => p.Real > Axis).Max(p => p.Real);
        }
        else if (poles.Any(p => p.Real < -Axis) && poles.All(p => p.Real < -Axis))
        {
            horizon = 8 / poles.Min(p => -p.Real);
        }
        else
        {
            double[] scales = [.. poles.Where(p => p.Magnitude > Axis).Select(p => p.Magnitude)];
            double slowestOscillation = scales.Length == 0 ? 1 : scales.Min();
            double decay = poles.Where(p => p.Real < -Axis).Select(p => 8 / -p.Real).DefaultIfEmpty(0).Max();
            horizon = Math.Max(10 / slowestOscillation, decay);
        }

        return (horizon, Math.Max(step, horizon / MaximumSteps), unstable);
    }

    private static StepResponse Simulate(double[] a, double[] c, double direct, double horizon, double step, bool unstable, bool impulse)
    {
        int n = a.Length - 1;
        int steps = (int)Math.Ceiling(horizon / step);
        step = horizon / steps;
        int every = Math.Max(1, steps / SampleCount);
        double[] x = new double[n];
        double input = impulse ? 0 : 1;
        double offset = impulse ? 0 : direct;
        if (impulse)
        {
            x[n - 1] = 1;
        }

        List<double> times = [0];
        List<double> values = [Output(x)];
        double[] k1 = new double[n], k2 = new double[n], k3 = new double[n], k4 = new double[n], tmp = new double[n];
        bool diverged = false;

        for (int i = 1; i <= steps; i++)
        {
            Derivative(x, k1);
            Combine(tmp, x, k1, step / 2);
            Derivative(tmp, k2);
            Combine(tmp, x, k2, step / 2);
            Derivative(tmp, k3);
            Combine(tmp, x, k3, step);
            Derivative(tmp, k4);
            for (int j = 0; j < n; j++)
            {
                x[j] += step / 6 * (k1[j] + (2 * k2[j]) + (2 * k3[j]) + k4[j]);
            }

            double y = Output(x);
            bool stop = unstable && Math.Abs(y) > DivergenceThreshold;
            if (i % every == 0 || i == steps || stop)
            {
                times.Add(i * step);
                values.Add(y);
            }

            if (stop)
            {
                diverged = true;
                break;
            }
        }

        return new StepResponse([.. times], [.. values], step, diverged, null, impulse, impulse ? direct : 0);

        // x' = A x + B u with u = 1 (companion matrix, B = last unit vector).
        void Derivative(double[] state, double[] result)
        {
            for (int j = 0; j < n - 1; j++)
            {
                result[j] = state[j + 1];
            }

            double last = input;
            for (int j = 0; j < n; j++)
            {
                last -= a[j] * state[j];
            }

            result[n - 1] = last;
        }

        double Output(double[] state)
        {
            double y = offset;
            for (int j = 0; j < n; j++)
            {
                y += c[j] * state[j];
            }

            return y;
        }

        static void Combine(double[] target, double[] state, double[] slope, double factor)
        {
            for (int j = 0; j < target.Length; j++)
            {
                target[j] = state[j] + (factor * slope[j]);
            }
        }
    }
}
