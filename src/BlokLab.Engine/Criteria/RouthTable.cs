// Biblioteki: niezmienne tablice i funkcje wymierne.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>
/// The Routh table of a characteristic polynomial, built exactly: the elements are rational functions of the parameters.
/// The building stops at the first row whose pivot (the first element of the row above) is zero.
/// </summary>
// Tablica Routha z przypadkami szczególnymi (ε i wielomian pomocniczy).
public sealed class RouthTable
{
    // Konstruktor prywatny.
    private RouthTable(CharacteristicPolynomial polynomial, ImmutableArray<RouthRow> rows, RouthProblem problem, ImmutableArray<RouthAuxiliary> auxiliaries = default)
    {
        // Zapamiętujemy wielomian.
        Polynomial = polynomial;
        // Zapamiętujemy wiersze.
        Rows = rows;
        // Zapamiętujemy problem.
        Problem = problem;
        // Zapamiętujemy wielomiany pomocnicze.
        Auxiliaries = auxiliaries.IsDefault ? [] : auxiliaries;
    }

    /// <summary>The auxiliary polynomials of the zero rows that were resolved, from the top.</summary>
    // Wielomiany pomocnicze.
    public ImmutableArray<RouthAuxiliary> Auxiliaries { get; }

    /// <summary>The polynomial the table belongs to.</summary>
    // Wielomian charakterystyczny.
    public CharacteristicPolynomial Polynomial { get; }

    /// <summary>The rows from <c>sⁿ</c> down; all of them when the table is complete, otherwise up to the row with the problem.</summary>
    // Wiersze.
    public ImmutableArray<RouthRow> Rows { get; }

    /// <summary>Why the table is not complete, or <see cref="RouthProblem.None"/>.</summary>
    // Problem.
    public RouthProblem Problem { get; }

    /// <summary>Whether all <c>n + 1</c> rows were built.</summary>
    // Czy tablica pełna.
    public bool IsComplete => Problem == RouthProblem.None;

    /// <summary>The number of elements in a row.</summary>
    // Liczba kolumn.
    public int Width => Rows[0].Cells.Length;

    /// <summary>The first element of every row built.</summary>
    // Pierwsza kolumna.
    public ImmutableArray<RationalFunction> FirstColumn => [.. Rows.Select(row => row.First)];

    /// <summary>The symbol standing for the small positive number of the ε method.</summary>
    // Symbol ε.
    public static Symbol Epsilon { get; } = new("ε");

    /// <summary>
    /// The sign of every first element for ε → 0⁺ (1, −1 or 0); null where it depends on a parameter. Only the rows built are listed.
    /// </summary>
    // Znaki pierwszej kolumny (dla ε → 0⁺).
    public ImmutableArray<int?> FirstColumnSigns => [.. Rows.Select(row => LimitSign(row.First))];

    /// <summary>
    /// The indexes of the rows where the first column changes sign against the last non-zero row above (zeros are skipped);
    /// empty when a sign depends on a parameter, so that no change can be named.
    /// </summary>
    // Wiersze, w których zmienia się znak.
    public ImmutableArray<int> SignChangeRows
    {
        // Liczymy przy odczycie.
        get
        {
            // Znaki.
            ImmutableArray<int?> signs = FirstColumnSigns;
            // Nieznany znak.
            if (signs.Any(sign => sign is null))
            {
                // Pusto.
                return [];
            }

            // Wiersze ze zmianą.
            List<int> rows = [];
            // Poprzedni znak.
            int previous = 0;
            // Każdy wiersz.
            for (int index = 0; index < signs.Length; index++)
            {
                // Znak.
                int sign = signs[index]!.Value;
                // Zero pomijamy.
                if (sign == 0)
                {
                    // Dalej.
                    continue;
                }

                // Zmiana znaku.
                if (previous != 0 && sign != previous)
                {
                    // Zapamiętujemy wiersz.
                    rows.Add(index);
                }

                // Nowy poprzedni.
                previous = sign;
            }

            // Wiersze.
            return [.. rows];
        }
    }

    /// <summary>Builds the table; with <paramref name="resolveSpecialCases"/> a zero first element is replaced by ε (numeric polynomials only) and a zero row by the derivative of the auxiliary polynomial, otherwise the building stops there.</summary>
    // Buduje tablicę (opcjonalnie z przypadkami szczególnymi).
    public static RouthTable Build(CharacteristicPolynomial polynomial, bool resolveSpecialCases = false)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Stopień.
        int degree = polynomial.Degree;
        // Szerokość.
        int width = (degree / 2) + 1;
        // Współczynniki.
        RationalFunction[] coefficients = [.. polynomial.Coefficients.Select(RationalFunction.FromPolynomial)];
        // Wielomiany pomocnicze.
        List<RouthAuxiliary> auxiliaries = [];
        // Dwa pierwsze wiersze: parzyste i nieparzyste współczynniki.
        List<RouthRow> rows =
        [
            new(degree, [.. Enumerable.Range(0, width).Select(j => Coefficient(coefficients, 2 * j))]),
            new(degree - 1, [.. Enumerable.Range(0, width).Select(j => Coefficient(coefficients, (2 * j) + 1))]),
        ];

        // Kolejne wiersze.
        for (int index = 2; index <= degree; index++)
        {
            // Wiersz wyżej.
            RouthRow above = rows[index - 1];
            // Wiersz zerowy.
            if (above.IsZero)
            {
                // Bez przypadków szczególnych kończymy.
                if (!resolveSpecialCases)
                {
                    // Tablica niepełna.
                    return new RouthTable(polynomial, [.. rows], RouthProblem.ZeroRow);
                }

                // Zastępujemy pochodną wielomianu pomocniczego.
                above = Derivative(rows[index - 2], above.Power, index - 1, auxiliaries);
                // Zapisujemy wiersz.
                rows[index - 1] = above;
            }

            // Zero w pierwszej kolumnie.
            if (above.First.IsZero)
            {
                // Bez przypadków albo z parametrami kończymy.
                if (!resolveSpecialCases || !polynomial.IsNumeric)
                {
                    // Tablica niepełna.
                    return new RouthTable(polynomial, [.. rows], RouthProblem.ZeroInFirstColumn);
                }

                // The ε method: the zero becomes a small positive ε and the table goes on.
                above = new RouthRow(above.Power, above.Cells.SetItem(0, RationalFunction.Of(Epsilon)), RouthRowKind.EpsilonReplaced);
                // Zapisujemy wiersz.
                rows[index - 1] = above;
            }

            // Dwa wiersze wyżej.
            RouthRow twoAbove = rows[index - 2];
            // Elementy nowego wiersza.
            RationalFunction[] cells = new RationalFunction[width];
            // Każda kolumna.
            for (int j = 0; j < width; j++)
            {
                // Wzór (a·b₂ − b·a₂)/a albo zero na końcu.
                cells[j] = j + 1 < width
                    ? ((above.First * twoAbove.Cells[j + 1]) - (twoAbove.First * above.Cells[j + 1])) / above.First
                    : RationalFunction.Zero;
            }

            // Dodajemy wiersz.
            rows.Add(new RouthRow(degree - index, [.. cells]));
        }

        // Ostatni wiersz.
        RouthRow last = rows[^1];
        // A zero last row after an auxiliary polynomial is a multiple root at zero, not a new case.
        if (last.IsZero && resolveSpecialCases && rows.Count >= 2 && auxiliaries.Count == 0)
        {
            // Zastępujemy pochodną.
            rows[^1] = Derivative(rows[^2], last.Power, rows.Count - 1, auxiliaries);
            // Nowy ostatni.
            last = rows[^1];
        }

        // Problem: wiersz zerowy na końcu albo brak.
        RouthProblem problem = rows.Count == degree + 1 && last.IsZero && auxiliaries.Count == 0 ? RouthProblem.ZeroRow : RouthProblem.None;
        // Tablica.
        return new RouthTable(polynomial, [.. rows], problem, [.. auxiliaries]);
    }

    // The zero row at <power> is replaced by the derivative of the auxiliary polynomial taken from the row above it.
    private static RouthRow Derivative(RouthRow auxiliaryRow, int power, int rowIndex, List<RouthAuxiliary> auxiliaries)
    {
        // Zapamiętujemy wielomian pomocniczy.
        auxiliaries.Add(new RouthAuxiliary(auxiliaryRow.Power, auxiliaryRow.Cells, rowIndex));
        // Wiersz z jego pochodnej.
        return new RouthRow(power, [.. auxiliaryRow.Cells.Select((cell, j) => cell * (RationalFunction)Math.Max(0, auxiliaryRow.Power - (2 * j)))], RouthRowKind.AuxiliaryDerivative);
    }

    // The sign of a function of ε as ε → 0⁺: the sign of the lowest power in the numerator over that in the denominator.
    private static int? LimitSign(RationalFunction value)
    {
        // Zero.
        if (value.IsZero)
        {
            // Znak zero.
            return 0;
        }

        // Inne litery niż ε.
        if (value.Variables.Any(symbol => symbol != Epsilon))
        {
            // Nieznany.
            return null;
        }

        // Znak najniższych potęg.
        return LowestSign(value.Numerator) * LowestSign(value.Denominator);
    }

    // Znak najniższego współczynnika.
    private static int LowestSign(Polynomial polynomial)
    {
        // The coefficients are listed from the highest power; the last non-zero one belongs to the lowest power.
        BigRational lowest = polynomial.CoefficientsIn(Epsilon).Last(coefficient => !coefficient.IsZero).Terms[0].Coefficient;
        // Znak.
        return lowest.Sign;
    }

    // The coefficient with the given index counted from the highest power; zero past the end.
    private static RationalFunction Coefficient(RationalFunction[] coefficients, int index) =>
        index < coefficients.Length ? coefficients[index] : RationalFunction.Zero;
}
