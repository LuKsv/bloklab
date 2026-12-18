using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Partial fractions of <c>N(s) / (c · Π Fᵢᵏⁱ)</c> over known factors (<see cref="ParamFactorization"/>): the unknown
/// numerators come from comparing the coefficients of the powers of s, an exact linear system on rational functions of
/// the parameters (Gauss–Jordan).
/// </summary>
public static class ParamPartialFractions
{
    /// <summary>
    /// The fractions in the order of the factors and by growing power; zero numerators left out.
    /// The numerator must have a lower degree than the denominator.
    /// </summary>
    public static List<ParamFraction> Of(ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors)
    {
        ArgumentNullException.ThrowIfNull(numerator);
        ArgumentNullException.ThrowIfNull(constant);
        ArgumentNullException.ThrowIfNull(factors);
        if (numerator.IsZero)
        {
            return [];
        }

        ParamPolynomial monic = factors.Aggregate(ParamPolynomial.One, (product, f) => product * f.Factor.Base.Pow(f.Power));
        int n = monic.Degree;
        if (numerator.Degree >= n)
        {
            throw new ArgumentException("The function is not proper.", nameof(numerator));
        }

        ParamPolynomial target = numerator * constant.Inverse();
        var columns = new List<ParamPolynomial>();
        foreach ((ParamFactor factor, int power) in factors)
        {
            for (int j = 1; j <= power; j++)
            {
                ParamPolynomial cofactor = monic.DivideWithRemainder(factor.Base.Pow(j), out _);
                for (int d = 0; d < factor.Base.Degree; d++)
                {
                    columns.Add(cofactor * ParamPolynomial.S.Pow(d));
                }
            }
        }

        RationalFunction[] solution = Solve(columns, target, n);
        var fractions = new List<ParamFraction>();
        int index = 0;
        foreach ((ParamFactor factor, int power) in factors)
        {
            for (int j = 1; j <= power; j++)
            {
                int degree = factor.Base.Degree;
                ParamPolynomial top = ParamPolynomial.FromAscending(solution.Skip(index).Take(degree));
                index += degree;
                if (!top.IsZero)
                {
                    fractions.Add(new ParamFraction(factor, j, top));
                }
            }
        }

        return fractions;
    }

    // Σ x_k · column_k = target, comparing the n coefficients of s⁰ … sⁿ⁻¹.
    private static RationalFunction[] Solve(List<ParamPolynomial> columns, ParamPolynomial target, int n)
    {
        int m = columns.Count;
        var matrix = new RationalFunction[n][];
        for (int row = 0; row < n; row++)
        {
            matrix[row] = new RationalFunction[m + 1];
            for (int column = 0; column < m; column++)
            {
                matrix[row][column] = Surds.Reduce(columns[column][row]);
            }

            matrix[row][m] = Surds.Reduce(target[row]);
        }

        int pivotRow = 0;
        var pivots = new int[n];
        Array.Fill(pivots, -1);
        for (int column = 0; column < m && pivotRow < n; column++)
        {
            int found = Array.FindIndex(matrix, pivotRow, row => !row[column].IsZero);
            if (found < 0)
            {
                continue;
            }

            (matrix[pivotRow], matrix[found]) = (matrix[found], matrix[pivotRow]);
            RationalFunction pivot = matrix[pivotRow][column];
            for (int k = column; k <= m; k++)
            {
                matrix[pivotRow][k] = Surds.Reduce(matrix[pivotRow][k] / pivot);
            }

            for (int row = 0; row < n; row++)
            {
                if (row != pivotRow && !matrix[row][column].IsZero)
                {
                    RationalFunction factor = matrix[row][column];
                    for (int k = column; k <= m; k++)
                    {
                        matrix[row][k] = Surds.Reduce(matrix[row][k] - (factor * matrix[pivotRow][k]));
                    }
                }
            }

            pivots[pivotRow] = column;
            pivotRow++;
        }

        var result = new RationalFunction[m];
        Array.Fill(result, RationalFunction.Zero);
        for (int row = 0; row < n; row++)
        {
            if (pivots[row] >= 0)
            {
                result[pivots[row]] = matrix[row][m];
            }
        }

        return result;
    }
}
