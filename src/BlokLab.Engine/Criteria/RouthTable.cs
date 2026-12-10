using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Criteria;

/// <summary>
/// The Routh table of a characteristic polynomial, built exactly: the elements are rational functions of the parameters.
/// The building stops at the first row whose pivot (the first element of the row above) is zero.
/// </summary>
public sealed class RouthTable
{
    private RouthTable(CharacteristicPolynomial polynomial, ImmutableArray<RouthRow> rows, RouthProblem problem)
    {
        Polynomial = polynomial;
        Rows = rows;
        Problem = problem;
    }

    /// <summary>The polynomial the table belongs to.</summary>
    public CharacteristicPolynomial Polynomial { get; }

    /// <summary>The rows from <c>sⁿ</c> down; all of them when the table is complete, otherwise up to the row with the problem.</summary>
    public ImmutableArray<RouthRow> Rows { get; }

    /// <summary>Why the table is not complete, or <see cref="RouthProblem.None"/>.</summary>
    public RouthProblem Problem { get; }

    /// <summary>Whether all <c>n + 1</c> rows were built.</summary>
    public bool IsComplete => Problem == RouthProblem.None;

    /// <summary>The number of elements in a row.</summary>
    public int Width => Rows[0].Cells.Length;

    /// <summary>The first element of every row built.</summary>
    public ImmutableArray<RationalFunction> FirstColumn => [.. Rows.Select(row => row.First)];

    /// <summary>The symbol standing for the small positive number of the ε method.</summary>
    public static Symbol Epsilon { get; } = new("ε");

    /// <summary>
    /// The sign of every first element for ε → 0⁺ (1, −1 or 0); null where it depends on a parameter. Only the rows built are listed.
    /// </summary>
    public ImmutableArray<int?> FirstColumnSigns => [.. Rows.Select(row => LimitSign(row.First))];

    /// <summary>Builds the table; with <paramref name="resolveSpecialCases"/> a zero first element is replaced by ε (numeric polynomials only), otherwise the building stops there.</summary>
    public static RouthTable Build(CharacteristicPolynomial polynomial, bool resolveSpecialCases = false)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        int degree = polynomial.Degree;
        int width = (degree / 2) + 1;
        RationalFunction[] coefficients = [.. polynomial.Coefficients.Select(RationalFunction.FromPolynomial)];
        List<RouthRow> rows =
        [
            new(degree, [.. Enumerable.Range(0, width).Select(j => Coefficient(coefficients, 2 * j))]),
            new(degree - 1, [.. Enumerable.Range(0, width).Select(j => Coefficient(coefficients, (2 * j) + 1))]),
        ];

        for (int index = 2; index <= degree; index++)
        {
            RouthRow above = rows[index - 1];
            if (above.IsZero)
            {
                return new RouthTable(polynomial, [.. rows], RouthProblem.ZeroRow);
            }

            if (above.First.IsZero)
            {
                if (!resolveSpecialCases || !polynomial.IsNumeric)
                {
                    return new RouthTable(polynomial, [.. rows], RouthProblem.ZeroInFirstColumn);
                }

                // The ε method: the zero becomes a small positive ε and the table goes on.
                above = new RouthRow(above.Power, above.Cells.SetItem(0, RationalFunction.Of(Epsilon)), RouthRowKind.EpsilonReplaced);
                rows[index - 1] = above;
            }

            RouthRow twoAbove = rows[index - 2];
            RationalFunction[] cells = new RationalFunction[width];
            for (int j = 0; j < width; j++)
            {
                cells[j] = j + 1 < width
                    ? ((above.First * twoAbove.Cells[j + 1]) - (twoAbove.First * above.Cells[j + 1])) / above.First
                    : RationalFunction.Zero;
            }

            rows.Add(new RouthRow(degree - index, [.. cells]));
        }

        RouthRow last = rows[^1];
        RouthProblem problem = rows.Count == degree + 1 && last.IsZero ? RouthProblem.ZeroRow : RouthProblem.None;
        return new RouthTable(polynomial, [.. rows], problem);
    }

    // The sign of a function of ε as ε → 0⁺: the sign of the lowest power in the numerator over that in the denominator.
    private static int? LimitSign(RationalFunction value)
    {
        if (value.IsZero)
        {
            return 0;
        }

        if (value.Variables.Any(symbol => symbol != Epsilon))
        {
            return null;
        }

        return LowestSign(value.Numerator) * LowestSign(value.Denominator);
    }

    private static int LowestSign(Polynomial polynomial)
    {
        // The coefficients are listed from the highest power; the last non-zero one belongs to the lowest power.
        BigRational lowest = polynomial.CoefficientsIn(Epsilon).Last(coefficient => !coefficient.IsZero).Terms[0].Coefficient;
        return lowest.Sign;
    }

    // The coefficient with the given index counted from the highest power; zero past the end.
    private static RationalFunction Coefficient(RationalFunction[] coefficients, int index) =>
        index < coefficients.Length ? coefficients[index] : RationalFunction.Zero;
}
