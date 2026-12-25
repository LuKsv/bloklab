// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Calculates polynomial matrix determinants with fraction-free Bareiss elimination.</summary>
// Wyznacznik macierzy wielomianów metodą Bareissa (dzielenia dokładne, bez ułamków); klasa statyczna.
public static class BareissDeterminant
{
    /// <summary>Calculates the exact determinant of a square polynomial matrix.</summary>
    /// <param name="matrix">Square matrix of polynomial entries.</param>
    /// <returns>The determinant polynomial.</returns>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    /// <exception cref="InvalidOperationException">A Bareiss division is not exact.</exception>
    // Liczy wyznacznik.
    public static Polynomial Calculate(ImmutableArray<ImmutableArray<Polynomial>> matrix)
    {
        // Macierz niezainicjowana…
        if (matrix.IsDefault)
        {
            // …błąd.
            throw new ArgumentException("The matrix must be initialized.", nameof(matrix));
        }

        // Rozmiar.
        int size = matrix.Length;
        // Nie kwadratowa…
        if (matrix.Any(row => row.IsDefault || row.Length != size))
        {
            // …błąd.
            throw new ArgumentException("The matrix must be square.", nameof(matrix));
        }

        // Pusta…
        if (size == 0)
        {
            // …wyznacznik 1.
            return Polynomial.One;
        }

        // Kopia robocza.
        Polynomial[,] values = new Polynomial[size, size];
        // Dla każdego wiersza…
        for (int row = 0; row < size; row++)
        {
            // …i kolumny…
            for (int column = 0; column < size; column++)
            {
                // …kopiujemy (null to błąd).
                values[row, column] = matrix[row][column] ?? throw new ArgumentException("Matrix entries cannot be null.", nameof(matrix));
            }
        }

        // Poprzedni element główny.
        Polynomial previousPivot = Polynomial.One;
        // Czy zmieniono znak.
        bool negative = false;
        // Dla każdej kolumny elementu głównego…
        for (int pivotIndex = 0; pivotIndex < size - 1; pivotIndex++)
        {
            // …szukamy niezerowego…
            int pivotRow = pivotIndex;
            // …w dół…
            while (pivotRow < size && values[pivotRow, pivotIndex].IsZero)
            {
                // …dalej.
                pivotRow++;
            }

            // …brak: wyznacznik 0.
            if (pivotRow == size)
            {
                // …zwracamy zero.
                return Polynomial.Zero;
            }

            // …inny wiersz…
            if (pivotRow != pivotIndex)
            {
                // …zamieniamy wiersze…
                for (int column = 0; column < size; column++)
                {
                    // …zamiana elementów w kolumnie.
                    (values[pivotIndex, column], values[pivotRow, column]) = (values[pivotRow, column], values[pivotIndex, column]);
                }

                // …zmiana znaku.
                negative = !negative;
            }

            // …element główny…
            Polynomial pivot = values[pivotIndex, pivotIndex];
            // …dla każdego niższego wiersza…
            for (int row = pivotIndex + 1; row < size; row++)
            {
                // …i dalszej kolumny…
                for (int column = pivotIndex + 1; column < size; column++)
                {
                    // …wzór Bareissa…
                    Polynomial numerator = (values[row, column] * pivot) - (values[row, pivotIndex] * values[pivotIndex, column]);
                    // …nie pierwszy krok…
                    if (pivotIndex > 0)
                    {
                        // …dzielenie dokładne…
                        if (!Polynomial.TryDivideExact(numerator, previousPivot, out Polynomial? quotient))
                        {
                            // …niedokładne: błąd programu…
                            throw new InvalidOperationException("Bareiss elimination produced a non-exact polynomial division.");
                        }

                        // …iloraz.
                        numerator = quotient;
                    }

                    // …nowa wartość.
                    values[row, column] = numerator;
                }

                // …zero pod elementem głównym.
                values[row, pivotIndex] = Polynomial.Zero;
            }

            // …zapamiętujemy.
            previousPivot = pivot;
        }

        // Ostatni element to wyznacznik.
        Polynomial determinant = values[size - 1, size - 1];
        // Ze znakiem.
        return negative ? -determinant : determinant;
    }
}
