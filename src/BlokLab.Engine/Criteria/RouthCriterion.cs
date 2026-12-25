// Biblioteki: funkcje wymierne i pierwiastki.
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>Counts the roots of a numeric characteristic polynomial in the half-planes by the Routh table.</summary>
// Werdykt z tablicy Routha: liczba pierwiastków po prawej, na osi i po lewej.
public static class RouthCriterion
{
    /// <summary>
    /// The verdict for a polynomial without parameters: the table is built with the ε method and the auxiliary polynomials, the sign changes
    /// of the first column give the roots in the right half-plane and the auxiliary polynomial the roots on the imaginary axis.
    /// Returns null for a polynomial with a parameter (the conditions on the parameter are the next step) or when the table cannot be finished.
    /// </summary>
    // Werdykt dla wielomianu liczbowego.
    public static RouthVerdict? Judge(CharacteristicPolynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Tablica z przypadkami szczególnymi.
        return polynomial.IsNumeric ? Judge(RouthTable.Build(polynomial, resolveSpecialCases: true)) : null;
    }

    /// <summary>The verdict from a finished table of a numeric polynomial, otherwise null.</summary>
    // Werdykt z gotowej tablicy.
    public static RouthVerdict? Judge(RouthTable table)
    {
        // Tablica musi być podana.
        ArgumentNullException.ThrowIfNull(table);
        // Tylko pełna tablica liczbowa ze znanymi znakami.
        if (!table.IsComplete || !table.Polynomial.IsNumeric || table.FirstColumnSigns.Any(sign => sign is null))
        {
            // Brak werdyktu.
            return null;
        }

        // Stopień.
        int degree = table.Polynomial.Degree;
        // Znaki pierwszej kolumny.
        int[] signs = [.. table.FirstColumnSigns.Select(sign => sign!.Value)];
        // Zmiany znaku = pierwiastki po prawej.
        int right = Changes(signs);
        // Pierwiastki na osi.
        int axis = 0;
        // Pierwiastki wielokrotne na osi.
        bool multiple = false;
        // Był wiersz zerowy.
        if (table.Auxiliaries.FirstOrDefault() is { } auxiliary)
        {
            // The roots of the auxiliary polynomial are symmetric: as many on the left as on the right; the rest lie on the axis.
            // A second zero row inside the table means the roots of the first one are repeated.
            int auxiliaryRight = Changes(signs.Skip(auxiliary.RowIndex - 1).ToArray());
            // Pierwiastki na osi z wielomianu pomocniczego.
            axis = auxiliary.Power - (2 * auxiliaryRight);
            // Wielokrotne, gdy drugi wiersz zerowy albo wspólny czynnik z pochodną.
            multiple = table.Auxiliaries.Length > 1 || HasMultipleRoots(auxiliary);
        }

        // Pierwiastki po lewej.
        int left = degree - right - axis;
        // Werdykt i uzasadnienie.
        (RouthStability stability, string why) = (right, axis, multiple) switch
        {
            // Są po prawej: niestabilny.
            ( > 0, _, _) => (RouthStability.Unstable, $"W pierwszej kolumnie są {right} zmiany znaku, więc {right} pierwiastków leży w prawej półpłaszczyźnie: układ jest niestabilny."),
            // Wielokrotne na osi: niestabilny.
            (_, > 0, true) => (RouthStability.Unstable, "Wielomian pomocniczy ma pierwiastki wielokrotne na osi urojonej, więc odpowiedź rośnie: układ jest niestabilny."),
            // Pojedyncze na osi: granica.
            (_, > 0, false) => (RouthStability.Marginal, $"Pierwsza kolumna nie zmienia znaku, ale {axis} prostych pierwiastków leży na osi urojonej: układ jest na granicy stabilności."),
            // Wszystkie po lewej: stabilny.
            _ => (RouthStability.AsymptoticallyStable, "Pierwsza kolumna nie zmienia znaku i nie ma wiersza zerowego, więc wszystkie pierwiastki leżą w lewej półpłaszczyźnie: układ jest asymptotycznie stabilny."),
        };
        // Werdykt.
        return new RouthVerdict(stability, right, axis, left, multiple, why);
    }

    // The number of sign changes along the first column (zeros are skipped).
    private static int Changes(int[] signs)
    {
        // Znaki bez zer.
        int[] nonZero = [.. signs.Where(sign => sign != 0)];
        // Pary sąsiednich o różnym znaku.
        return nonZero.Zip(nonZero.Skip(1)).Count(pair => pair.First != pair.Second);
    }

    // A multiple root of the auxiliary polynomial shows as a non-trivial common factor with its derivative.
    private static bool HasMultipleRoots(RouthAuxiliary auxiliary)
    {
        // Wielomian pomocniczy.
        UnivariatePolynomial polynomial = UnivariatePolynomial.FromPolynomial(auxiliary.ToFunction().Numerator, Symbol.S);
        // Jego pochodna.
        UnivariatePolynomial derivative = UnivariatePolynomial.FromPolynomial(auxiliary.ToDerivative().Numerator, Symbol.S);
        // Wspólny czynnik stopnia ≥ 1.
        return !derivative.IsZero && UnivariatePolynomial.Gcd(polynomial, derivative).Degree >= 1;
    }
}
