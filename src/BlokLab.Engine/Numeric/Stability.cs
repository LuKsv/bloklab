// Biblioteki: niezmienne tablice i pierwiastki.
using System.Collections.Immutable;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>Stability of a transfer from its poles, with a Polish justification naming the deciding poles.</summary>
// Stabilność układu z biegunów: werdykt, bieguny decydujące i opis.
public sealed record Stability(StabilityVerdict Verdict, ImmutableArray<PolynomialRoot> DecidingPoles, string Explanation)
{
    // Tolerancja części rzeczywistej dla biegunów przybliżonych.
    private const double Tolerance = 1e-9;

    /// <summary>Judges the poles: stable, marginal or unstable.</summary>
    // Ocenia stabilność.
    public static Stability Of(PolesAndZeros polesAndZeros)
    {
        // Bieguny i zera muszą być podane.
        ArgumentNullException.ThrowIfNull(polesAndZeros);
        // Bieguny.
        ImmutableArray<PolynomialRoot> poles = polesAndZeros.Poles;
        // Bieguny w prawej półpłaszczyźnie.
        ImmutableArray<PolynomialRoot> right = [.. poles.Where(p => RealPart(p) > 0)];
        // Choć jeden: układ niestabilny.
        if (right.Length > 0)
        {
            // Werdykt niestabilny.
            return new Stability(
                StabilityVerdict.Unstable,
                right,
                $"Układ jest niestabilny: {Describe(right, "w prawej półpłaszczyźnie (Re > 0)")}.");
        }

        // Bieguny na osi urojonej.
        ImmutableArray<PolynomialRoot> axis = [.. poles.Where(p => RealPart(p) == 0)];
        // Choć jeden: granica stabilności.
        if (axis.Length > 0)
        {
            // Werdykt na granicy.
            return new Stability(
                StabilityVerdict.Marginal,
                axis,
                $"Układ jest na granicy stabilności: {Describe(axis, "na osi urojonej (Re = 0)")}, a pozostałe bieguny mają Re < 0.");
        }

        // Opis, gdy wszystkie bieguny są po lewej.
        string all = poles.Length == 0 ? "układ nie ma biegunów" : $"wszystkie bieguny mają Re < 0 ({string.Join("; ", RootText.Format(poles))})";
        // Werdykt stabilny.
        return new Stability(StabilityVerdict.Stable, poles, $"Układ jest stabilny: {all}.");
    }

    // Exact roots are judged exactly; computed roots with a tolerance, so that 1e-17 noise is not a right-half-plane pole.
    private static int RealPart(PolynomialRoot root) => root.Exact is { } exact
        ? exact.Sign
        : Math.Abs(root.Value.Real) <= Tolerance ? 0 : Math.Sign(root.Value.Real);

    // Opis położenia biegunów.
    private static string Describe(ImmutableArray<PolynomialRoot> poles, string where)
    {
        // Bieguny jako teksty.
        ImmutableArray<string> texts = RootText.Format(poles);
        // Jeden biegun albo kilka.
        return texts.Length == 1
            ? $"biegun {texts[0]} leży {where}"
            : $"bieguny {string.Join("; ", texts)} leżą {where}";
    }
}
