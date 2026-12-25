// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Partial fractions of <c>N(s) / (c · Π Fᵢᵏⁱ)</c> over known factors (<see cref="ParamFactorization"/>): the unknown
/// numerators come from comparing the coefficients of the powers of s, an exact linear system on rational functions of
/// the parameters (Gauss–Jordan).
/// </summary>
// Rozkład na ułamki proste z parametrami; klasa statyczna.
public static class ParamPartialFractions
{
    /// <summary>
    /// The fractions in the order of the factors and by growing power; zero numerators left out.
    /// The numerator must have a lower degree than the denominator.
    /// </summary>
    // Ułamki proste licznik/(stała · Π czynników).
    public static List<ParamFraction> Of(ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors)
    {
        // Licznik nie może być null.
        ArgumentNullException.ThrowIfNull(numerator);
        // Stała nie może być null.
        ArgumentNullException.ThrowIfNull(constant);
        // Czynniki nie mogą być null.
        ArgumentNullException.ThrowIfNull(factors);
        // Licznik zero…
        if (numerator.IsZero)
        {
            // …brak ułamków.
            return [];
        }

        // Mianownik unormowany.
        ParamPolynomial monic = factors.Aggregate(ParamPolynomial.One, (product, f) => product * f.Factor.Base.Pow(f.Power));
        // Stopień.
        int n = monic.Degree;
        // Funkcja niewłaściwa…
        if (numerator.Degree >= n)
        {
            // …błąd programu.
            throw new ArgumentException("The function is not proper.", nameof(numerator));
        }

        // Licznik po podzieleniu przez stałą.
        ParamPolynomial target = numerator * constant.Inverse();
        // Kolumny układu.
        var columns = new List<ParamPolynomial>();
        // Dla każdego czynnika…
        foreach ((ParamFactor factor, int power) in factors)
        {
            // …i potęgi…
            for (int j = 1; j <= power; j++)
            {
                // …dopełnienie mianownika…
                ParamPolynomial cofactor = monic.DivideWithRemainder(factor.Base.Pow(j), out _);
                // …dla każdego stopnia licznika…
                for (int d = 0; d < factor.Base.Degree; d++)
                {
                    // …kolumna.
                    columns.Add(cofactor * ParamPolynomial.S.Pow(d));
                }
            }
        }

        // Rozwiązanie.
        RationalFunction[] solution = Solve(columns, target, n);
        // Ułamki.
        var fractions = new List<ParamFraction>();
        // Pozycja w rozwiązaniu.
        int index = 0;
        // Dla każdego czynnika…
        foreach ((ParamFactor factor, int power) in factors)
        {
            // …i potęgi…
            for (int j = 1; j <= power; j++)
            {
                // …stopień…
                int degree = factor.Base.Degree;
                // …licznik…
                ParamPolynomial top = ParamPolynomial.FromAscending(solution.Skip(index).Take(degree));
                // …dalej…
                index += degree;
                // …niezerowy…
                if (!top.IsZero)
                {
                    // …dodajemy.
                    fractions.Add(new ParamFraction(factor, j, top));
                }
            }
        }

        // Wynik.
        return fractions;
    }

    // Σ x_k · column_k = target, comparing the n coefficients of s⁰ … sⁿ⁻¹.
    private static RationalFunction[] Solve(List<ParamPolynomial> columns, ParamPolynomial target, int n)
    {
        // Liczba niewiadomych.
        int m = columns.Count;
        // Macierz rozszerzona.
        var matrix = new RationalFunction[n][];
        // Dla każdego wiersza…
        for (int row = 0; row < n; row++)
        {
            // …wiersz…
            matrix[row] = new RationalFunction[m + 1];
            // …kolumny…
            for (int column = 0; column < m; column++)
            {
                // …współczynnik…
                matrix[row][column] = Surds.Reduce(columns[column][row]);
            }

            // …prawa strona.
            matrix[row][m] = Surds.Reduce(target[row]);
        }

        // Wiersz elementu głównego.
        int pivotRow = 0;
        // Kolumny elementów głównych.
        var pivots = new int[n];
        // Brak.
        Array.Fill(pivots, -1);
        // Dla każdej kolumny…
        for (int column = 0; column < m && pivotRow < n; column++)
        {
            // …niezerowy…
            int found = Array.FindIndex(matrix, pivotRow, row => !row[column].IsZero);
            // …brak…
            if (found < 0)
            {
                // …dalej.
                continue;
            }

            // …zamiana…
            (matrix[pivotRow], matrix[found]) = (matrix[found], matrix[pivotRow]);
            // …element główny…
            RationalFunction pivot = matrix[pivotRow][column];
            // …dzielimy…
            for (int k = column; k <= m; k++)
            {
                // …wiersz.
                matrix[pivotRow][k] = Surds.Reduce(matrix[pivotRow][k] / pivot);
            }

            // …dla każdego wiersza…
            for (int row = 0; row < n; row++)
            {
                // …innego, niezerowego…
                if (row != pivotRow && !matrix[row][column].IsZero)
                {
                    // …mnożnik…
                    RationalFunction factor = matrix[row][column];
                    // …odejmujemy…
                    for (int k = column; k <= m; k++)
                    {
                        // …wiersz główny.
                        matrix[row][k] = Surds.Reduce(matrix[row][k] - (factor * matrix[pivotRow][k]));
                    }
                }
            }

            // …zapamiętujemy…
            pivots[pivotRow] = column;
            // …dalej.
            pivotRow++;
        }

        // Wynik…
        var result = new RationalFunction[m];
        // …zera.
        Array.Fill(result, RationalFunction.Zero);
        // Dla każdego wiersza…
        for (int row = 0; row < n; row++)
        {
            // …z elementem głównym…
            if (pivots[row] >= 0)
            {
                // …wartość.
                result[pivots[row]] = matrix[row][m];
            }
        }

        // Wynik.
        return result;
    }
}
