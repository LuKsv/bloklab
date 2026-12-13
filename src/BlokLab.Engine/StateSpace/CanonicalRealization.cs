using BlokLab.Algebra;

namespace BlokLab.Engine.StateSpace;

/// <summary>Builds the controllable and the observable canonical state-space form of a proper transfer function of <c>s</c> (parameters allowed in the coefficients).</summary>
public static class CanonicalRealization
{
    /// <summary>The model of the given form with <c>G(s) = C(sI − A)⁻¹B + D</c>.</summary>
    /// <exception cref="ArgumentException">The transfer is improper, constant (nothing to realize), has a symbol-dependent leading coefficient in the denominator, or is of too high an order.</exception>
    public static StateSpaceModel Of(RationalFunction transfer, CanonicalForm form)
    {
        (RationalFunction[] a, RationalFunction[] b, RationalFunction d) = Coefficients(transfer);
        int n = a.Length;
        RationalMatrix companion = new(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => r < n - 1 ? (c == r + 1 ? RationalFunction.One : RationalFunction.Zero) : -a[c])));
        RationalMatrix input = new(Enumerable.Range(0, n).Select(r => new[] { r == n - 1 ? RationalFunction.One : RationalFunction.Zero }));
        RationalMatrix output = new([b]);
        RationalMatrix direct = new([[d]]);
        return form == CanonicalForm.Controllable
            ? new StateSpaceModel(companion, input, output, direct)
            : new StateSpaceModel(companion.Transpose(), output.Transpose(), input.Transpose(), direct);
    }

    /// <summary>
    /// The pieces of the realization: <c>a₀ … aₙ₋₁</c> of the monic denominator <c>sⁿ + aₙ₋₁sⁿ⁻¹ + … + a₀</c>, <c>b₀ … bₙ₋₁</c> of the numerator
    /// after the direct term <c>d</c> is taken out (<c>N = d·D + (bₙ₋₁sⁿ⁻¹ + … + b₀)</c>), in this order from the lowest power.
    /// </summary>
    public static (RationalFunction[] A, RationalFunction[] B, RationalFunction D) Coefficients(RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        if (transfer.IsZero)
        {
            throw new ArgumentException("Transmitancja równa zero nie ma realizacji w przestrzeni stanu (brak stanów).", nameof(transfer));
        }

        // Coefficients from the highest power of s, as functions of the parameters.
        RationalFunction[] denominator = [.. transfer.Denominator.CoefficientsIn(Symbol.S).Select(RationalFunction.FromPolynomial)];
        RationalFunction[] numerator = [.. transfer.Numerator.CoefficientsIn(Symbol.S).Select(RationalFunction.FromPolynomial)];
        int n = denominator.Length - 1;
        if (n < 1)
        {
            throw new ArgumentException("Transmitancja jest stałą (stopień mianownika 0): nie ma stanów do opisania.", nameof(transfer));
        }

        if (n > StateSpaceModel.MaxOrder)
        {
            throw new ArgumentException($"Rząd układu jest za wysoki (najwyżej {StateSpaceModel.MaxOrder}).", nameof(transfer));
        }

        if (numerator.Length - 1 > n)
        {
            throw new ArgumentException("Transmitancja jest niewłaściwa (stopień licznika większy od stopnia mianownika): nie ma realizacji w przestrzeni stanu.", nameof(transfer));
        }

        RationalFunction lead = denominator[0];
        RationalFunction[] monic = [.. denominator.Select(c => c / lead)];
        RationalFunction[] padded = [.. Enumerable.Repeat(RationalFunction.Zero, n + 1 - numerator.Length), .. numerator.Select(c => c / lead)];
        RationalFunction direct = padded[0];
        // N - d·D has degree below n; its coefficients from the highest power are padded[i] - d·monic[i] for i = 1…n.
        RationalFunction[] b = [.. Enumerable.Range(1, n).Select(i => padded[i] - (direct * monic[i])).Reverse()];
        RationalFunction[] a = [.. monic.Skip(1).Reverse()];
        return (a, b, direct);
    }
}
