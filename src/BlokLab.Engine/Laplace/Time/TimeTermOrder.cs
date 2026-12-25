// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The canonical order of the terms of a <see cref="TimeExpr"/> (stable, never the order of a dictionary): by the delay, impulses
/// before the waves, then by the rate from the largest (numbers before parameters), the frequency, the shape (cos before sin)
/// and the power of t from the largest (<c>te^(3t)</c> before <c>e^(3t)</c>, docs/MATH.md §12.7). The coefficient is not compared,
/// so two terms are in the same place exactly when they are like terms.
/// </summary>
// Stała kolejność wyrazów funkcji czasu (implementuje IComparer).
internal sealed class TimeTermOrder : IComparer<TimeExprTerm>
{
    /// <summary>The only instance.</summary>
    // Jedyna instancja.
    public static TimeTermOrder Instance { get; } = new();

    // Konstruktor prywatny.
    private TimeTermOrder()
    {
    }

    /// <inheritdoc/>
    // Porównuje dwa wyrazy.
    public int Compare(TimeExprTerm? x, TimeExprTerm? y)
    {
        // x nie null.
        ArgumentNullException.ThrowIfNull(x);
        // y nie null.
        ArgumentNullException.ThrowIfNull(y);
        // Najpierw opóźnienie.
        int order = x.Delay.CompareTo(y.Delay);
        // Różne…
        if (order != 0)
        {
            // …wynik.
            return order;
        }

        // Potem rodzaj.
        order = x.KindOrder.CompareTo(y.KindOrder);
        // Różny…
        if (order != 0)
        {
            // …wynik.
            return order;
        }

        // Potem według klasy…
        return (x, y) switch
        {
            // …impulsy: wyższy rząd pierwszy…
            (TimeImpulse a, TimeImpulse b) => b.Order.CompareTo(a.Order),
            // …fale…
            (TimeWave a, TimeWave b) => CompareWaves(a, b),
            // …inne: nazwa typu.
            _ => string.CompareOrdinal(x.GetType().Name, y.GetType().Name),
        };
    }

    // Porównuje fale.
    private static int CompareWaves(TimeWave a, TimeWave b)
    {
        // Wykładnik malejąco.
        int order = CompareValues(a.Rate, b.Rate, descending: true);
        // Równe…
        if (order == 0)
        {
            // …częstotliwość.
            order = CompareValues(a.Frequency, b.Frequency, descending: false);
        }

        // Równe…
        if (order == 0)
        {
            // …kształt.
            order = a.Shape.CompareTo(b.Shape);
        }

        // Na końcu potęga malejąco.
        return order != 0 ? order : b.Power.CompareTo(a.Power);
    }

    // Numbers by value; a value with parameters or roots after every number, among themselves by their text (stable).
    private static int CompareValues(RationalFunction a, RationalFunction b, bool descending)
    {
        // Liczba a.
        BigRational? x = ParamValue.AsNumber(a);
        // Liczba b.
        BigRational? y = ParamValue.AsNumber(b);
        // Porównanie…
        return (x, y) switch
        {
            // …dwie liczby…
            ({ } p, { } q) => descending ? q.CompareTo(p) : p.CompareTo(q),
            // …liczba przed parametrem…
            ({ }, null) => -1,
            // …parametr po liczbie…
            (null, { }) => 1,
            // …dwa parametry: tekst.
            _ => a == b ? 0 : string.CompareOrdinal(a.ToString(), b.ToString()) is var text and not 0 ? text : 1,
        };
    }
}
