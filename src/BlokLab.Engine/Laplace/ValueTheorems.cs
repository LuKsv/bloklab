// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Engine.SteadyState;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>The initial value theorem <c>y(0+) = lim s·Y(s)</c> for <c>s → ∞</c> and the final value theorem <c>y(∞) = lim s·Y(s)</c> for <c>s → 0</c>, with their conditions.</summary>
// Twierdzenia o wartości początkowej i końcowej; klasa statyczna.
public static class ValueTheorems
{
    /// <summary>The value <c>y(0+)</c>: the ratio of the leading terms of <c>sY(s)</c>.</summary>
    /// <remarks>The theorem needs a Y(s) that is strictly proper; an improper Y(s) means an impulse at t = 0, so there is no value.</remarks>
    // y(0⁺) = lim sY(s) dla s → ∞.
    public static ValueTheoremResult Initial(RationalFunction output)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(output);
        // Zero…
        if (output.IsZero)
        {
            // …zero.
            return new ValueTheoremResult(true, RationalFunction.Zero, null);
        }

        // Stopień licznika.
        int numerator = output.Numerator.Degree(Symbol.S);
        // Stopień mianownika.
        int denominator = output.Denominator.Degree(Symbol.S);
        // Funkcja niewłaściwa…
        if (numerator >= denominator)
        {
            // …nie działa.
            return new ValueTheoremResult(false, null, "Y(s) nie jest funkcją właściwą (stopień licznika nie jest mniejszy od stopnia mianownika): w chwili 0 odpowiedź zawiera impuls, więc nie ma wartości początkowej.");
        }

        // Licznik dużo niższy…
        if (numerator + 1 < denominator)
        {
            // …zero.
            return new ValueTheoremResult(true, RationalFunction.Zero, null);
        }

        // s·Y(s) has equal degrees: the limit is the ratio of the leading coefficients.
        Polynomial top = output.Numerator.CoefficientsIn(Symbol.S)[0];
        // Współczynnik wiodący mianownika.
        Polynomial bottom = output.Denominator.CoefficientsIn(Symbol.S)[0];
        // Iloraz.
        return new ValueTheoremResult(true, new RationalFunction(top, bottom), null);
    }

    /// <summary>The value <c>y(∞)</c>: <c>sY(s)</c> at <c>s = 0</c>, only when all poles of <c>sY(s)</c> lie in the open left half-plane.</summary>
    // y(∞) = lim sY(s) dla s → 0.
    public static ValueTheoremResult Final(RationalFunction output)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(output);
        // Zero…
        if (output.IsZero)
        {
            // …zero.
            return new ValueTheoremResult(true, RationalFunction.Zero, null);
        }

        // s·Y(s).
        RationalFunction product = output * RationalFunction.Of(Symbol.S);
        // Czy stabilne.
        bool? stable = SteadyStateError.IsStable(product);
        // Nie wiadomo…
        if (stable is null)
        {
            // …nie rozstrzygnięte.
            return new ValueTheoremResult(null, null, "Nie da się rozstrzygnąć, czy twierdzenie o wartości końcowej można stosować: bieguny zależą od parametrów. Sprawdź najpierw stabilność dla tych parametrów.");
        }

        // Niestabilne…
        if (stable == false)
        {
            // …nie działa.
            return new ValueTheoremResult(false, null, "s·Y(s) ma biegun w prawej półpłaszczyźnie albo na osi urojonej (także biegun w zerze po skróceniu), więc odpowiedź nie ustala się i twierdzenie nie ma zastosowania.");
        }

        // Wartość w zerze.
        return new ValueTheoremResult(true, product.Substitute(Symbol.S, RationalFunction.Zero), null);
    }
}
