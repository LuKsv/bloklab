using System.Collections.Immutable;

namespace BlokLab.Algebra;

/// <summary>
/// An immutable rectangular matrix of rational functions (of <c>s</c> and any parameters), with exact arithmetic: sums, products, the matrix
/// <c>sI − A</c>, the determinant, minors, cofactors, the adjugate and the inverse. Used for state-space equations, <c>G(s) = C(sI − A)⁻¹B + D</c>.
/// </summary>
public sealed class RationalMatrix : IEquatable<RationalMatrix>
{
    private readonly ImmutableArray<ImmutableArray<RationalFunction>> _rows;

    /// <summary>A matrix of the given rows (copied); all rows must have the same, non-zero length.</summary>
    /// <exception cref="ArgumentException">There are no rows, or the rows differ in length.</exception>
    public RationalMatrix(IEnumerable<IEnumerable<RationalFunction>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _rows = [.. rows.Select(row => ImmutableArray.CreateRange(row ?? throw new ArgumentException("Wiersz macierzy nie może być pusty.", nameof(rows))))];
        if (_rows.IsEmpty || _rows[0].IsEmpty || _rows.Any(row => row.Length != _rows[0].Length))
        {
            throw new ArgumentException("Macierz musi mieć co najmniej jeden wiersz i kolumnę, a wszystkie wiersze tyle samo elementów.", nameof(rows));
        }
    }

    /// <summary>The number of rows.</summary>
    public int RowCount => _rows.Length;

    /// <summary>The number of columns.</summary>
    public int ColumnCount => _rows[0].Length;

    /// <summary>Whether the matrix has as many rows as columns.</summary>
    public bool IsSquare => RowCount == ColumnCount;

    /// <summary>The element in <paramref name="row"/> and <paramref name="column"/> (counted from 0).</summary>
    public RationalFunction this[int row, int column] => _rows[row][column];

    /// <summary>The zero matrix of the given size.</summary>
    public static RationalMatrix Zero(int rows, int columns) => Build(rows, columns, (_, _) => RationalFunction.Zero);

    /// <summary>The identity matrix of the given size.</summary>
    public static RationalMatrix Identity(int size) => Build(size, size, (r, c) => r == c ? RationalFunction.One : RationalFunction.Zero);

    /// <summary>A matrix of whole numbers or fractions.</summary>
    public static RationalMatrix FromNumbers(BigRational[][] rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return new RationalMatrix(rows.Select(row => row.Select(value => RationalFunction.Constant(value))));
    }

    /// <summary>The matrix <c>sI − A</c> for a square <paramref name="a"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="a"/> is not square.</exception>
    public static RationalMatrix SMinusA(RationalMatrix a, Symbol s)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(s);
        a.RequireSquare("(sI − A)");
        RationalFunction variable = RationalFunction.Of(s);
        return Build(a.RowCount, a.ColumnCount, (r, c) => (r == c ? variable : RationalFunction.Zero) - a[r, c]);
    }

    /// <summary>The sum.</summary>
    /// <exception cref="ArgumentException">The sizes differ.</exception>
    public static RationalMatrix operator +(RationalMatrix left, RationalMatrix right)
    {
        SameSize(left, right);
        return Build(left.RowCount, left.ColumnCount, (r, c) => left[r, c] + right[r, c]);
    }

    /// <summary>The difference.</summary>
    /// <exception cref="ArgumentException">The sizes differ.</exception>
    public static RationalMatrix operator -(RationalMatrix left, RationalMatrix right)
    {
        SameSize(left, right);
        return Build(left.RowCount, left.ColumnCount, (r, c) => left[r, c] - right[r, c]);
    }

    /// <summary>The product (rows of the left by columns of the right).</summary>
    /// <exception cref="ArgumentException">The number of columns of the left matrix differs from the number of rows of the right one.</exception>
    public static RationalMatrix operator *(RationalMatrix left, RationalMatrix right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.ColumnCount != right.RowCount)
        {
            throw new ArgumentException($"Nie da się pomnożyć macierzy {left.RowCount}×{left.ColumnCount} przez {right.RowCount}×{right.ColumnCount}: liczba kolumn pierwszej musi być równa liczbie wierszy drugiej.");
        }

        return Build(left.RowCount, right.ColumnCount, (r, c) => Enumerable.Range(0, left.ColumnCount).Aggregate(RationalFunction.Zero, (sum, k) => sum + (left[r, k] * right[k, c])));
    }

    /// <summary>Every element multiplied by <paramref name="factor"/>.</summary>
    public RationalMatrix Scale(RationalFunction factor)
    {
        ArgumentNullException.ThrowIfNull(factor);
        return Build(RowCount, ColumnCount, (r, c) => this[r, c] * factor);
    }

    /// <summary>The transposed matrix.</summary>
    public RationalMatrix Transpose() => Build(ColumnCount, RowCount, (r, c) => this[c, r]);

    /// <summary>The matrix without row <paramref name="row"/> and column <paramref name="column"/> (a square matrix of at least 2×2).</summary>
    /// <exception cref="ArgumentException">The matrix is not square, is 1×1, or the indexes are outside it.</exception>
    public RationalMatrix Minor(int row, int column)
    {
        RequireSquare("minor");
        if (RowCount < 2 || row < 0 || row >= RowCount || column < 0 || column >= ColumnCount)
        {
            throw new ArgumentException("Minor wymaga macierzy kwadratowej co najmniej 2×2 i istniejącego wiersza i kolumny.");
        }

        return new RationalMatrix(Enumerable.Range(0, RowCount).Where(r => r != row).Select(r => Enumerable.Range(0, ColumnCount).Where(c => c != column).Select(c => this[r, c])));
    }

    /// <summary>The determinant of a square matrix (exact: elimination over the rational functions).</summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    public RationalFunction Determinant()
    {
        RequireSquare("wyznacznik");
        RationalFunction[][] work = [.. _rows.Select(row => row.ToArray())];
        RationalFunction result = RationalFunction.One;
        for (int column = 0; column < RowCount; column++)
        {
            int pivot = Enumerable.Range(column, RowCount - column).FirstOrDefault(r => !work[r][column].IsZero, -1);
            if (pivot < 0)
            {
                return RationalFunction.Zero;
            }

            if (pivot != column)
            {
                (work[pivot], work[column]) = (work[column], work[pivot]);
                result = -result;
            }

            result *= work[column][column];
            for (int r = column + 1; r < RowCount; r++)
            {
                if (work[r][column].IsZero)
                {
                    continue;
                }

                RationalFunction factor = work[r][column] / work[column][column];
                for (int c = column; c < RowCount; c++)
                {
                    work[r][c] -= factor * work[column][c];
                }
            }
        }

        return result;
    }

    /// <summary>The cofactor of an element: <c>(−1)^(r+c)</c> times the determinant of the minor (the element itself for a 1×1 matrix).</summary>
    /// <exception cref="ArgumentException">The matrix is not square or the indexes are outside it.</exception>
    public RationalFunction Cofactor(int row, int column)
    {
        RequireSquare("dopełnienie algebraiczne");
        if (RowCount == 1)
        {
            return row == 0 && column == 0 ? RationalFunction.One : throw new ArgumentException("Indeks poza macierzą.");
        }

        RationalFunction minor = Minor(row, column).Determinant();
        return (row + column) % 2 == 0 ? minor : -minor;
    }

    /// <summary>The adjugate (the transposed matrix of cofactors), so that <c>A · adj(A) = det(A) · I</c>.</summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    public RationalMatrix Adjugate()
    {
        RequireSquare("macierz dołączona");
        return Build(RowCount, ColumnCount, (r, c) => Cofactor(c, r));
    }

    /// <summary>The inverse: the adjugate divided by the determinant.</summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    /// <exception cref="InvalidOperationException">The determinant is zero.</exception>
    public RationalMatrix Inverse()
    {
        RationalFunction determinant = Determinant();
        if (determinant.IsZero)
        {
            throw new InvalidOperationException("Macierz jest osobliwa (wyznacznik równy zero), więc nie ma odwrotności.");
        }

        return Adjugate().Scale(determinant.Inverse());
    }

    /// <inheritdoc/>
    public bool Equals(RationalMatrix? other) =>
        other is not null && RowCount == other.RowCount && ColumnCount == other.ColumnCount
        && Enumerable.Range(0, RowCount).All(r => Enumerable.Range(0, ColumnCount).All(c => this[r, c] == other[r, c]));

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as RationalMatrix);

    /// <inheritdoc/>
    public override int GetHashCode() => _rows.Aggregate(RowCount, (hash, row) => row.Aggregate(hash, (inner, item) => HashCode.Combine(inner, item)));

    private static RationalMatrix Build(int rows, int columns, Func<int, int, RationalFunction> element) =>
        new(Enumerable.Range(0, rows).Select(r => Enumerable.Range(0, columns).Select(c => element(r, c))));

    private static void SameSize(RationalMatrix left, RationalMatrix right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.RowCount != right.RowCount || left.ColumnCount != right.ColumnCount)
        {
            throw new ArgumentException($"Macierze mają różne rozmiary ({left.RowCount}×{left.ColumnCount} i {right.RowCount}×{right.ColumnCount}).");
        }
    }

    private void RequireSquare(string what)
    {
        if (!IsSquare)
        {
            throw new ArgumentException($"Operacja „{what}” wymaga macierzy kwadratowej, a ta ma rozmiar {RowCount}×{ColumnCount}.");
        }
    }
}
