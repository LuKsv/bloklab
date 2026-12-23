// Używamy drzewa wyrażeń z parsera (Expr).
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>Builds <see cref="MathNode"/> display trees from polynomials and rational functions (docs/MATH.md §7).</summary>
// Buduje drzewa wzorów (MathNode) z wielomianów i funkcji wymiernych w postaci jak na zajęciach.
public static class DisplayBuilder
{
    /// <summary>
    /// A chain written under each other with the equals signs aligned: <c>left = first</c>, then <c>= next</c> for every further step
    /// (the usual way to show a calculation: the formula, the substitution, the result).
    /// </summary>
    /// <param name="left">The left side of the first row.</param>
    /// <param name="steps">The right sides, in order (at least one).</param>
    // Łańcuch równości pisany pod sobą: lewa = pierwszy krok, potem „= następny”.
    public static MathNode ChainOf(MathNode left, params IEnumerable<MathNode> steps)
    {
        // Lewa strona nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Lista kroków nie może być null.
        ArgumentNullException.ThrowIfNull(steps);
        // Kopiujemy kroki do tablicy.
        MathNode[] nodes = [.. steps];
        // Potrzebny jest co najmniej jeden krok…
        if (nodes.Length == 0)
        {
            // …inaczej błąd.
            throw new ArgumentException("A chain needs at least one step.", nameof(steps));
        }

        // Pierwszy wiersz ma lewą stronę, kolejne tylko prawą (znak = w jednej kolumnie).
        return new MathNode.AlignedChain(new ValueList<MathNode.AlignedRow>(nodes.Select((node, i) => new MathNode.AlignedRow(i == 0 ? left : null, node))));
    }

    /// <summary>
    /// A polynomial in display form. Without <c>s</c>: the constant first, then increasing degree, within a degree the
    /// order of symbols (<c>1 + G2H2 + G1G2H1</c>). With <c>s</c>: decreasing powers of <c>s</c>, a coefficient with several
    /// terms in parentheses before its power (<c>(T1 + T2)s + 1</c>), the terms free of <c>s</c> last in the symbolic order.
    /// Coefficients ±1 are omitted and negative terms are shown as subtraction (<c>1 − G1G2H1</c>).
    /// </summary>
    // Wielomian w postaci do wyświetlenia (z s: malejące potęgi s; bez s: od wyrazu wolnego).
    public static MathNode FromPolynomial(Polynomial polynomial)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomian zerowy…
        if (polynomial.IsZero)
        {
            // …to liczba 0.
            return new MathNode.Number(BigRational.Zero);
        }

        // Z s: wyrazy według potęg s; bez s: porządek symboliczny.
        List<MathNode.SumTerm> terms = polynomial.Degree(Symbol.S) > 0 ? TermsInS(polynomial) : SymbolicTerms(polynomial);
        // Jeden dodatni wyraz to sam węzeł, inaczej suma.
        return terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    /// <summary>
    /// A rational function in display form: a fraction of <see cref="FromPolynomial"/> forms (so the denominator starts with
    /// its constant term, <c>1 + …</c>); denominator 1 gives the numerator alone; when every term of the numerator is
    /// negative, the minus stands before the fraction (<c>−H1/(1 + G1G2H1)</c>, <c>−(G1 + G2)/(1 + G1H1)</c>).
    /// </summary>
    // Funkcja wymierna jako ułamek; minus przed kreską, gdy cały licznik jest ujemny.
    public static MathNode FromRational(RationalFunction function)
    {
        // Funkcja nie może być null.
        ArgumentNullException.ThrowIfNull(function);
        // Licznik.
        Polynomial numerator = function.Numerator;
        // Mianownik 1…
        if (function.Denominator == Polynomial.One)
        {
            // …pokazujemy sam licznik.
            return FromPolynomial(numerator);
        }

        // Czy wszystkie wyrazy licznika są ujemne.
        bool negative = !numerator.IsZero && numerator.Terms.All(t => t.Coefficient.Sign < 0);
        // Ułamek z licznika (bez minusa) i mianownika.
        MathNode fraction = new MathNode.Fraction(FromPolynomial(negative ? -numerator : numerator), FromPolynomial(function.Denominator));
        // Minus przed ułamkiem, jeśli trzeba.
        return negative ? MathNode.Negate(fraction) : fraction;
    }

    /// <summary>
    /// A formula as the user typed it, without simplification (e.g. the value of a block): fractions, powers and subscripts
    /// as written. The parser keeps no parentheses, so they are put back only where precedence needs them; never around a
    /// whole numerator or denominator (the fraction bar groups them). A non-integer number was typed as a decimal and is
    /// shown as one (<c>0,5</c>).
    /// </summary>
    // Wzór tak, jak go wpisał użytkownik (bez upraszczania); nawiasy tylko tam, gdzie wymaga kolejność działań.
    public static MathNode FromExpr(Expr expr)
    {
        // Wyrażenie nie może być null.
        ArgumentNullException.ThrowIfNull(expr);
        // Wybór po typie węzła wyrażenia.
        return expr switch
        {
            // Liczba: całkowita albo bez skończonego rozwinięcia jako ułamek, inaczej dziesiętnie (tak jak wpisano).
            Expr.Number n => MathNode.FromNumber(n.Value, n.Value.IsInteger || !MathNode.HasFiniteDecimal(n.Value) ? NumberStyle.Fraction : NumberStyle.Decimal),
            // Symbol: węzeł symbolu (z indeksem).
            Expr.Symbol s => MathNode.FromSymbol(s.Value),
            // Dodawanie albo odejmowanie: suma składników.
            Expr.Add or Expr.Sub => new MathNode.Sum(new ValueList<MathNode.SumTerm>(SumTerms(expr))),
            // Minus jednoargumentowy: negacja (z nawiasem, gdy trzeba).
            Expr.Neg n => MathNode.Negate(GroupIfSigned(n.Operand)),
            // Mnożenie: iloczyn czynników (sumy w nawiasach).
            Expr.Mul => MathNode.ProductOf(Factors(expr).Select(GroupIfSigned)),
            // Dzielenie: ułamek.
            Expr.Div d => new MathNode.Fraction(FromExpr(d.Left), FromExpr(d.Right)),
            // Potęga: podstawa (w nawiasie, gdy złożona albo ujemna) i wykładnik.
            Expr.Pow p => new MathNode.Power(
                p.Base is Expr.Symbol || (p.Base is Expr.Number { Value.Sign: >= 0 }) ? FromExpr(p.Base) : new MathNode.Group(FromExpr(p.Base)),
                MathNode.FromNumber(p.Exponent)),
            // Nieznany węzeł to błąd programu.
            _ => throw new InvalidOperationException($"Unknown expression node {expr.GetType().Name}."),
        };
    }

    // Terms of a chain of + and −, left to right; a negated or summed right operand gets parentheses (a − (b + c), a + (−b)).
    // Składniki łańcucha + i − od lewej; prawy składnik z minusem albo sumą dostaje nawias.
    private static List<MathNode.SumTerm> SumTerms(Expr expr)
    {
        // Instrukcja switch po typie wyrażenia.
        switch (expr)
        {
            // Dodawanie albo odejmowanie…
            case Expr.Add or Expr.Sub:
                // …rzutujemy na działanie dwuargumentowe…
                var binary = (Expr.Binary)expr;
                // …składniki lewej części (rekurencja)…
                List<MathNode.SumTerm> terms = SumTerms(binary.Left);
                // …dopisujemy prawą część ze znakiem minus przy odejmowaniu…
                terms.Add(new MathNode.SumTerm(expr is Expr.Sub, GroupIfSigned(binary.Right)));
                // …i zwracamy listę.
                return terms;
            // Minus na początku…
            case Expr.Neg n:
                // A leading minus: −a + b.
                // …pierwszy składnik ujemny: −a + b.
                return [new MathNode.SumTerm(true, GroupIfSigned(n.Operand))];
            // Inne wyrażenie…
            default:
                // …jeden dodatni składnik.
                return [new MathNode.SumTerm(false, FromExpr(expr))];
        }
    }

    // Factors of a chain of products (explicit and implicit), left to right.
    // Czynniki łańcucha iloczynów od lewej.
    private static List<Expr> Factors(Expr expr)
    {
        // To nie mnożenie…
        if (expr is not Expr.Mul m)
        {
            // …więc jedyny czynnik to ono samo.
            return [expr];
        }

        // Czynniki lewej strony (rekurencja).
        List<Expr> factors = Factors(m.Left);
        // Dopisujemy czynniki prawej strony.
        factors.AddRange(Factors(m.Right));
        // Zwracamy listę.
        return factors;
    }

    // Sums and negations need parentheses inside a product, after a sign, or after another minus.
    // Sumy i negacje w iloczynie albo po znaku potrzebują nawiasu.
    private static MathNode GroupIfSigned(Expr expr) =>
        expr is Expr.Add or Expr.Sub or Expr.Neg ? new MathNode.Group(FromExpr(expr)) : FromExpr(expr);

    // Terms in the canonical order of Polynomial, which is the symbolic display order: constant, then by degree,
    // within a degree by the order of symbols.
    // Wyrazy w porządku wielomianu (wyraz wolny, potem rosnący stopień); znak osobno, wartość bezwzględna w węźle.
    private static List<MathNode.SumTerm> SymbolicTerms(Polynomial polynomial) =>
        [.. polynomial.Terms.Select(t => new MathNode.SumTerm(t.Coefficient.Sign < 0, TermNode(t.Coefficient.Abs(), t.Monomial)))];

    // Wyrazy wielomianu z s: malejące potęgi s, współczynnik złożony w nawiasie.
    private static List<MathNode.SumTerm> TermsInS(Polynomial polynomial)
    {
        // Współczynniki przy potęgach s od najwyższej.
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        // Najwyższa potęga.
        int degree = coefficients.Count - 1;
        // Lista wyrazów.
        var terms = new List<MathNode.SumTerm>();
        // Przechodzimy po współczynnikach.
        for (int i = 0; i <= degree; i++)
        {
            // Potęga s dla tego współczynnika.
            int power = degree - i;
            // Współczynnik (wielomian innych symboli).
            Polynomial coefficient = coefficients[i];
            // Zerowy współczynnik…
            if (coefficient.IsZero)
            {
                // …pomijamy.
                continue;
            }

            // Wyraz wolny (bez s)…
            if (power == 0)
            {
                // …dokładamy jego wyrazy w porządku symbolicznym.
                terms.AddRange(SymbolicTerms(coefficient));
            }
            // Współczynnik z jednym wyrazem…
            else if (coefficient.Terms.Count == 1)
            {
                // …rozbieramy go na jednomian i liczbę…
                (Monomial monomial, BigRational value) = coefficient.Terms[0];
                // …i dokładamy jeden wyraz: liczba·symbole·s^potęga.
                terms.Add(new MathNode.SumTerm(value.Sign < 0, TermNode(value.Abs(), monomial * Monomial.Of(Symbol.S, power))));
            }
            // Współczynnik złożony…
            else
            {
                // (T1 + T2)s; when the first term of the coefficient is negative: − (T1 + T2)s instead of + (−T1 − T2)s.
                // …czy zaczyna się od minusa…
                bool negative = coefficient.Terms[0].Coefficient.Sign < 0;
                // …nawias z współczynnikiem (bez minusa)…
                MathNode group = new MathNode.Group(FromPolynomial(negative ? -coefficient : coefficient));
                // …razy s^potęga, ze znakiem.
                terms.Add(new MathNode.SumTerm(negative, MathNode.ProductOf(group, PowerNode(Symbol.S, power))));
            }
        }

        // Zwracamy wyrazy.
        return terms;
    }

    // |coefficient| · monomial: the number only when it is not 1 (or there are no symbols), then the symbols with powers.
    // Węzeł wyrazu: liczba (pomijana, gdy 1) i symbole z potęgami.
    private static MathNode TermNode(BigRational magnitude, Monomial monomial)
    {
        // Lista czynników.
        var factors = new List<MathNode>();
        // Liczba różna od 1 albo brak symboli…
        if (magnitude != BigRational.One || monomial.IsOne)
        {
            // …dopisujemy liczbę.
            factors.Add(new MathNode.Number(magnitude));
        }

        // Dopisujemy symbole z potęgami.
        factors.AddRange(monomial.Factors.Select(f => PowerNode(f.Symbol, f.Exponent)));
        // Jeden czynnik to sam węzeł, inaczej iloczyn.
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    // Symbol w potędze (wykładnik 1 pomijamy).
    private static MathNode PowerNode(Symbol symbol, int exponent) =>
        exponent == 1 ? MathNode.FromSymbol(symbol) : new MathNode.Power(MathNode.FromSymbol(symbol), new MathNode.Number(exponent));
}
