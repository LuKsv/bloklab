// Biblioteki: funkcje wymierne i kryteria stabilności.
using BlokLab.Algebra;
using BlokLab.Engine.Criteria;

// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>
/// The steady-state error <c>e∞</c> of a unity-feedback system for a step, a ramp and a parabola. Two ways that must agree:
/// the error constants (<c>1/(1+Kp)</c>, <c>1/Kv</c>, <c>1/Ka</c> with the infinite and zero cases by the type) and the final value theorem on
/// <c>E/U = 1/(1 + G₀)</c>, which holds only for a stable closed loop.
/// </summary>
// Uchyb ustalony: ze stałych uchybowych i z twierdzenia o wartości końcowej.
public static class SteadyStateError
{
    /// <summary>Computes the error for <paramref name="signal"/> from the open-loop transfer function <paramref name="openLoop"/>.</summary>
    // Uchyb przy sprzężeniu jednostkowym dla sygnału testowego.
    public static SteadyStateResult OfUnityFeedback(RationalFunction openLoop, TestSignal signal)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(openLoop);
        // E/U = 1/(1 + G₀).
        RationalFunction errorTransfer = (RationalFunction.One + openLoop).Inverse();
        // Stabilność układu zamkniętego.
        bool? stable = IsStable(errorTransfer);
        // Uchyb ze stałych.
        SteadyStateValue byConstants = ByConstants(ErrorConstants.Of(openLoop), signal);
        // Uchyb z granicy.
        SteadyStateValue byLimit = ByFinalValue(errorTransfer, signal);
        // Niestabilny: uchyb nie istnieje.
        if (stable == false)
        {
            // Brak ze stałych.
            byConstants = new SteadyStateValue(SteadyStateKind.None);
            // Brak z granicy.
            byLimit = new SteadyStateValue(SteadyStateKind.None);
        }

        // Wynik z obiema metodami.
        return new SteadyStateResult(signal, errorTransfer, stable, byConstants, byLimit);
    }

    /// <summary>The value by the error constants: step <c>1/(1+Kp)</c>, ramp <c>1/Kv</c>, parabola <c>1/Ka</c>; a constant that is infinite gives zero, one that is zero gives an unlimited error.</summary>
    // Uchyb ze stałych uchybowych.
    public static SteadyStateValue ByConstants(ErrorConstants constants, TestSignal signal)
    {
        // Stałe muszą być podane.
        ArgumentNullException.ThrowIfNull(constants);
        // Stała dla sygnału.
        ErrorConstant constant = constants[(int)signal - 1];
        // Nieskończona stała: uchyb zero.
        if (constant.IsInfinite)
        {
            // Zero.
            return new SteadyStateValue(SteadyStateKind.Finite, RationalFunction.Zero);
        }

        // Mianownik: 1 + Kp dla skoku, inaczej Kv albo Ka.
        RationalFunction denominator = signal == TestSignal.Step ? RationalFunction.One + constant.Value! : constant.Value!;
        // Zero w mianowniku: uchyb nieskończony.
        return denominator.IsZero
            ? new SteadyStateValue(SteadyStateKind.Infinite)
            : new SteadyStateValue(SteadyStateKind.Finite, denominator.Inverse());
    }

    /// <summary>The value by the final value theorem: <c>lim s·(E/U)(s)·U(s)</c> for <c>s → 0</c> (the stability of the loop is checked by the caller).</summary>
    // Uchyb z twierdzenia o wartości końcowej: lim s·E(s)·U(s).
    public static SteadyStateValue ByFinalValue(RationalFunction errorTransfer, TestSignal signal)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(errorTransfer);
        // Zerowa transmitancja: uchyb zero.
        if (errorTransfer.IsZero)
        {
            // Zero.
            return new SteadyStateValue(SteadyStateKind.Finite, RationalFunction.Zero);
        }

        // Najniższa potęga s w liczniku.
        (int numeratorOrder, Polynomial numeratorLowest) = ErrorConstants.Lowest(errorTransfer.Numerator);
        // Najniższa potęga s w mianowniku.
        (int denominatorOrder, Polynomial denominatorLowest) = ErrorConstants.Lowest(errorTransfer.Denominator);
        // s · U(s) = s^(1 − k): the power of s in front of E/U at the origin.
        int order = numeratorOrder - denominatorOrder + 1 - (int)signal;
        // Wynik zależny od potęgi s.
        return order switch
        {
            // Dodatnia: zero.
            > 0 => new SteadyStateValue(SteadyStateKind.Finite, RationalFunction.Zero),
            // Zero: iloraz współczynników.
            0 => new SteadyStateValue(SteadyStateKind.Finite, new RationalFunction(numeratorLowest, denominatorLowest)),
            // Ujemna: nieskończoność.
            _ => new SteadyStateValue(SteadyStateKind.Infinite),
        };
    }

    // The poles of E/U are the closed-loop poles: all of them must lie in the open left half-plane.
    internal static bool? IsStable(RationalFunction errorTransfer)
    {
        // Wielomian charakterystyczny z mianownika.
        CharacteristicInput input = CharacteristicPolynomial.FromPolynomial(errorTransfer.Denominator);
        // Z parametrami nie rozstrzygamy.
        if (input.Polynomial is not { IsNumeric: true } polynomial)
        {
            // Nie wiadomo.
            return null;
        }

        // Bez biegunów: stabilny.
        if (errorTransfer.Denominator.Degree(Symbol.S) < 1)
        {
            // Stabilny.
            return true;
        }

        // Kryterium Routha.
        return RouthCriterion.Judge(polynomial)?.Stability == RouthStability.AsymptoticallyStable;
    }
}
