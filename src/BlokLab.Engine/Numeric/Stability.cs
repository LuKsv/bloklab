using System.Collections.Immutable;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>Stability of a transfer from its poles, with a Polish justification naming the deciding poles.</summary>
public sealed record Stability(StabilityVerdict Verdict, ImmutableArray<PolynomialRoot> DecidingPoles, string Explanation)
{
    private const double Tolerance = 1e-9;

    /// <summary>Judges the poles: stable, marginal or unstable.</summary>
    public static Stability Of(PolesAndZeros polesAndZeros)
    {
        ArgumentNullException.ThrowIfNull(polesAndZeros);
        ImmutableArray<PolynomialRoot> poles = polesAndZeros.Poles;
        ImmutableArray<PolynomialRoot> right = [.. poles.Where(p => RealPart(p) > 0)];
        if (right.Length > 0)
        {
            return new Stability(
                StabilityVerdict.Unstable,
                right,
                $"Układ jest niestabilny: {Describe(right, "w prawej półpłaszczyźnie (Re > 0)")}.");
        }

        ImmutableArray<PolynomialRoot> axis = [.. poles.Where(p => RealPart(p) == 0)];
        if (axis.Length > 0)
        {
            return new Stability(
                StabilityVerdict.Marginal,
                axis,
                $"Układ jest na granicy stabilności: {Describe(axis, "na osi urojonej (Re = 0)")}, a pozostałe bieguny mają Re < 0.");
        }

        string all = poles.Length == 0 ? "układ nie ma biegunów" : $"wszystkie bieguny mają Re < 0 ({string.Join("; ", RootText.Format(poles))})";
        return new Stability(StabilityVerdict.Stable, poles, $"Układ jest stabilny: {all}.");
    }

    // Exact roots are judged exactly; computed roots with a tolerance, so that 1e-17 noise is not a right-half-plane pole.
    private static int RealPart(PolynomialRoot root) => root.Exact is { } exact
        ? exact.Sign
        : Math.Abs(root.Value.Real) <= Tolerance ? 0 : Math.Sign(root.Value.Real);

    private static string Describe(ImmutableArray<PolynomialRoot> poles, string where)
    {
        ImmutableArray<string> texts = RootText.Format(poles);
        return texts.Length == 1
            ? $"biegun {texts[0]} leży {where}"
            : $"bieguny {string.Join("; ", texts)} leżą {where}";
    }
}
