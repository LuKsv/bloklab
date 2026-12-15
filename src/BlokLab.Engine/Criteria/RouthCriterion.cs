using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Criteria;

/// <summary>Counts the roots of a numeric characteristic polynomial in the half-planes by the Routh table.</summary>
public static class RouthCriterion
{
    /// <summary>
    /// The verdict for a polynomial without parameters: the table is built with the ε method and the auxiliary polynomials, the sign changes
    /// of the first column give the roots in the right half-plane and the auxiliary polynomial the roots on the imaginary axis.
    /// Returns null for a polynomial with a parameter (the conditions on the parameter are the next step) or when the table cannot be finished.
    /// </summary>
    public static RouthVerdict? Judge(CharacteristicPolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return polynomial.IsNumeric ? Judge(RouthTable.Build(polynomial, resolveSpecialCases: true)) : null;
    }

    /// <summary>The verdict from a finished table of a numeric polynomial, otherwise null.</summary>
    public static RouthVerdict? Judge(RouthTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (!table.IsComplete || !table.Polynomial.IsNumeric || table.FirstColumnSigns.Any(sign => sign is null))
        {
            return null;
        }

        int degree = table.Polynomial.Degree;
        int[] signs = [.. table.FirstColumnSigns.Select(sign => sign!.Value)];
        int right = Changes(signs);
        int axis = 0;
        bool multiple = false;
        if (table.Auxiliaries.FirstOrDefault() is { } auxiliary)
        {
            // The roots of the auxiliary polynomial are symmetric: as many on the left as on the right; the rest lie on the axis.
            // A second zero row inside the table means the roots of the first one are repeated.
            int auxiliaryRight = Changes(signs.Skip(auxiliary.RowIndex - 1).ToArray());
            axis = auxiliary.Power - (2 * auxiliaryRight);
            multiple = table.Auxiliaries.Length > 1 || HasMultipleRoots(auxiliary);
        }

        int left = degree - right - axis;
        (RouthStability stability, string why) = (right, axis, multiple) switch
        {
            ( > 0, _, _) => (RouthStability.Unstable, $"W pierwszej kolumnie są {right} zmiany znaku, więc {right} pierwiastków leży w prawej półpłaszczyźnie: układ jest niestabilny."),
            (_, > 0, true) => (RouthStability.Unstable, "Wielomian pomocniczy ma pierwiastki wielokrotne na osi urojonej, więc odpowiedź rośnie: układ jest niestabilny."),
            (_, > 0, false) => (RouthStability.Marginal, $"Pierwsza kolumna nie zmienia znaku, ale {axis} prostych pierwiastków leży na osi urojonej: układ jest na granicy stabilności."),
            _ => (RouthStability.AsymptoticallyStable, "Pierwsza kolumna nie zmienia znaku i nie ma wiersza zerowego, więc wszystkie pierwiastki leżą w lewej półpłaszczyźnie: układ jest asymptotycznie stabilny."),
        };
        return new RouthVerdict(stability, right, axis, left, multiple, why);
    }

    // The number of sign changes along the first column (zeros are skipped).
    private static int Changes(int[] signs)
    {
        int[] nonZero = [.. signs.Where(sign => sign != 0)];
        return nonZero.Zip(nonZero.Skip(1)).Count(pair => pair.First != pair.Second);
    }

    // A multiple root of the auxiliary polynomial shows as a non-trivial common factor with its derivative.
    private static bool HasMultipleRoots(RouthAuxiliary auxiliary)
    {
        UnivariatePolynomial polynomial = UnivariatePolynomial.FromPolynomial(auxiliary.ToFunction().Numerator, Symbol.S);
        UnivariatePolynomial derivative = UnivariatePolynomial.FromPolynomial(auxiliary.ToDerivative().Numerator, Symbol.S);
        return !derivative.IsZero && UnivariatePolynomial.Gcd(polynomial, derivative).Degree >= 1;
    }
}
