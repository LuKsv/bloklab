// Atrybuty null; potem przestrzenie nazw projektu.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>The original of a numeric F(s) from the partial fractions of <see cref="InverseLaplace"/>, as a <see cref="TimeExpr"/>.</summary>
// Transformata odwrotna z tablicy (bez parametrów); klasa statyczna.
internal static class TableInverse
{
    // Próbuje odwrócić funkcję.
    internal static bool TryOf(RationalFunction function, [NotNullWhen(true)] out TimeExpr? result)
    {
        // Na razie brak.
        result = null;
        // Są parametry…
        if (function.Variables.Any(symbol => symbol != Symbol.S))
        {
            // …nie.
            return false;
        }

        // Próbujemy…
        try
        {
            // …odwrotna…
            TimeFunction inverse = InverseLaplace.Of(function);
            // …wyrazy jako funkcja czasu…
            result = TimeExpr.Of(inverse.Terms.Select(term => new TimeWave(
                ParamValue.Of(term.Coefficient), term.Power, ParamValue.Of(term.Rate),
                term.Shape switch { TimeShape.Sine => WaveShape.Sine, TimeShape.Cosine => WaveShape.Cosine, _ => WaveShape.Plain },
                ParamValue.Of(term.Frequency))));
            // …sukces.
            return true;
        }
        // Nie da się…
        catch (ArgumentException)
        {
            // …nie.
            return false;
        }
    }
}
