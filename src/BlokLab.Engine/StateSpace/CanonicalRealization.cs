// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>Builds the controllable and the observable canonical state-space form of a proper transfer function of <c>s</c> (parameters allowed in the coefficients).</summary>
// Realizacja transmitancji w postaci kanonicznej.
public static class CanonicalRealization
{
    /// <summary>The model of the given form with <c>G(s) = C(sI − A)⁻¹B + D</c>.</summary>
    /// <exception cref="ArgumentException">The transfer is improper, constant (nothing to realize), has a symbol-dependent leading coefficient in the denominator, or is of too high an order.</exception>
    // Model w wybranej postaci.
    public static StateSpaceModel Of(RationalFunction transfer, CanonicalForm form)
    {
        // Współczynniki.
        (RationalFunction[] a, RationalFunction[] b, RationalFunction d) = Coefficients(transfer);
        // Rząd.
        int n = a.Length;
        // Macierz Frobeniusa (ostatni wiersz: −a).
        RationalMatrix companion = new(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => r < n - 1 ? (c == r + 1 ? RationalFunction.One : RationalFunction.Zero) : -a[c])));
        // Wejście w ostatnim stanie.
        RationalMatrix input = new(Enumerable.Range(0, n).Select(r => new[] { r == n - 1 ? RationalFunction.One : RationalFunction.Zero }));
        // Wyjście: współczynniki b.
        RationalMatrix output = new([b]);
        // Wyraz bezpośredni.
        RationalMatrix direct = new([[d]]);
        // Sterowalna albo jej transpozycja (obserwowalna).
        return form == CanonicalForm.Controllable
            ? new StateSpaceModel(companion, input, output, direct)
            : new StateSpaceModel(companion.Transpose(), output.Transpose(), input.Transpose(), direct);
    }

    /// <summary>
    /// The pieces of the realization: <c>a₀ … aₙ₋₁</c> of the monic denominator <c>sⁿ + aₙ₋₁sⁿ⁻¹ + … + a₀</c>, <c>b₀ … bₙ₋₁</c> of the numerator
    /// after the direct term <c>d</c> is taken out (<c>N = d·D + (bₙ₋₁sⁿ⁻¹ + … + b₀)</c>), in this order from the lowest power.
    /// </summary>
    // Współczynniki a, b i wyraz bezpośredni d.
    public static (RationalFunction[] A, RationalFunction[] B, RationalFunction D) Coefficients(RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Zero nie ma realizacji.
        if (transfer.IsZero)
        {
            // Błąd.
            throw new ArgumentException("Transmitancja równa zero nie ma realizacji w przestrzeni stanu (brak stanów).", nameof(transfer));
        }

        // Coefficients from the highest power of s, as functions of the parameters.
        RationalFunction[] denominator = [.. transfer.Denominator.CoefficientsIn(Symbol.S).Select(RationalFunction.FromPolynomial)];
        // Współczynniki licznika od najwyższej potęgi.
        RationalFunction[] numerator = [.. transfer.Numerator.CoefficientsIn(Symbol.S).Select(RationalFunction.FromPolynomial)];
        // Rząd.
        int n = denominator.Length - 1;
        // Stała nie ma stanów.
        if (n < 1)
        {
            // Błąd.
            throw new ArgumentException("Transmitancja jest stałą (stopień mianownika 0): nie ma stanów do opisania.", nameof(transfer));
        }

        // Za wysoki rząd.
        if (n > StateSpaceModel.MaxOrder)
        {
            // Błąd.
            throw new ArgumentException($"Rząd układu jest za wysoki (najwyżej {StateSpaceModel.MaxOrder}).", nameof(transfer));
        }

        // Licznik wyższego stopnia niż mianownik.
        if (numerator.Length - 1 > n)
        {
            // Błąd.
            throw new ArgumentException("Transmitancja jest niewłaściwa (stopień licznika większy od stopnia mianownika): nie ma realizacji w przestrzeni stanu.", nameof(transfer));
        }

        // Współczynnik przy najwyższej potędze.
        RationalFunction lead = denominator[0];
        // Mianownik unormowany.
        RationalFunction[] monic = [.. denominator.Select(c => c / lead)];
        // Licznik dopełniony zerami do długości mianownika.
        RationalFunction[] padded = [.. Enumerable.Repeat(RationalFunction.Zero, n + 1 - numerator.Length), .. numerator.Select(c => c / lead)];
        // Wyraz bezpośredni d.
        RationalFunction direct = padded[0];
        // N - d·D has degree below n; its coefficients from the highest power are padded[i] - d·monic[i] for i = 1…n.
        RationalFunction[] b = [.. Enumerable.Range(1, n).Select(i => padded[i] - (direct * monic[i])).Reverse()];
        // Współczynniki a od najniższej potęgi.
        RationalFunction[] a = [.. monic.Skip(1).Reverse()];
        // Wynik.
        return (a, b, direct);
    }
}
