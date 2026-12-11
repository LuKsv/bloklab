using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace;

namespace BlokLab.Engine.Numeric;

/// <summary>The exact step response y(t) (from the inverse Laplace transform) next to the simulated one, on the times of the simulation.</summary>
public sealed record ResponseComparison
{
    private ResponseComparison(ImmutableArray<double> times, ImmutableArray<double> analytic, ImmutableArray<double> simulated, string? message)
    {
        Times = times;
        Analytic = analytic;
        Simulated = simulated;
        Message = message;
        for (int i = 0; i < times.Length; i++)
        {
            double difference = Math.Abs(analytic[i] - simulated[i]);
            if (difference > MaxDifference)
            {
                MaxDifference = difference;
                MaxDifferenceTime = times[i];
            }
        }
    }

    /// <summary>The sample times (empty when there is a <see cref="Message"/>).</summary>
    public ImmutableArray<double> Times { get; }

    /// <summary>The exact response at <see cref="Times"/>.</summary>
    public ImmutableArray<double> Analytic { get; }

    /// <summary>The simulated response at <see cref="Times"/>.</summary>
    public ImmutableArray<double> Simulated { get; }

    /// <summary>The largest absolute difference between the two.</summary>
    public double MaxDifference { get; }

    /// <summary>The time at which <see cref="MaxDifference"/> occurs.</summary>
    public double MaxDifferenceTime { get; }

    /// <summary>A Polish reason why there is nothing to compare, or null.</summary>
    public string? Message { get; }

    /// <summary>Computes both responses of a transfer without parameters and compares them.</summary>
    public static ResponseComparison Of(RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        StepResponse simulation = StepResponse.Of(transfer);
        if (simulation.Message is not null)
        {
            return new ResponseComparison([], [], [], simulation.Message);
        }

        TimeFunction exact;
        try
        {
            exact = AnalyticResponse.Of(transfer, ResponseInput.Step).Time;
        }
        catch (ArgumentException exception)
        {
            return new ResponseComparison([], [], [], exception.Message);
        }

        ImmutableArray<double> analytic = [.. simulation.Times.Select(t => At(exact, t))];
        return new ResponseComparison(simulation.Times, analytic, simulation.Values, null);
    }

    /// <summary>The value of the function at time <paramref name="t"/>.</summary>
    public static double At(TimeFunction function, double t)
    {
        ArgumentNullException.ThrowIfNull(function);
        double sum = 0;
        foreach (TimeTerm term in function.Terms)
        {
            double value = term.Coefficient.ToDouble() * Math.Pow(t, term.Power) * Math.Exp(term.Rate.ToDouble() * t);
            double angle = term.Frequency.ToDouble() * t;
            sum += term.Shape switch
            {
                TimeShape.Sine => value * Math.Sin(angle),
                TimeShape.Cosine => value * Math.Cos(angle),
                _ => value,
            };
        }

        return sum;
    }
}
