using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The canonical order of the terms of a <see cref="TimeExpr"/> (stable, never the order of a dictionary): by the delay, impulses
/// before the waves, then by the rate from the largest (numbers before parameters), the frequency, the shape (cos before sin)
/// and the power of t from the largest (<c>te^(3t)</c> before <c>e^(3t)</c>, docs/MATH.md §12.7). The coefficient is not compared,
/// so two terms are in the same place exactly when they are like terms.
/// </summary>
internal sealed class TimeTermOrder : IComparer<TimeExprTerm>
{
    /// <summary>The only instance.</summary>
    public static TimeTermOrder Instance { get; } = new();

    private TimeTermOrder()
    {
    }

    /// <inheritdoc/>
    public int Compare(TimeExprTerm? x, TimeExprTerm? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        int order = x.Delay.CompareTo(y.Delay);
        if (order != 0)
        {
            return order;
        }

        order = x.KindOrder.CompareTo(y.KindOrder);
        if (order != 0)
        {
            return order;
        }

        return (x, y) switch
        {
            (TimeImpulse a, TimeImpulse b) => b.Order.CompareTo(a.Order),
            (TimeWave a, TimeWave b) => CompareWaves(a, b),
            _ => string.CompareOrdinal(x.GetType().Name, y.GetType().Name),
        };
    }

    private static int CompareWaves(TimeWave a, TimeWave b)
    {
        int order = CompareValues(a.Rate, b.Rate, descending: true);
        if (order == 0)
        {
            order = CompareValues(a.Frequency, b.Frequency, descending: false);
        }

        if (order == 0)
        {
            order = a.Shape.CompareTo(b.Shape);
        }

        return order != 0 ? order : b.Power.CompareTo(a.Power);
    }

    // Numbers by value; a value with parameters or roots after every number, among themselves by their text (stable).
    private static int CompareValues(RationalFunction a, RationalFunction b, bool descending)
    {
        BigRational? x = ParamValue.AsNumber(a);
        BigRational? y = ParamValue.AsNumber(b);
        return (x, y) switch
        {
            ({ } p, { } q) => descending ? q.CompareTo(p) : p.CompareTo(q),
            ({ }, null) => -1,
            (null, { }) => 1,
            _ => a == b ? 0 : string.CompareOrdinal(a.ToString(), b.ToString()) is var text and not 0 ? text : 1,
        };
    }
}
