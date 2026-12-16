using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Partial fractions of a proper rational function of s over the factors of <see cref="ExactFactorization"/>: linear
/// factors with rational roots and quadratic factors with complex roots (also when the denominator is a product of
/// several quadratics, e.g. (s² + 1)(s² + 4)). The numerators come from comparing the coefficients (an exact linear system).
/// </summary>
public static class ExactPartialFractions
{
    /// <summary>
    /// The fractions <c>A/(s − p)ʲ</c> and <c>(Bs + C)/(s² + bs + c)ʲ</c> with monic bases, in the order of the factors and by
    /// growing power; null when the function is not proper or the denominator has irrational real or only approximate roots.
    /// </summary>
    public static ImmutableArray<PartialFractionTerm>? Of(RationalFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S);
        if (numerator.IsZero)
        {
            return [];
        }

        if (numerator.Degree >= denominator.Degree)
        {
            return null;
        }

        ExactFactorization factorization = ExactFactorization.Of(denominator);
        if (factorization.Factors.Any(f => f.Kind is not (ExactFactorKind.RationalRoot or ExactFactorKind.ComplexPair)))
        {
            return null;
        }

        int n = denominator.Degree;
        UnivariatePolynomial monic = denominator * factorization.Constant.Inverse();
        UnivariatePolynomial target = numerator * factorization.Constant.Inverse();

        // One column per unknown coefficient: the polynomial it multiplies after clearing the denominator.
        var columns = new List<UnivariatePolynomial>();
        var owners = new List<(int Factor, int Power, int Degree)>();
        for (int f = 0; f < factorization.Factors.Length; f++)
        {
            ExactFactor factor = factorization.Factors[f];
            for (int j = 1; j <= factor.Power; j++)
            {
                UnivariatePolynomial cofactor = monic.DivideWithRemainder(factor.Polynomial.Pow(j), out _);
                for (int d = factor.Polynomial.Degree - 1; d >= 0; d--)
                {
                    columns.Add(cofactor * UnivariatePolynomial.FromCoefficients([BigRational.One, .. Enumerable.Repeat(BigRational.Zero, d)]));
                    owners.Add((f, j, d));
                }
            }
        }

        BigRational[] solution = Solve(columns, target, n);
        var terms = new List<PartialFractionTerm>();
        int index = 0;
        for (int f = 0; f < factorization.Factors.Length; f++)
        {
            ExactFactor factor = factorization.Factors[f];
            for (int j = 1; j <= factor.Power; j++)
            {
                int degree = factor.Polynomial.Degree;
                UnivariatePolynomial top = UnivariatePolynomial.FromCoefficients(solution.Skip(index).Take(degree));
                index += degree;
                if (!top.IsZero)
                {
                    terms.Add(new PartialFractionTerm(top, factor.Polynomial, j));
                }
            }
        }

        return [.. terms];
    }

    // Solves Σ x_k · column_k = target by comparing the n coefficients (Gauss–Jordan on exact fractions).
    private static BigRational[] Solve(List<UnivariatePolynomial> columns, UnivariatePolynomial target, int n)
    {
        var matrix = new BigRational[n][];
        for (int row = 0; row < n; row++)
        {
            matrix[row] = new BigRational[columns.Count + 1];
            for (int column = 0; column < columns.Count; column++)
            {
                matrix[row][column] = CoefficientOf(columns[column], row);
            }

            matrix[row][columns.Count] = CoefficientOf(target, row);
        }

        int pivotRow = 0;
        for (int column = 0; column < columns.Count && pivotRow < n; column++)
        {
            int found = Array.FindIndex(matrix, pivotRow, row => !row[column].IsZero);
            if (found < 0)
            {
                continue;
            }

            (matrix[pivotRow], matrix[found]) = (matrix[found], matrix[pivotRow]);
            BigRational pivot = matrix[pivotRow][column];
            for (int k = column; k <= columns.Count; k++)
            {
                matrix[pivotRow][k] /= pivot;
            }

            for (int row = 0; row < n; row++)
            {
                if (row != pivotRow && !matrix[row][column].IsZero)
                {
                    BigRational factor = matrix[row][column];
                    for (int k = column; k <= columns.Count; k++)
                    {
                        matrix[row][k] -= factor * matrix[pivotRow][k];
                    }
                }
            }

            pivotRow++;
        }

        var result = new BigRational[columns.Count];
        for (int row = 0; row < Math.Min(n, columns.Count); row++)
        {
            int lead = Array.FindIndex(matrix[row], 0, columns.Count, value => !value.IsZero);
            if (lead >= 0)
            {
                result[lead] = matrix[row][columns.Count];
            }
        }

        return result;
    }

    // The coefficient of s^power.
    private static BigRational CoefficientOf(UnivariatePolynomial polynomial, int power) =>
        power <= polynomial.Degree ? polynomial.Coefficients[polynomial.Degree - power] : BigRational.Zero;
}
