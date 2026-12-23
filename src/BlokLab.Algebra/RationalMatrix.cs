// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// An immutable rectangular matrix of rational functions (of <c>s</c> and any parameters), with exact arithmetic: sums, products, the matrix
/// <c>sI − A</c>, the determinant, minors, cofactors, the adjugate and the inverse. Used for state-space equations, <c>G(s) = C(sI − A)⁻¹B + D</c>.
/// </summary>
// Macierz funkcji wymiernych z dokładnymi działaniami (do równań stanu: G(s) = C(sI − A)⁻¹B + D); klasa niezmienna.
public sealed class RationalMatrix : IEquatable<RationalMatrix>
{
    // Wiersze macierzy jako niezmienne tablice (enkapsulacja: nikt z zewnątrz ich nie zmieni).
    private readonly ImmutableArray<ImmutableArray<RationalFunction>> _rows;

    /// <summary>A matrix of the given rows (copied); all rows must have the same, non-zero length.</summary>
    /// <exception cref="ArgumentException">There are no rows, or the rows differ in length.</exception>
    // Konstruktor z listy wierszy (kopiuje je).
    public RationalMatrix(IEnumerable<IEnumerable<RationalFunction>> rows)
    {
        // Lista wierszy nie może być null.
        ArgumentNullException.ThrowIfNull(rows);
        // Kopiujemy każdy wiersz do niezmiennej tablicy; wiersz null to błąd.
        _rows = [.. rows.Select(row => ImmutableArray.CreateRange(row ?? throw new ArgumentException("Wiersz macierzy nie może być pusty.", nameof(rows))))];
        // Macierz pusta albo wiersze różnej długości są niedozwolone…
        if (_rows.IsEmpty || _rows[0].IsEmpty || _rows.Any(row => row.Length != _rows[0].Length))
        {
            // …zgłaszamy błąd z opisem po polsku.
            throw new ArgumentException("Macierz musi mieć co najmniej jeden wiersz i kolumnę, a wszystkie wiersze tyle samo elementów.", nameof(rows));
        }
    }

    /// <summary>The number of rows.</summary>
    // Liczba wierszy.
    public int RowCount => _rows.Length;

    /// <summary>The number of columns.</summary>
    // Liczba kolumn (długość pierwszego wiersza).
    public int ColumnCount => _rows[0].Length;

    /// <summary>Whether the matrix has as many rows as columns.</summary>
    // Czy macierz jest kwadratowa.
    public bool IsSquare => RowCount == ColumnCount;

    /// <summary>The element in <paramref name="row"/> and <paramref name="column"/> (counted from 0).</summary>
    // Indeksator: element w wierszu i kolumnie (od zera), np. m[0, 1].
    public RationalFunction this[int row, int column] => _rows[row][column];

    /// <summary>The zero matrix of the given size.</summary>
    // Macierz zerowa danego rozmiaru.
    public static RationalMatrix Zero(int rows, int columns) => Build(rows, columns, (_, _) => RationalFunction.Zero);

    /// <summary>The identity matrix of the given size.</summary>
    // Macierz jednostkowa: jedynki na przekątnej, zera poza nią.
    public static RationalMatrix Identity(int size) => Build(size, size, (r, c) => r == c ? RationalFunction.One : RationalFunction.Zero);

    /// <summary>A matrix of whole numbers or fractions.</summary>
    // Macierz z liczb (stałych).
    public static RationalMatrix FromNumbers(BigRational[][] rows)
    {
        // Tablica nie może być null.
        ArgumentNullException.ThrowIfNull(rows);
        // Każdą liczbę zamieniamy na funkcję stałą.
        return new RationalMatrix(rows.Select(row => row.Select(value => RationalFunction.Constant(value))));
    }

    /// <summary>The matrix <c>sI − A</c> for a square <paramref name="a"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="a"/> is not square.</exception>
    // Macierz sI − A dla kwadratowej macierzy A.
    public static RationalMatrix SMinusA(RationalMatrix a, Symbol s)
    {
        // Macierz nie może być null.
        ArgumentNullException.ThrowIfNull(a);
        // Symbol s nie może być null.
        ArgumentNullException.ThrowIfNull(s);
        // A musi być kwadratowa.
        a.RequireSquare("(sI − A)");
        // Zmienna s jako funkcja wymierna.
        RationalFunction variable = RationalFunction.Of(s);
        // Element: s na przekątnej (0 poza nią) minus element A.
        return Build(a.RowCount, a.ColumnCount, (r, c) => (r == c ? variable : RationalFunction.Zero) - a[r, c]);
    }

    /// <summary>The sum.</summary>
    /// <exception cref="ArgumentException">The sizes differ.</exception>
    // Suma macierzy.
    public static RationalMatrix operator +(RationalMatrix left, RationalMatrix right)
    {
        // Rozmiary muszą być równe.
        SameSize(left, right);
        // Dodajemy element po elemencie.
        return Build(left.RowCount, left.ColumnCount, (r, c) => left[r, c] + right[r, c]);
    }

    /// <summary>The difference.</summary>
    /// <exception cref="ArgumentException">The sizes differ.</exception>
    // Różnica macierzy.
    public static RationalMatrix operator -(RationalMatrix left, RationalMatrix right)
    {
        // Rozmiary muszą być równe.
        SameSize(left, right);
        // Odejmujemy element po elemencie.
        return Build(left.RowCount, left.ColumnCount, (r, c) => left[r, c] - right[r, c]);
    }

    /// <summary>The product (rows of the left by columns of the right).</summary>
    /// <exception cref="ArgumentException">The number of columns of the left matrix differs from the number of rows of the right one.</exception>
    // Iloczyn macierzy: wiersz lewej razy kolumna prawej.
    public static RationalMatrix operator *(RationalMatrix left, RationalMatrix right)
    {
        // Lewa nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawa nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Liczba kolumn lewej musi być równa liczbie wierszy prawej…
        if (left.ColumnCount != right.RowCount)
        {
            // …inaczej zgłaszamy błąd z rozmiarami.
            throw new ArgumentException($"Nie da się pomnożyć macierzy {left.RowCount}×{left.ColumnCount} przez {right.RowCount}×{right.ColumnCount}: liczba kolumn pierwszej musi być równa liczbie wierszy drugiej.");
        }

        // Element (r, c) to suma iloczynów left[r, k]·right[k, c] po k.
        return Build(left.RowCount, right.ColumnCount, (r, c) => Enumerable.Range(0, left.ColumnCount).Aggregate(RationalFunction.Zero, (sum, k) => sum + (left[r, k] * right[k, c])));
    }

    /// <summary>Every element multiplied by <paramref name="factor"/>.</summary>
    // Mnoży każdy element przez funkcję.
    public RationalMatrix Scale(RationalFunction factor)
    {
        // Czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(factor);
        // Mnożymy element po elemencie.
        return Build(RowCount, ColumnCount, (r, c) => this[r, c] * factor);
    }

    /// <summary>The transposed matrix.</summary>
    // Transpozycja: wiersze stają się kolumnami.
    public RationalMatrix Transpose() => Build(ColumnCount, RowCount, (r, c) => this[c, r]);

    /// <summary>The matrix without row <paramref name="row"/> and column <paramref name="column"/> (a square matrix of at least 2×2).</summary>
    /// <exception cref="ArgumentException">The matrix is not square, is 1×1, or the indexes are outside it.</exception>
    // Minor: macierz bez wskazanego wiersza i kolumny.
    public RationalMatrix Minor(int row, int column)
    {
        // Macierz musi być kwadratowa.
        RequireSquare("minor");
        // Co najmniej 2×2 i istniejący wiersz oraz kolumna…
        if (RowCount < 2 || row < 0 || row >= RowCount || column < 0 || column >= ColumnCount)
        {
            // …inaczej błąd.
            throw new ArgumentException("Minor wymaga macierzy kwadratowej co najmniej 2×2 i istniejącego wiersza i kolumny.");
        }

        // Bierzemy wszystkie wiersze oprócz wskazanego i w nich wszystkie kolumny oprócz wskazanej.
        return new RationalMatrix(Enumerable.Range(0, RowCount).Where(r => r != row).Select(r => Enumerable.Range(0, ColumnCount).Where(c => c != column).Select(c => this[r, c])));
    }

    /// <summary>The determinant of a square matrix (exact: elimination over the rational functions).</summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    // Wyznacznik metodą eliminacji Gaussa na funkcjach wymiernych (dokładnie).
    public RationalFunction Determinant()
    {
        // Macierz musi być kwadratowa.
        RequireSquare("wyznacznik");
        // Kopia robocza wierszy, którą wolno zmieniać.
        RationalFunction[][] work = [.. _rows.Select(row => row.ToArray())];
        // Wynik zaczyna od 1 (iloczyn elementów przekątnej).
        RationalFunction result = RationalFunction.One;
        // Przechodzimy po kolumnach.
        for (int column = 0; column < RowCount; column++)
        {
            // Szukamy wiersza z niezerowym elementem w tej kolumnie (element główny).
            int pivot = Enumerable.Range(column, RowCount - column).FirstOrDefault(r => !work[r][column].IsZero, -1);
            // Brak elementu głównego…
            if (pivot < 0)
            {
                // …wyznacznik to zero.
                return RationalFunction.Zero;
            }

            // Element główny nie jest w bieżącym wierszu…
            if (pivot != column)
            {
                // …zamieniamy wiersze miejscami…
                (work[pivot], work[column]) = (work[column], work[pivot]);
                // …co zmienia znak wyznacznika.
                result = -result;
            }

            // Mnożymy wynik przez element na przekątnej.
            result *= work[column][column];
            // Zerujemy elementy pod przekątną w tej kolumnie.
            for (int r = column + 1; r < RowCount; r++)
            {
                // Element już zerowy…
                if (work[r][column].IsZero)
                {
                    // …pomijamy wiersz.
                    continue;
                }

                // Mnożnik: ile razy odjąć wiersz główny.
                RationalFunction factor = work[r][column] / work[column][column];
                // Dla każdej kolumny od bieżącej…
                for (int c = column; c < RowCount; c++)
                {
                    // …odejmujemy wiersz główny razy mnożnik.
                    work[r][c] -= factor * work[column][c];
                }
            }
        }

        // Zwracamy wyznacznik.
        return result;
    }

    /// <summary>The cofactor of an element: <c>(−1)^(r+c)</c> times the determinant of the minor (the element itself for a 1×1 matrix).</summary>
    /// <exception cref="ArgumentException">The matrix is not square or the indexes are outside it.</exception>
    // Dopełnienie algebraiczne: (−1)^(r+c) razy wyznacznik minora.
    public RationalFunction Cofactor(int row, int column)
    {
        // Macierz musi być kwadratowa.
        RequireSquare("dopełnienie algebraiczne");
        // Macierz 1×1…
        if (RowCount == 1)
        {
            // …ma dopełnienie 1 dla jedynego elementu; inny indeks to błąd.
            return row == 0 && column == 0 ? RationalFunction.One : throw new ArgumentException("Indeks poza macierzą.");
        }

        // Wyznacznik minora.
        RationalFunction minor = Minor(row, column).Determinant();
        // Znak + przy parzystej sumie indeksów, − przy nieparzystej.
        return (row + column) % 2 == 0 ? minor : -minor;
    }

    /// <summary>The adjugate (the transposed matrix of cofactors), so that <c>A · adj(A) = det(A) · I</c>.</summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    // Macierz dołączona: transponowana macierz dopełnień, A·adj(A) = det(A)·I.
    public RationalMatrix Adjugate()
    {
        // Macierz musi być kwadratowa.
        RequireSquare("macierz dołączona");
        // Element (r, c) to dopełnienie elementu (c, r) (stąd transpozycja).
        return Build(RowCount, ColumnCount, (r, c) => Cofactor(c, r));
    }

    /// <summary>The inverse: the adjugate divided by the determinant.</summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    /// <exception cref="InvalidOperationException">The determinant is zero.</exception>
    // Macierz odwrotna: macierz dołączona podzielona przez wyznacznik.
    public RationalMatrix Inverse()
    {
        // Liczymy wyznacznik.
        RationalFunction determinant = Determinant();
        // Wyznacznik zero…
        if (determinant.IsZero)
        {
            // …macierz osobliwa nie ma odwrotności.
            throw new InvalidOperationException("Macierz jest osobliwa (wyznacznik równy zero), więc nie ma odwrotności.");
        }

        // Mnożymy macierz dołączoną przez 1/det.
        return Adjugate().Scale(determinant.Inverse());
    }

    /// <inheritdoc/>
    // Równość: ten sam rozmiar i równe wszystkie elementy.
    public bool Equals(RationalMatrix? other) =>
        other is not null && RowCount == other.RowCount && ColumnCount == other.ColumnCount
        && Enumerable.Range(0, RowCount).All(r => Enumerable.Range(0, ColumnCount).All(c => this[r, c] == other[r, c]));

    /// <inheritdoc/>
    // Równość z dowolnym obiektem.
    public override bool Equals(object? obj) => Equals(obj as RationalMatrix);

    /// <inheritdoc/>
    // Skrót z rozmiaru i wszystkich elementów.
    public override int GetHashCode() => _rows.Aggregate(RowCount, (hash, row) => row.Aggregate(hash, (inner, item) => HashCode.Combine(inner, item)));

    // Pomocnicza: buduje macierz z funkcji, która mówi, jaki jest element (r, c).
    private static RationalMatrix Build(int rows, int columns, Func<int, int, RationalFunction> element) =>
        new(Enumerable.Range(0, rows).Select(r => Enumerable.Range(0, columns).Select(c => element(r, c))));

    // Sprawdza, czy dwie macierze mają ten sam rozmiar.
    private static void SameSize(RationalMatrix left, RationalMatrix right)
    {
        // Lewa nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawa nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Różne rozmiary…
        if (left.RowCount != right.RowCount || left.ColumnCount != right.ColumnCount)
        {
            // …to błąd z opisem.
            throw new ArgumentException($"Macierze mają różne rozmiary ({left.RowCount}×{left.ColumnCount} i {right.RowCount}×{right.ColumnCount}).");
        }
    }

    // Sprawdza, czy macierz jest kwadratowa (what = nazwa operacji do komunikatu).
    private void RequireSquare(string what)
    {
        // Nie jest kwadratowa…
        if (!IsSquare)
        {
            // …zgłaszamy błąd z nazwą operacji.
            throw new ArgumentException($"Operacja „{what}” wymaga macierzy kwadratowej, a ta ma rozmiar {RowCount}×{ColumnCount}.");
        }
    }
}
