using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>The original of a numeric F(s) from the partial fractions of <see cref="InverseLaplace"/>, as a <see cref="TimeExpr"/>.</summary>
internal static class TableInverse
{
    internal static bool TryOf(RationalFunction function, [NotNullWhen(true)] out TimeExpr? result)
    {
        result = null;
        if (function.Variables.Any(symbol => symbol != Symbol.S))
        {
            return false;
        }

        try
        {
            TimeFunction inverse = InverseLaplace.Of(function);
            result = TimeExpr.Of(inverse.Terms.Select(term => new TimeWave(
                ParamValue.Of(term.Coefficient), term.Power, ParamValue.Of(term.Rate),
                term.Shape switch { TimeShape.Sine => WaveShape.Sine, TimeShape.Cosine => WaveShape.Cosine, _ => WaveShape.Plain },
                ParamValue.Of(term.Frequency))));
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
