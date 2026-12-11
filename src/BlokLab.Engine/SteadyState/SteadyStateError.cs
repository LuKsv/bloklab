using BlokLab.Algebra;
using BlokLab.Engine.Criteria;

namespace BlokLab.Engine.SteadyState;

/// <summary>
/// The steady-state error <c>e∞</c> of a unity-feedback system for a step, a ramp and a parabola. Two ways that must agree:
/// the error constants (<c>1/(1+Kp)</c>, <c>1/Kv</c>, <c>1/Ka</c> with the infinite and zero cases by the type) and the final value theorem on
/// <c>E/U = 1/(1 + G₀)</c>, which holds only for a stable closed loop.
/// </summary>
public static class SteadyStateError
{
    /// <summary>Computes the error for <paramref name="signal"/> from the open-loop transfer function <paramref name="openLoop"/>.</summary>
    public static SteadyStateResult OfUnityFeedback(RationalFunction openLoop, TestSignal signal)
    {
        ArgumentNullException.ThrowIfNull(openLoop);
        RationalFunction errorTransfer = (RationalFunction.One + openLoop).Inverse();
        bool? stable = IsStable(errorTransfer);
        SteadyStateValue byConstants = ByConstants(ErrorConstants.Of(openLoop), signal);
        SteadyStateValue byLimit = ByFinalValue(errorTransfer, signal);
        if (stable == false)
        {
            byConstants = new SteadyStateValue(SteadyStateKind.None);
            byLimit = new SteadyStateValue(SteadyStateKind.None);
        }

        return new SteadyStateResult(signal, errorTransfer, stable, byConstants, byLimit);
    }

    /// <summary>The value by the error constants: step <c>1/(1+Kp)</c>, ramp <c>1/Kv</c>, parabola <c>1/Ka</c>; a constant that is infinite gives zero, one that is zero gives an unlimited error.</summary>
    public static SteadyStateValue ByConstants(ErrorConstants constants, TestSignal signal)
    {
        ArgumentNullException.ThrowIfNull(constants);
        ErrorConstant constant = constants[(int)signal - 1];
        if (constant.IsInfinite)
        {
            return new SteadyStateValue(SteadyStateKind.Finite, RationalFunction.Zero);
        }

        RationalFunction denominator = signal == TestSignal.Step ? RationalFunction.One + constant.Value! : constant.Value!;
        return denominator.IsZero
            ? new SteadyStateValue(SteadyStateKind.Infinite)
            : new SteadyStateValue(SteadyStateKind.Finite, denominator.Inverse());
    }

    /// <summary>The value by the final value theorem: <c>lim s·(E/U)(s)·U(s)</c> for <c>s → 0</c> (the stability of the loop is checked by the caller).</summary>
    public static SteadyStateValue ByFinalValue(RationalFunction errorTransfer, TestSignal signal)
    {
        ArgumentNullException.ThrowIfNull(errorTransfer);
        if (errorTransfer.IsZero)
        {
            return new SteadyStateValue(SteadyStateKind.Finite, RationalFunction.Zero);
        }

        (int numeratorOrder, Polynomial numeratorLowest) = ErrorConstants.Lowest(errorTransfer.Numerator);
        (int denominatorOrder, Polynomial denominatorLowest) = ErrorConstants.Lowest(errorTransfer.Denominator);
        // s · U(s) = s^(1 − k): the power of s in front of E/U at the origin.
        int order = numeratorOrder - denominatorOrder + 1 - (int)signal;
        return order switch
        {
            > 0 => new SteadyStateValue(SteadyStateKind.Finite, RationalFunction.Zero),
            0 => new SteadyStateValue(SteadyStateKind.Finite, new RationalFunction(numeratorLowest, denominatorLowest)),
            _ => new SteadyStateValue(SteadyStateKind.Infinite),
        };
    }

    // The poles of E/U are the closed-loop poles: all of them must lie in the open left half-plane.
    internal static bool? IsStable(RationalFunction errorTransfer)
    {
        CharacteristicInput input = CharacteristicPolynomial.FromPolynomial(errorTransfer.Denominator);
        if (input.Polynomial is not { IsNumeric: true } polynomial)
        {
            return null;
        }

        if (errorTransfer.Denominator.Degree(Symbol.S) < 1)
        {
            return true;
        }

        return RouthCriterion.Judge(polynomial)?.Stability == RouthStability.AsymptoticallyStable;
    }
}
