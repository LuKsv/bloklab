namespace BlokLab.Algebra.Display;

/// <summary>Builds <see cref="MathNode"/> display trees from polynomials and rational functions (docs/MATH.md §7).</summary>
public static class DisplayBuilder
{
    /// <summary>
    /// A polynomial in display form. Without <c>s</c>: the constant first, then increasing degree, within a degree the
    /// order of symbols (<c>1 + G2H2 + G1G2H1</c>). With <c>s</c>: decreasing powers of <c>s</c>, a coefficient with several
    /// terms in parentheses before its power (<c>(T1 + T2)s + 1</c>), the terms free of <c>s</c> last in the symbolic order.
    /// Coefficients ±1 are omitted and negative terms are shown as subtraction (<c>1 − G1G2H1</c>).
    /// </summary>
    public static MathNode FromPolynomial(Polynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.IsZero)
        {
            return new MathNode.Number(BigRational.Zero);
        }

        List<MathNode.SumTerm> terms = polynomial.Degree(Symbol.S) > 0 ? TermsInS(polynomial) : SymbolicTerms(polynomial);
        return terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    /// <summary>
    /// A rational function in display form: a fraction of <see cref="FromPolynomial"/> forms (so the denominator starts with
    /// its constant term, <c>1 + …</c>); denominator 1 gives the numerator alone; when every term of the numerator is
    /// negative, the minus stands before the fraction (<c>−H1/(1 + G1G2H1)</c>, <c>−(G1 + G2)/(1 + G1H1)</c>).
    /// </summary>
    public static MathNode FromRational(RationalFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        Polynomial numerator = function.Numerator;
        if (function.Denominator == Polynomial.One)
        {
            return FromPolynomial(numerator);
        }

        bool negative = !numerator.IsZero && numerator.Terms.All(t => t.Coefficient.Sign < 0);
        MathNode fraction = new MathNode.Fraction(FromPolynomial(negative ? -numerator : numerator), FromPolynomial(function.Denominator));
        return negative ? MathNode.Negate(fraction) : fraction;
    }

    // Terms in the canonical order of Polynomial, which is the symbolic display order: constant, then by degree,
    // within a degree by the order of symbols.
    private static List<MathNode.SumTerm> SymbolicTerms(Polynomial polynomial) =>
        [.. polynomial.Terms.Select(t => new MathNode.SumTerm(t.Coefficient.Sign < 0, TermNode(t.Coefficient.Abs(), t.Monomial)))];

    private static List<MathNode.SumTerm> TermsInS(Polynomial polynomial)
    {
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        int degree = coefficients.Count - 1;
        var terms = new List<MathNode.SumTerm>();
        for (int i = 0; i <= degree; i++)
        {
            int power = degree - i;
            Polynomial coefficient = coefficients[i];
            if (coefficient.IsZero)
            {
                continue;
            }

            if (power == 0)
            {
                terms.AddRange(SymbolicTerms(coefficient));
            }
            else if (coefficient.Terms.Count == 1)
            {
                (Monomial monomial, BigRational value) = coefficient.Terms[0];
                terms.Add(new MathNode.SumTerm(value.Sign < 0, TermNode(value.Abs(), monomial * Monomial.Of(Symbol.S, power))));
            }
            else
            {
                // (T1 + T2)s; when the first term of the coefficient is negative: − (T1 + T2)s instead of + (−T1 − T2)s.
                bool negative = coefficient.Terms[0].Coefficient.Sign < 0;
                MathNode group = new MathNode.Group(FromPolynomial(negative ? -coefficient : coefficient));
                terms.Add(new MathNode.SumTerm(negative, MathNode.ProductOf(group, PowerNode(Symbol.S, power))));
            }
        }

        return terms;
    }

    // |coefficient| · monomial: the number only when it is not 1 (or there are no symbols), then the symbols with powers.
    private static MathNode TermNode(BigRational magnitude, Monomial monomial)
    {
        var factors = new List<MathNode>();
        if (magnitude != BigRational.One || monomial.IsOne)
        {
            factors.Add(new MathNode.Number(magnitude));
        }

        factors.AddRange(monomial.Factors.Select(f => PowerNode(f.Symbol, f.Exponent)));
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    private static MathNode PowerNode(Symbol symbol, int exponent) =>
        exponent == 1 ? MathNode.FromSymbol(symbol) : new MathNode.Power(MathNode.FromSymbol(symbol), new MathNode.Number(exponent));
}
