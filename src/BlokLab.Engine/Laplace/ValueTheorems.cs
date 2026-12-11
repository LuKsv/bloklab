using BlokLab.Algebra;
using BlokLab.Engine.SteadyState;

namespace BlokLab.Engine.Laplace;

/// <summary>The initial value theorem <c>y(0+) = lim s·Y(s)</c> for <c>s → ∞</c> and the final value theorem <c>y(∞) = lim s·Y(s)</c> for <c>s → 0</c>, with their conditions.</summary>
public static class ValueTheorems
{
    /// <summary>The value <c>y(0+)</c>: the ratio of the leading terms of <c>sY(s)</c>.</summary>
    /// <remarks>The theorem needs a Y(s) that is strictly proper; an improper Y(s) means an impulse at t = 0, so there is no value.</remarks>
    public static ValueTheoremResult Initial(RationalFunction output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (output.IsZero)
        {
            return new ValueTheoremResult(true, RationalFunction.Zero, null);
        }

        int numerator = output.Numerator.Degree(Symbol.S);
        int denominator = output.Denominator.Degree(Symbol.S);
        if (numerator >= denominator)
        {
            return new ValueTheoremResult(false, null, "Y(s) nie jest funkcją właściwą (stopień licznika nie jest mniejszy od stopnia mianownika): w chwili 0 odpowiedź zawiera impuls, więc nie ma wartości początkowej.");
        }

        if (numerator + 1 < denominator)
        {
            return new ValueTheoremResult(true, RationalFunction.Zero, null);
        }

        // s·Y(s) has equal degrees: the limit is the ratio of the leading coefficients.
        Polynomial top = output.Numerator.CoefficientsIn(Symbol.S)[0];
        Polynomial bottom = output.Denominator.CoefficientsIn(Symbol.S)[0];
        return new ValueTheoremResult(true, new RationalFunction(top, bottom), null);
    }

    /// <summary>The value <c>y(∞)</c>: <c>sY(s)</c> at <c>s = 0</c>, only when all poles of <c>sY(s)</c> lie in the open left half-plane.</summary>
    public static ValueTheoremResult Final(RationalFunction output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (output.IsZero)
        {
            return new ValueTheoremResult(true, RationalFunction.Zero, null);
        }

        RationalFunction product = output * RationalFunction.Of(Symbol.S);
        bool? stable = SteadyStateError.IsStable(product);
        if (stable is null)
        {
            return new ValueTheoremResult(null, null, "Nie da się rozstrzygnąć, czy twierdzenie o wartości końcowej można stosować: bieguny zależą od parametrów. Sprawdź najpierw stabilność dla tych parametrów.");
        }

        if (stable == false)
        {
            return new ValueTheoremResult(false, null, "s·Y(s) ma biegun w prawej półpłaszczyźnie albo na osi urojonej (także biegun w zerze po skróceniu), więc odpowiedź nie ustala się i twierdzenie nie ma zastosowania.");
        }

        return new ValueTheoremResult(true, product.Substitute(Symbol.S, RationalFunction.Zero), null);
    }
}
