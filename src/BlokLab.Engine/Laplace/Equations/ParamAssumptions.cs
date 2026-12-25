// Przestrzenie nazw algebry i wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The assumptions under which a result with parameters holds: every expression of the parameters that the solution
/// divides by is not zero. Written as single factors, e.g. <c>a ≠ b</c>, <c>R ≠ 0</c>, <c>L ≠ 0</c>, sorted, without repeats.
/// </summary>
// Założenia o parametrach (np. a ≠ 0), bez których wynik nie ma sensu; klasa statyczna.
internal static class ParamAssumptions
{
    /// <summary>
    /// The assumptions for the divisors <paramref name="divisors"/> (they must not be zero) and for the denominators of
    /// <paramref name="values"/> (each value is defined only when its denominator is not zero).
    /// </summary>
    // Założenia z dzielników i wartości.
    public static IReadOnlyList<MathNode> Of(IEnumerable<RationalFunction> divisors, IEnumerable<RationalFunction> values) =>
        Of(divisors, values, []);

    /// <summary>Like the other overload, without the factors in <paramref name="implied"/> (already said to be positive).</summary>
    // Założenia, pomijając te wynikające z implied.
    public static IReadOnlyList<MathNode> Of(IEnumerable<RationalFunction> divisors, IEnumerable<RationalFunction> values, IEnumerable<RationalFunction> implied)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(implied);
        // Czynniki już znane.
        var known = new List<Polynomial>();
        // Dla każdej wartości…
        foreach (RationalFunction value in implied)
        {
            // …licznik…
            Collect(value.Numerator, known);
            // …mianownik.
            Collect(value.Denominator, known);
        }

        // Czynniki.
        var factors = new List<Polynomial>();
        // Dla każdego dzielnika…
        foreach (RationalFunction divisor in divisors)
        {
            // …licznik…
            Collect(divisor.Numerator, factors);
            // …mianownik.
            Collect(divisor.Denominator, factors);
        }

        // Dla każdej wartości…
        foreach (RationalFunction value in values)
        {
            // …mianownik.
            Collect(value.Denominator, factors);
        }

        // Rozbijamy wspólne dzielniki.
        Refine(factors);
        // Usuwamy znane.
        factors.RemoveAll(known.Contains);
        // Wzory bez powtórzeń, posortowane.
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
        // Stały: nic.
        if (polynomial.IsConstant)
        {
            // Koniec.
            return;
        }

        // Część jednomianowa.
        Monomial content = polynomial.MonomialContent;
        // Każdy symbol…
        foreach ((Symbol symbol, _) in content.Factors)
        {
            // …osobno.
            Add(Polynomial.Of(symbol), factors);
        }

        // Reszta.
        Polynomial rest = polynomial;
        // Dzielimy przez część jednomianową…
        if (!content.IsOne && Polynomial.TryDivideExact(polynomial, Polynomial.FromTerms([(content, BigRational.One)]), out Polynomial? quotient))
        {
            // …iloraz.
            rest = quotient;
        }

        // Reszta niestała…
        if (!rest.IsConstant)
        {
            // …dodajemy.
            Add(rest.PrimitivePart(), factors);
        }
    }

    // Dodaje czynnik, jeśli może być zerem i jeszcze go nie ma.
    private static void Add(Polynomial factor, List<Polynomial> factors)
    {
        // Numbers with roots (√2, 1 + √3) are never zero: nothing to assume.
        if (!Surds.IsNumberWithRoots(factor) && !factors.Contains(factor))
        {
            // Dodajemy.
            factors.Add(factor);
        }
    }

    // Splits factors that share a common divisor (e.g. (a − b)² and a − b), so every listed factor is as small as known.
    private static void Refine(List<Polynomial> factors)
    {
        // Czy była zmiana.
        bool changed = true;
        // Do 20 rund…
        for (int round = 0; changed && round < 20; round++)
        {
            // …bez zmian…
            changed = false;
            // …każda para…
            for (int i = 0; i < factors.Count && !changed; i++)
            {
                // …z każdym innym…
                for (int j = 0; j < factors.Count && !changed; j++)
                {
                    // …ten sam…
                    if (i == j)
                    {
                        // …pomijamy.
                        continue;
                    }

                    // …NWD…
                    Polynomial gcd = Polynomial.Gcd(factors[i], factors[j]);
                    // …stały albo równy…
                    if (gcd.IsConstant || gcd == factors[i].PrimitivePart())
                    {
                        // …pomijamy.
                        continue;
                    }

                    // factors[i] is a proper multiple of gcd: replace it by gcd and the cofactor.
                    Polynomial whole = factors[i];
                    // …usuwamy…
                    factors.RemoveAt(i);
                    // …dodajemy NWD…
                    Add(gcd, factors);
                    // …iloraz niestały…
                    if (Polynomial.TryDivideExact(whole, gcd, out Polynomial? rest) && !rest.IsConstant)
                    {
                        // …też dodajemy.
                        Collect(rest, factors);
                    }

                    // …zmiana.
                    changed = true;
                }
            }
        }

        // A power of one factor, (a − b)² → a − b.
        for (int i = 0; i < factors.Count; i++)
        {
            // Dla każdego innego…
            foreach (Polynomial other in factors.ToList())
            {
                // …jest jego potęgą…
                if (other != factors[i] && !other.IsConstant && IsPowerOf(factors[i], other))
                {
                    // …usuwamy…
                    factors.RemoveAt(i);
                    // …cofamy indeks…
                    i--;
                    // …dalej.
                    break;
                }
            }
        }
    }

    // Czy wielomian jest potęgą czynnika.
    private static bool IsPowerOf(Polynomial polynomial, Polynomial factor)
    {
        // Reszta.
        Polynomial rest = polynomial;
        // Do 10 razy…
        for (int k = 0; k < 10 && !rest.IsConstant; k++)
        {
            // …nie dzieli się…
            if (!Polynomial.TryDivideExact(rest, factor, out Polynomial? quotient))
            {
                // …nie.
                return false;
            }

            // …iloraz.
            rest = quotient;
        }

        // Stała i coś podzielono.
        return rest.IsConstant && rest != polynomial;
    }

    // u − v is shown as u ≠ v; anything else as p ≠ 0.
    private static MathNode Node(Polynomial factor)
    {
        // Dwa wyrazy ±u ± v różnych znaków…
        if (factor.Terms.Count == 2
            && factor.Terms.All(t => t.Monomial.Degree == 1 && (t.Coefficient == BigRational.One || t.Coefficient == -BigRational.One))
            && factor.Terms[0].Coefficient != factor.Terms[1].Coefficient)
        {
            // …strony…
            MathNode[] sides = [.. factor.Terms
                .Select(t => ParamValue.Node(RationalFunction.FromPolynomial(Polynomial.FromTerms([(t.Monomial, BigRational.One)]))))
                .OrderBy(TextFormatter.Format, StringComparer.Ordinal)];
            // …u ≠ v.
            return MathNode.RowOf(sides[0], new MathNode.Text("≠"), sides[1]);
        }

        // c·u + k with a single symbol u: u ≠ −k/c.
        if (factor.Terms.Count == 2 && factor.Terms.Count(t => t.Monomial.IsOne) == 1 && factor.Terms.Single(t => !t.Monomial.IsOne).Monomial.Degree == 1)
        {
            // Symbol i współczynnik.
            (Monomial symbol, BigRational c) = factor.Terms.Single(t => !t.Monomial.IsOne);
            // Stała.
            BigRational k = factor.Terms.Single(t => t.Monomial.IsOne).Coefficient;
            // Lewa strona.
            MathNode left = ParamValue.Node(RationalFunction.FromPolynomial(Polynomial.FromTerms([(symbol, BigRational.One)])));
            // u ≠ −k/c.
            return MathNode.RowOf(left, new MathNode.Text("≠"), ParamValue.Signed(ParamValue.Of(-k / c)));
        }

        // Inaczej p ≠ 0.
        return MathNode.RowOf(ParamValue.Node(RationalFunction.FromPolynomial(factor)), new MathNode.Text("≠"), new MathNode.Number(BigRational.Zero));
    }
}
