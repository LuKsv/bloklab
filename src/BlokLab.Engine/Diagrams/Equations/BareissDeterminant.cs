using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Calculates polynomial matrix determinants with fraction-free Bareiss elimination.</summary>
public static class BareissDeterminant
{
    /// <summary>Calculates the exact determinant of a square polynomial matrix.</summary>
    /// <param name="matrix">Square matrix of polynomial entries.</param>
    /// <returns>The determinant polynomial.</returns>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    /// <exception cref="InvalidOperationException">A Bareiss division is not exact.</exception>
    public static Polynomial Calculate(ImmutableArray<ImmutableArray<Polynomial>> matrix)
    {
        if (matrix.IsDefault)
        {
            throw new ArgumentException("The matrix must be initialized.", nameof(matrix));
        }

        int size = matrix.Length;
        if (matrix.Any(row => row.IsDefault || row.Length != size))
        {
            throw new ArgumentException("The matrix must be square.", nameof(matrix));
        }

        if (size == 0)
        {
            return Polynomial.One;
        }

        Polynomial[,] values = new Polynomial[size, size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                values[row, column] = matrix[row][column] ?? throw new ArgumentException("Matrix entries cannot be null.", nameof(matrix));
            }
        }

        Polynomial previousPivot = Polynomial.One;
        bool negative = false;
        for (int pivotIndex = 0; pivotIndex < size - 1; pivotIndex++)
        {
            int pivotRow = pivotIndex;
            while (pivotRow < size && values[pivotRow, pivotIndex].IsZero)
            {
                pivotRow++;
            }

            if (pivotRow == size)
            {
                return Polynomial.Zero;
            }

            if (pivotRow != pivotIndex)
            {
                for (int column = 0; column < size; column++)
                {
                    (values[pivotIndex, column], values[pivotRow, column]) = (values[pivotRow, column], values[pivotIndex, column]);
                }

                negative = !negative;
            }

            Polynomial pivot = values[pivotIndex, pivotIndex];
            for (int row = pivotIndex + 1; row < size; row++)
            {
                for (int column = pivotIndex + 1; column < size; column++)
                {
                    Polynomial numerator = (values[row, column] * pivot) - (values[row, pivotIndex] * values[pivotIndex, column]);
                    if (pivotIndex > 0)
                    {
                        if (!Polynomial.TryDivideExact(numerator, previousPivot, out Polynomial? quotient))
                        {
                            throw new InvalidOperationException("Bareiss elimination produced a non-exact polynomial division.");
                        }

                        numerator = quotient;
                    }

                    values[row, column] = numerator;
                }

                values[row, pivotIndex] = Polynomial.Zero;
            }

            previousPivot = pivot;
        }

        Polynomial determinant = values[size - 1, size - 1];
        return negative ? -determinant : determinant;
    }
}
