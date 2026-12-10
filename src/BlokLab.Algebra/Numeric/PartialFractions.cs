using System.Collections.Immutable;
using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A rational function in one variable as a sum of a polynomial (the whole part) and partial fractions over the rationals:
/// <c>A/(s − p)^k</c> for a rational pole and <c>(As + B)/(s² + as + b)^k</c> for a pair of complex poles.
/// The result is exact; a factor without rational roots of degree above two stays one term with a numerator of lower degree.
/// </summary>
public sealed class PartialFractions
{
    private PartialFractions(Symbol variable, UnivariatePolynomial whole, ImmutableArray<PartialFractionTerm> terms)
    {
        Variable = variable;
        WholePart = whole;
        Terms = terms;
    }

    /// <summary>The variable of the function.</summary>
    public Symbol Variable { get; }

    /// <summary>The whole part (the quotient of the division of the numerator by the denominator); zero when the function is proper.</summary>
    public UnivariatePolynomial WholePart { get; }

    /// <summary>The fractions: by factor as in <see cref="FactoredPolynomial"/> (larger real pole first), then by growing power.</summary>
    public ImmutableArray<PartialFractionTerm> Terms { get; }

    /// <summary>Decomposes <paramref name="function"/>.</summary>
    /// <param name="function">A rational function whose only symbol is <paramref name="variable"/>.</param>
    /// <param name="variable">The variable, usually <c>s</c>.</param>
    /// <exception cref="ArgumentException">The function contains another symbol.</exception>
    public static PartialFractions Of(RationalFunction function, Symbol variable)
    {
        ArgumentNullException.ThrowIfNull(function);
        ArgumentNullException.ThrowIfNull(variable);
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(function.Numerator, variable);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, variable);
        UnivariatePolynomial whole = numerator.DivideWithRemainder(denominator, out UnivariatePolynomial rest);
        if (rest.IsZero)
        {
            return new PartialFractions(variable, whole, []);
        }

        // Unknowns: the coefficients of the numerator of every fraction. Their sum over the common denominator is the rest.
        FactoredPolynomial factored = FactoredPolynomial.Of(denominator);
        List<(PolynomialFactor Factor, int Power, UnivariatePolynomial Cofactor)> slots = [];
        foreach (PolynomialFactor factor in factored.Factors)
        {
            for (int power = 1; power <= factor.Power; power++)
            {
                UnivariatePolynomial cofactor = denominator.DivideWithRemainder(factor.Polynomial.Pow(power), out UnivariatePolynomial none);
                if (!none.IsZero)
                {
                    throw new InvalidOperationException("The factor does not divide the denominator.");
                }

                slots.Add((factor, power, cofactor));
            }
        }

        int size = denominator.Degree;
        BigRational[,] matrix = new BigRational[size, size + 1];
        int column = 0;
        List<(int Slot, int Index)> unknowns = [];
        for (int slot = 0; slot < slots.Count; slot++)
        {
            int degree = slots[slot].Factor.Polynomial.Degree;
            for (int j = 0; j < degree; j++)
            {
                // s^j · cofactor contributes to the coefficient of s^k in row k.
                UnivariatePolynomial shifted = UnivariatePolynomial.FromCoefficients([BigRational.One, .. Enumerable.Repeat(BigRational.Zero, j)]) * slots[slot].Cofactor;
                for (int k = 0; k <= shifted.Degree; k++)
                {
                    matrix[k, column] = shifted.Coefficients[shifted.Degree - k];
                }

                unknowns.Add((slot, j));
                column++;
            }
        }

        for (int k = 0; k <= rest.Degree; k++)
        {
            matrix[k, size] = rest.Coefficients[rest.Degree - k];
        }

        BigRational[] solution = Solve(matrix, size);
        ImmutableArray<PartialFractionTerm>.Builder terms = ImmutableArray.CreateBuilder<PartialFractionTerm>();
        int next = 0;
        for (int slot = 0; slot < slots.Count; slot++)
        {
            int degree = slots[slot].Factor.Polynomial.Degree;
            // Coefficients are collected from s^0 upwards; FromCoefficients wants the highest first.
            UnivariatePolynomial top = UnivariatePolynomial.FromCoefficients(solution.Skip(next).Take(degree).Reverse());
            next += degree;
            if (!top.IsZero)
            {
                terms.Add(new PartialFractionTerm(top, slots[slot].Factor.Polynomial, slots[slot].Power));
            }
        }

        return new PartialFractions(variable, whole, terms.ToImmutable());
    }

    /// <summary>Adds everything up again; equal to the original function.</summary>
    public RationalFunction ToRationalFunction()
    {
        RationalFunction sum = RationalFunction.FromPolynomial(WholePart.ToPolynomial(Variable));
        foreach (PartialFractionTerm term in Terms)
        {
            sum += new RationalFunction(term.Numerator.ToPolynomial(Variable), term.Base.Pow(term.Power).ToPolynomial(Variable));
        }

        return sum;
    }

    /// <summary>The sum as a display tree: <c>1/s − 1/(s + 1)</c>, with the whole part first.</summary>
    public MathNode ToMathNode()
    {
        List<MathNode.SumTerm> parts = [];
        if (!WholePart.IsZero)
        {
            MathNode whole = DisplayBuilder.FromPolynomial(WholePart.ToPolynomial(Variable));
            parts.Add(MathNode.Plus(whole));
        }

        foreach (PartialFractionTerm term in Terms)
        {
            bool negative = term.Numerator.LeadingCoefficient.Sign < 0;
            UnivariatePolynomial numerator = negative ? term.Numerator * new BigRational(-1) : term.Numerator;
            MathNode top = DisplayBuilder.FromPolynomial(numerator.ToPolynomial(Variable));
            MathNode inner = DisplayBuilder.FromPolynomial(term.Base.ToPolynomial(Variable));
            bool bare = term.Base.Degree == 1 && term.Base.Coefficients[1].IsZero && term.Base.Coefficients[0] == BigRational.One;
            MathNode bottom = bare ? inner : new MathNode.Group(inner);
            if (term.Power > 1)
            {
                bottom = new MathNode.Power(bottom, new MathNode.Number(term.Power));
            }

            parts.Add(new MathNode.SumTerm(negative, new MathNode.Fraction(top, bottom)));
        }

        return parts.Count == 0 ? new MathNode.Number(BigRational.Zero) : MathNode.SumOf(parts);
    }

    // Gauss–Jordan elimination on [A | b] with exact fractions; the matrix of a partial fraction system is never singular.
    private static BigRational[] Solve(BigRational[,] matrix, int size)
    {
        for (int pivot = 0; pivot < size; pivot++)
        {
            int row = pivot;
            while (row < size && matrix[row, pivot].IsZero)
            {
                row++;
            }

            if (row == size)
            {
                throw new InvalidOperationException("The partial fraction system is singular.");
            }

            if (row != pivot)
            {
                for (int c = 0; c <= size; c++)
                {
                    (matrix[pivot, c], matrix[row, c]) = (matrix[row, c], matrix[pivot, c]);
                }
            }

            BigRational divisor = matrix[pivot, pivot];
            for (int c = pivot; c <= size; c++)
            {
                matrix[pivot, c] /= divisor;
            }

            for (int other = 0; other < size; other++)
            {
                if (other == pivot || matrix[other, pivot].IsZero)
                {
                    continue;
                }

                BigRational factor = matrix[other, pivot];
                for (int c = pivot; c <= size; c++)
                {
                    matrix[other, c] -= factor * matrix[pivot, c];
                }
            }
        }

        return [.. Enumerable.Range(0, size).Select(i => matrix[i, size])];
    }
}
