using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The assumptions under which a result with parameters holds: every expression of the parameters that the solution
/// divides by is not zero. Written as single factors, e.g. <c>a ≠ b</c>, <c>R ≠ 0</c>, <c>L ≠ 0</c>, sorted, without repeats.
/// </summary>
internal static class ParamAssumptions
{
    /// <summary>
    /// The assumptions for the divisors <paramref name="divisors"/> (they must not be zero) and for the denominators of
    /// <paramref name="values"/> (each value is defined only when its denominator is not zero).
    /// </summary>
    public static IReadOnlyList<MathNode> Of(IEnumerable<RationalFunction> divisors, IEnumerable<RationalFunction> values) =>
        Of(divisors, values, []);

    /// <summary>Like the other overload, without the factors in <paramref name="implied"/> (already said to be positive).</summary>
    public static IReadOnlyList<MathNode> Of(IEnumerable<RationalFunction> divisors, IEnumerable<RationalFunction> values, IEnumerable<RationalFunction> implied)
    {
        ArgumentNullException.ThrowIfNull(implied);
        var known = new List<Polynomial>();
        foreach (RationalFunction value in implied)
        {
            Collect(value.Numerator, known);
            Collect(value.Denominator, known);
        }

        var factors = new List<Polynomial>();
        foreach (RationalFunction divisor in divisors)
        {
            Collect(divisor.Numerator, factors);
            Collect(divisor.Denominator, factors);
        }

        foreach (RationalFunction value in values)
        {
            Collect(value.Denominator, factors);
        }

        Refine(factors);
        factors.RemoveAll(known.Contains);
        return [.. factors
            .Select(Node)
            .Select(node => (Node: node, Text: TextFormatter.Format(node)))
            .DistinctBy(pair => pair.Text)
            .OrderBy(pair => pair.Text, StringComparer.Ordinal)
            .Select(pair => pair.Node)];
    }

    // A monomial content gives one assumption per symbol; the rest is kept whole (primitive, with a fixed sign).
    private static void Collect(Polynomial polynomial, List<Polynomial> factors)
    {
        if (polynomial.IsConstant)
        {
            return;
        }

        Monomial content = polynomial.MonomialContent;
        foreach ((Symbol symbol, _) in content.Factors)
        {
            Add(Polynomial.Of(symbol), factors);
        }

        Polynomial rest = polynomial;
        if (!content.IsOne && Polynomial.TryDivideExact(polynomial, Polynomial.FromTerms([(content, BigRational.One)]), out Polynomial? quotient))
        {
            rest = quotient;
        }

        if (!rest.IsConstant)
        {
            Add(rest.PrimitivePart(), factors);
        }
    }

    private static void Add(Polynomial factor, List<Polynomial> factors)
    {
        // Numbers with roots (√2, 1 + √3) are never zero: nothing to assume.
        if (!Surds.IsNumberWithRoots(factor) && !factors.Contains(factor))
        {
            factors.Add(factor);
        }
    }

    // Splits factors that share a common divisor (e.g. (a − b)² and a − b), so every listed factor is as small as known.
    private static void Refine(List<Polynomial> factors)
    {
        bool changed = true;
        for (int round = 0; changed && round < 20; round++)
        {
            changed = false;
            for (int i = 0; i < factors.Count && !changed; i++)
            {
                for (int j = 0; j < factors.Count && !changed; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }

                    Polynomial gcd = Polynomial.Gcd(factors[i], factors[j]);
                    if (gcd.IsConstant || gcd == factors[i].PrimitivePart())
                    {
                        continue;
                    }

                    // factors[i] is a proper multiple of gcd: replace it by gcd and the cofactor.
                    Polynomial whole = factors[i];
                    factors.RemoveAt(i);
                    Add(gcd, factors);
                    if (Polynomial.TryDivideExact(whole, gcd, out Polynomial? rest) && !rest.IsConstant)
                    {
                        Collect(rest, factors);
                    }

                    changed = true;
                }
            }
        }

        // A power of one factor, (a − b)² → a − b.
        for (int i = 0; i < factors.Count; i++)
        {
            foreach (Polynomial other in factors.ToList())
            {
                if (other != factors[i] && !other.IsConstant && IsPowerOf(factors[i], other))
                {
                    factors.RemoveAt(i);
                    i--;
                    break;
                }
            }
        }
    }

    private static bool IsPowerOf(Polynomial polynomial, Polynomial factor)
    {
        Polynomial rest = polynomial;
        for (int k = 0; k < 10 && !rest.IsConstant; k++)
        {
            if (!Polynomial.TryDivideExact(rest, factor, out Polynomial? quotient))
            {
                return false;
            }

            rest = quotient;
        }

        return rest.IsConstant && rest != polynomial;
    }

    // u − v is shown as u ≠ v; anything else as p ≠ 0.
    private static MathNode Node(Polynomial factor)
    {
        if (factor.Terms.Count == 2
            && factor.Terms.All(t => t.Monomial.Degree == 1 && (t.Coefficient == BigRational.One || t.Coefficient == -BigRational.One))
            && factor.Terms[0].Coefficient != factor.Terms[1].Coefficient)
        {
            MathNode[] sides = [.. factor.Terms
                .Select(t => ParamValue.Node(RationalFunction.FromPolynomial(Polynomial.FromTerms([(t.Monomial, BigRational.One)]))))
                .OrderBy(TextFormatter.Format, StringComparer.Ordinal)];
            return MathNode.RowOf(sides[0], new MathNode.Text("≠"), sides[1]);
        }

        // c·u + k with a single symbol u: u ≠ −k/c.
        if (factor.Terms.Count == 2 && factor.Terms.Count(t => t.Monomial.IsOne) == 1 && factor.Terms.Single(t => !t.Monomial.IsOne).Monomial.Degree == 1)
        {
            (Monomial symbol, BigRational c) = factor.Terms.Single(t => !t.Monomial.IsOne);
            BigRational k = factor.Terms.Single(t => t.Monomial.IsOne).Coefficient;
            MathNode left = ParamValue.Node(RationalFunction.FromPolynomial(Polynomial.FromTerms([(symbol, BigRational.One)])));
            return MathNode.RowOf(left, new MathNode.Text("≠"), ParamValue.Signed(ParamValue.Of(-k / c)));
        }

        return MathNode.RowOf(ParamValue.Node(RationalFunction.FromPolynomial(factor)), new MathNode.Text("≠"), new MathNode.Number(BigRational.Zero));
    }
}
