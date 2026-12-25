// Biblioteki: niezmienne tablice, funkcje wymierne i odpowiedzi Laplace’a.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>The exact step response y(t) (from the inverse Laplace transform) next to the simulated one, on the times of the simulation.</summary>
// Porównanie odpowiedzi skokowej: wzór dokładny kontra symulacja numeryczna.
public sealed record ResponseComparison
{
    // Konstruktor prywatny: obiekty tylko z metody Of.
    private ResponseComparison(ImmutableArray<double> times, ImmutableArray<double> analytic, ImmutableArray<double> simulated, string? message)
    {
        // Zapamiętujemy chwile.
        Times = times;
        // Zapamiętujemy wartości ze wzoru.
        Analytic = analytic;
        // Zapamiętujemy wartości z symulacji.
        Simulated = simulated;
        // Zapamiętujemy komunikat.
        Message = message;
        // Szukamy największej różnicy.
        for (int i = 0; i < times.Length; i++)
        {
            // Różnica w tej chwili.
            double difference = Math.Abs(analytic[i] - simulated[i]);
            // Większa od dotychczasowej.
            if (difference > MaxDifference)
            {
                // Nowa największa różnica.
                MaxDifference = difference;
                // I jej chwila.
                MaxDifferenceTime = times[i];
            }
        }
    }

    /// <summary>The sample times (empty when there is a <see cref="Message"/>).</summary>
    // Chwile czasu.
    public ImmutableArray<double> Times { get; }

    /// <summary>The exact response at <see cref="Times"/>.</summary>
    // Wartości ze wzoru dokładnego.
    public ImmutableArray<double> Analytic { get; }

    /// <summary>The simulated response at <see cref="Times"/>.</summary>
    // Wartości z symulacji.
    public ImmutableArray<double> Simulated { get; }

    /// <summary>The largest absolute difference between the two.</summary>
    // Największa różnica.
    public double MaxDifference { get; }

    /// <summary>The time at which <see cref="MaxDifference"/> occurs.</summary>
    // Chwila największej różnicy.
    public double MaxDifferenceTime { get; }

    /// <summary>A Polish reason why there is nothing to compare, or null.</summary>
    // Komunikat, gdy porównania nie da się zrobić.
    public string? Message { get; }

    /// <summary>Computes both responses of a transfer without parameters and compares them.</summary>
    // Porównuje odpowiedź skokową ze wzoru i z symulacji.
    public static ResponseComparison Of(RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Symulacja odpowiedzi skokowej.
        StepResponse simulation = StepResponse.Of(transfer);
        // Symulacja się nie udała.
        if (simulation.Message is not null)
        {
            // Porównanie z komunikatem.
            return new ResponseComparison([], [], [], simulation.Message);
        }

        // Wzór dokładny odpowiedzi.
        TimeFunction exact;
        // Liczenie wzoru może się nie udać.
        try
        {
            // Odpowiedź skokowa ze wzoru.
            exact = AnalyticResponse.Of(transfer, ResponseInput.Step).Time;
        }
        // Wzoru nie da się policzyć.
        catch (ArgumentException exception)
        {
            // Porównanie z komunikatem.
            return new ResponseComparison([], [], [], exception.Message);
        }

        // Wartości wzoru w chwilach symulacji.
        ImmutableArray<double> analytic = [.. simulation.Times.Select(t => At(exact, t))];
        // Gotowe porównanie.
        return new ResponseComparison(simulation.Times, analytic, simulation.Values, null);
    }

    /// <summary>The value of the function at time <paramref name="t"/>.</summary>
    // Wartość funkcji czasu w chwili t.
    public static double At(TimeFunction function, double t)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Suma składników.
        double sum = 0;
        // Dla każdego składnika.
        foreach (TimeTerm term in function.Terms)
        {
            // c·tᵐ·e^(at).
            double value = term.Coefficient.ToDouble() * Math.Pow(t, term.Power) * Math.Exp(term.Rate.ToDouble() * t);
            // Argument ωt.
            double angle = term.Frequency.ToDouble() * t;
            // Mnożymy przez sin, cos albo nic.
            sum += term.Shape switch
            {
                // Sinus.
                TimeShape.Sine => value * Math.Sin(angle),
                // Cosinus.
                TimeShape.Cosine => value * Math.Cos(angle),
                // Bez funkcji okresowej.
                _ => value,
            };
        }

        // Wartość.
        return sum;
    }
}
