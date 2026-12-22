using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The partial fractions by comparing coefficients (docs/MATH.md §12.5, LTR-013): the form of the expansion with letters, the common
/// denominator, the coefficients at the powers of s compared, the linear system solved by Gaussian elimination step by step, and
/// the check of every coefficient against the residues. Used to check the residue method and as the user's choice
/// („Rozłóż metodą współczynników”). Works on N(s)/D(s) after <see cref="InversePreparation"/>: rational coefficients only, an
/// irreducible quadratic factor (irrational or complex roots) gets the numerator B·s + C.
/// </summary>
public static class CoefficientComparison
{
    private static readonly string[] Alphabet = ["A", "B", "C", "D", "E", "G", "H", "K", "L", "M", "N", "P", "Q", "R", "U", "V", "W", "X", "Y", "Z"];

    /// <summary>The fractions of N/D (D monic and factored exactly); false when D has an approximate factor or too many unknowns.</summary>
    public static bool TrySolve(UnivariatePolynomial numerator, ExactFactorization denominator, [NotNullWhen(true)] out ImmutableArray<FractionPart>? parts)
    {
        ArgumentNullException.ThrowIfNull(numerator);
        ArgumentNullException.ThrowIfNull(denominator);
        parts = null;
        if (!TryBuild(numerator, denominator, out List<Piece>? pieces, out BigRational[][]? system))
        {
            return false;
        }

        BigRational[] solution = Solve(system, out _);
        parts = [.. Parts(pieces, solution)];
        return true;
    }

    /// <summary>The solution „Rozkład metodą porównania współczynników” of F(s); false with a Polish message when it cannot be done.</summary>
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(function);
        solution = null;
        if (!InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out message))
        {
            return false;
        }

        if (prepared.Numerator.IsZero || !TryBuild(prepared.Numerator, prepared.Denominator, out List<Piece>? pieces, out BigRational[][]? system))
        {
            message = "Ta funkcja nie ma części ułamkowej z dokładnym rozkładem mianownika, więc porównanie współczynników nie ma zastosowania.";
            return false;
        }

        UnivariatePolynomial d = prepared.Denominator.Expand();
        int n = d.Degree;
        var steps = new List<SolutionStep>(prepared.Steps);
        MathNode fraction = new MathNode.Fraction(Poly(prepared.Numerator), prepared.Denominator.ToMathNode(Symbol.S));
        steps.Add(Step(steps.Count + 1, "Postać rozkładu", "laplace.coefficients.form",
            "Każdy czynnik liniowy w potędze k daje k ułamków ze stałymi, trójmian bez pierwiastków wymiernych daje licznik postaci B·s + C.",
            MathNode.EquationOf(fraction, Sum(pieces.Select(piece => Letters(piece))))));
        steps.Add(Step(steps.Count + 1, "Wspólny mianownik", "laplace.coefficients.common",
            "Sprowadzamy prawą stronę do wspólnego mianownika D(s); liczniki muszą być równe dla każdego s.",
            MathNode.EquationOf(Poly(prepared.Numerator), Sum(pieces.Select(piece => LetterTimesCofactor(piece))))));
        var equations = new List<MathNode>();
        string[] unknowns = [.. pieces.SelectMany(piece => piece.Letters)];
        for (int row = 0; row < n; row++)
        {
            equations.Add(MathNode.EquationOf(Combination(system[row], unknowns), MathNode.FromNumber(system[row][^1])));
        }

        steps.Add(Step(steps.Count + 1, "Porównanie współczynników", "laplace.coefficients.compare",
            $"Porównujemy współczynniki przy s^{n - 1}, …, s⁰ po obu stronach: {n} równa{(n == 1 ? "nie" : n < 5 ? "nia" : "ń")} liniowych z {n} niewiadomymi.",
            [.. equations]));
        BigRational[] values = Solve(system, out BigRational[][] echelon);
        var reduced = new List<MathNode>();
        for (int row = 0; row < n; row++)
        {
            reduced.Add(MathNode.EquationOf(Combination(echelon[row], unknowns), MathNode.FromNumber(echelon[row][^1])));
        }

        steps.Add(Step(steps.Count + 1, "Rozwiązanie układu", "laplace.coefficients.solve",
            "Eliminacja Gaussa: od kolejnych równań odejmujemy wielokrotności poprzednich, aż każde ma o jedną niewiadomą mniej; potem podstawiamy od ostatniego.",
            [.. reduced, .. unknowns.Select((u, i) => MathNode.EquationOf(new MathNode.Symbol(u), MathNode.FromNumber(values[i])))]));
        ImmutableArray<FractionPart> parts = [.. Parts(pieces, values)];
        RationalFunction sum = parts.Aggregate(RationalFunction.Zero, (acc, part) => acc + part.ToRationalFunction());
        RationalFunction target = RationalFunction.FromPolynomial(prepared.Numerator.ToPolynomial(Symbol.S)) / RationalFunction.FromPolynomial(d.ToPolynomial(Symbol.S));
        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(fraction, Sum(parts.Select(Display)))));
        bool residues = AgreesWithResidues(prepared, parts);
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "suma ułamków", "funkcją wyjściową", sum == target,
            "Dodajemy otrzymane ułamki i porównujemy z N(s)/D(s)."));
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "residua", "współczynnikami z metody residuów", residues,
            "Każdy współczynnik liczymy drugi raz z residuów (dla trójmianu: B = r₁ + r₂, C = −(r₁s₂ + r₂s₁))."));
        if (sum != target || !residues)
        {
            message = "Sprawdzenie rozkładu nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            return false;
        }

        solution = new Solution("Rozkład na ułamki proste", "porównanie współczynników", steps,
            MathNode.EquationOf(fraction, Sum(parts.Select(Display))), verifiedBy: ["residua"]);
        return true;
    }

    /// <summary>
    /// Whether every coefficient agrees with the residues: for (s − p)ʲ the coefficient is the residue of (s − p)^(j−1)·N/D at p,
    /// for a quadratic with roots s₁, s₂ B = r₁ + r₂ and C = −(r₁s₂ + r₂s₁).
    /// </summary>
    public static bool AgreesWithResidues(PreparedInverse prepared, IReadOnlyList<FractionPart> parts)
    {
        ArgumentNullException.ThrowIfNull(prepared);
        ArgumentNullException.ThrowIfNull(parts);
        foreach (FractionPart part in parts)
        {
            ExactFactor factor = prepared.Denominator.Factors.First(f => f.Polynomial == part.Factor);
            UnivariatePolynomial others = prepared.Denominator.Factors.Where(other => !ReferenceEquals(other, factor))
                .Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, other) => acc * other.Polynomial.Pow(other.Power));
            if (factor.Polynomial.Degree == 1)
            {
                // A_j = 1/(n−j)!·dⁿ⁻ʲ/dsⁿ⁻ʲ[(s − p)ⁿF] at p.
                int k = factor.Power - part.Power;
                ExactComplex value = new UnivariateRational(prepared.Numerator, others).Derivative(k).Evaluate(factor.Roots[0]) * (BigRational.One / Factorial(k));
                if (value != (ExactComplex)part.Numerator.Evaluate(BigRational.Zero))
                {
                    return false;
                }
            }
            else if (factor.Power == 1)
            {
                var rest = new UnivariateRational(prepared.Numerator, others);
                ExactComplex s1 = factor.Roots[0];
                ExactComplex s2 = factor.Roots[1];
                ExactComplex r1 = rest.Evaluate(s1) / (s1 - s2);
                ExactComplex r2 = rest.Evaluate(s2) / (s2 - s1);
                BigRational b = part.Numerator.Degree == 1 ? part.Numerator.Coefficients[0] : BigRational.Zero;
                BigRational c = part.Numerator.IsZero ? BigRational.Zero : part.Numerator.Coefficients[^1];
                if (r1 + r2 != (ExactComplex)b || -((r1 * s2) + (r2 * s1)) != (ExactComplex)c)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private sealed record Piece(UnivariatePolynomial Factor, int Power, string[] Letters, UnivariatePolynomial Cofactor);

    private static bool TryBuild(UnivariatePolynomial numerator, ExactFactorization denominator, [NotNullWhen(true)] out List<Piece>? pieces, [NotNullWhen(true)] out BigRational[][]? system)
    {
        pieces = null;
        system = null;
        if (!denominator.IsExact || numerator.IsZero)
        {
            return false;
        }

        UnivariatePolynomial d = denominator.Expand();
        int n = d.Degree;
        if (n > Alphabet.Length)
        {
            return false;
        }

        var list = new List<Piece>();
        int letter = 0;
        foreach (ExactFactor factor in denominator.Factors)
        {
            // Rational roots stay linear; irrational and complex pairs are kept as the rational quadratic.
            for (int power = 1; power <= factor.Power; power++)
            {
                UnivariatePolynomial cofactor = d.DivideWithRemainder(factor.Polynomial.Pow(power), out _);
                string[] letters = factor.Polynomial.Degree == 1 ? [Alphabet[letter++]] : [Alphabet[letter++], Alphabet[letter++]];
                list.Add(new Piece(factor.Polynomial, power, letters, cofactor));
            }
        }

        // Column j: the coefficients of the polynomial multiplying the j-th unknown (cofactor, or s·cofactor for B in B·s + C).
        var columns = new List<UnivariatePolynomial>();
        foreach (Piece piece in list)
        {
            if (piece.Letters.Length == 2)
            {
                columns.Add(piece.Cofactor * UnivariatePolynomial.FromCoefficients([BigRational.One, BigRational.Zero]));
            }

            columns.Add(piece.Cofactor);
        }

        var rows = new BigRational[n][];
        for (int row = 0; row < n; row++)
        {
            int power = n - 1 - row;
            rows[row] = [.. columns.Select(column => CoefficientAt(column, power)), CoefficientAt(numerator, power)];
        }

        pieces = list;
        system = rows;
        return true;
    }

    private static BigRational CoefficientAt(UnivariatePolynomial polynomial, int power)
    {
        int index = polynomial.Degree - power;
        return index >= 0 && index < polynomial.Coefficients.Length ? polynomial.Coefficients[index] : BigRational.Zero;
    }

    // Gaussian elimination with back substitution; echelon is the triangular system (each row starts with 1).
    private static BigRational[] Solve(BigRational[][] system, out BigRational[][] echelon)
    {
        int n = system.Length;
        BigRational[][] m = [.. system.Select(row => row.ToArray())];
        for (int col = 0; col < n; col++)
        {
            int pivot = Enumerable.Range(col, n - col).First(r => !m[r][col].IsZero);
            (m[col], m[pivot]) = (m[pivot], m[col]);
            BigRational lead = m[col][col];
            m[col] = [.. m[col].Select(x => x / lead)];
            for (int r = col + 1; r < n; r++)
            {
                BigRational factor = m[r][col];
                if (!factor.IsZero)
                {
                    m[r] = [.. m[r].Select((x, i) => x - (factor * m[col][i]))];
                }
            }
        }

        echelon = [.. m.Select(row => row.ToArray())];
        var x = new BigRational[n];
        for (int r = n - 1; r >= 0; r--)
        {
            BigRational value = m[r][n];
            for (int c = r + 1; c < n; c++)
            {
                value -= m[r][c] * x[c];
            }

            x[r] = value;
        }

        return x;
    }

    private static IEnumerable<FractionPart> Parts(List<Piece> pieces, BigRational[] values)
    {
        int i = 0;
        foreach (Piece piece in pieces)
        {
            UnivariatePolynomial numerator = piece.Letters.Length == 1
                ? UnivariatePolynomial.FromCoefficients([values[i++]])
                : UnivariatePolynomial.FromCoefficients([values[i++], values[i++]]);
            yield return new FractionPart(piece.Factor, piece.Power, piece.Letters, numerator);
        }
    }

    private static MathNode Combination(BigRational[] row, string[] unknowns)
    {
        var terms = new List<MathNode.SumTerm>();
        for (int i = 0; i < unknowns.Length; i++)
        {
            if (row[i].IsZero)
            {
                continue;
            }

            MathNode letter = new MathNode.Symbol(unknowns[i]);
            BigRational magnitude = row[i].Abs();
            terms.Add(new MathNode.SumTerm(row[i].Sign < 0, magnitude == BigRational.One ? letter : MathNode.ProductOf(new MathNode.Number(magnitude), letter)));
        }

        return terms.Count == 0 ? new MathNode.Number(BigRational.Zero)
            : terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    private static MathNode Letters(Piece piece)
    {
        MathNode top = piece.Letters.Length == 1 ? new MathNode.Symbol(piece.Letters[0])
            : MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol(piece.Letters[0]), new MathNode.Symbol("s"))), MathNode.Plus(new MathNode.Symbol(piece.Letters[1])));
        return new MathNode.Fraction(top, Power(piece.Factor, piece.Power));
    }

    private static MathNode LetterTimesCofactor(Piece piece)
    {
        MathNode top = piece.Letters.Length == 1 ? new MathNode.Symbol(piece.Letters[0])
            : new MathNode.Group(MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol(piece.Letters[0]), new MathNode.Symbol("s"))), MathNode.Plus(new MathNode.Symbol(piece.Letters[1]))));
        return piece.Cofactor.Degree == 0 ? top : MathNode.ProductOf(top, new MathNode.Group(Poly(piece.Cofactor)));
    }

    private static MathNode Display(FractionPart part) => new MathNode.Fraction(Poly(part.Numerator), Power(part.Factor, part.Power));

    private static MathNode Power(UnivariatePolynomial factor, int power)
    {
        MathNode inner = Poly(factor);
        bool bare = factor.Degree == 1 && factor.Coefficients[1].IsZero;
        return power == 1 ? inner : new MathNode.Power(bare ? inner : new MathNode.Group(inner), new MathNode.Number(power));
    }

    private static MathNode Sum(IEnumerable<MathNode> nodes)
    {
        MathNode[] list = [.. nodes];
        return list.Length == 1 ? list[0] : MathNode.SumOf([.. list.Select(MathNode.Plus)]);
    }

    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(System.Numerics.BigInteger.One, (acc, i) => acc * i));

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
