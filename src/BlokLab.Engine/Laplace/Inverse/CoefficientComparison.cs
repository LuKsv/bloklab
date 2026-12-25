// Biblioteki: niezmienne tablice, atrybuty NotNullWhen, wielomiany i ułamki dokładne, wzory, kroki rozwiązania.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The partial fractions by comparing coefficients (docs/MATH.md §12.5, LTR-013): the form of the expansion with letters, the common
/// denominator, the coefficients at the powers of s compared, the linear system solved by Gaussian elimination step by step, and
/// the check of every coefficient against the residues. Used to check the residue method and as the user's choice
/// („Rozłóż metodą współczynników”). Works on N(s)/D(s) after <see cref="InversePreparation"/>: rational coefficients only, an
/// irreducible quadratic factor (irrational or complex roots) gets the numerator B·s + C.
/// </summary>
// Rozkład na ułamki proste metodą porównania współczynników (układ równań liniowych).
public static class CoefficientComparison
{
    // Litery niewiadomych w kolejności alfabetu (bez F, I, J, O, żeby nie myliły się z innymi symbolami).
    private static readonly string[] Alphabet = ["A", "B", "C", "D", "E", "G", "H", "K", "L", "M", "N", "P", "Q", "R", "U", "V", "W", "X", "Y", "Z"];

    /// <summary>The fractions of N/D (D monic and factored exactly); false when D has an approximate factor or too many unknowns.</summary>
    // Rozwiązuje układ dla licznika i rozłożonego mianownika; zwraca ułamki proste.
    public static bool TrySolve(UnivariatePolynomial numerator, ExactFactorization denominator, [NotNullWhen(true)] out ImmutableArray<FractionPart>? parts)
    {
        // Licznik musi być podany.
        ArgumentNullException.ThrowIfNull(numerator);
        // Mianownik musi być podany.
        ArgumentNullException.ThrowIfNull(denominator);
        // Na start brak wyniku.
        parts = null;
        // Budujemy postać ułamków i układ równań; gdy się nie da, kończymy.
        if (!TryBuild(numerator, denominator, out List<Piece>? pieces, out BigRational[][]? system))
        {
            // Nie da się ułożyć układu.
            return false;
        }

        // Rozwiązujemy układ eliminacją Gaussa.
        BigRational[] solution = Solve(system, out _);
        // Zamieniamy rozwiązanie na listę ułamków prostych.
        parts = [.. Parts(pieces, solution)];
        // Udało się.
        return true;
    }

    /// <summary>The solution „Rozkład metodą porównania współczynników” of F(s); false with a Polish message when it cannot be done.</summary>
    // Tłumaczy rozkład krok po kroku: postać, wspólny mianownik, równania, rozwiązanie, sprawdzenia.
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak rozwiązania.
        solution = null;
        // Przygotowanie: część całkowita i rozkład mianownika; błąd przekazujemy dalej.
        if (!InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out message))
        {
            // Przygotowanie się nie udało.
            return false;
        }

        // Bez części ułamkowej albo bez dokładnego rozkładu metoda nie działa.
        if (prepared.Numerator.IsZero || !TryBuild(prepared.Numerator, prepared.Denominator, out List<Piece>? pieces, out BigRational[][]? system))
        {
            // Komunikat: dlaczego porównanie współczynników tu nie działa.
            message = "Ta funkcja nie ma części ułamkowej z dokładnym rozkładem mianownika, więc porównanie współczynników nie ma zastosowania.";
            // Kończymy bez rozwiązania.
            return false;
        }

        // Mianownik w postaci rozwiniętej D(s).
        UnivariatePolynomial d = prepared.Denominator.Expand();
        // Stopień mianownika = liczba równań i niewiadomych.
        int n = d.Degree;
        // Kroki zaczynamy od kroków przygotowania.
        var steps = new List<SolutionStep>(prepared.Steps);
        // Wzór lewej strony: N(s)/D(s) w postaci iloczynowej.
        MathNode fraction = new MathNode.Fraction(Poly(prepared.Numerator), prepared.Denominator.ToMathNode(Symbol.S));
        // Krok 1: postać rozkładu z literami.
        steps.Add(Step(steps.Count + 1, "Postać rozkładu", "laplace.coefficients.form",
            "Każdy czynnik liniowy w potędze k daje k ułamków ze stałymi, trójmian bez pierwiastków wymiernych daje licznik postaci B·s + C.",
            MathNode.EquationOf(fraction, Sum(pieces.Select(piece => Letters(piece))))));
        // Krok 2: wspólny mianownik i równość liczników.
        steps.Add(Step(steps.Count + 1, "Wspólny mianownik", "laplace.coefficients.common",
            "Sprowadzamy prawą stronę do wspólnego mianownika D(s); liczniki muszą być równe dla każdego s.",
            MathNode.EquationOf(Poly(prepared.Numerator), Sum(pieces.Select(piece => LetterTimesCofactor(piece))))));
        // Lista równań do wypisania.
        var equations = new List<MathNode>();
        // Wszystkie niewiadome po kolei.
        string[] unknowns = [.. pieces.SelectMany(piece => piece.Letters)];
        // Jedno równanie na każdą potęgę s.
        for (int row = 0; row < n; row++)
        {
            // Równanie: kombinacja niewiadomych = współczynnik licznika.
            equations.Add(MathNode.EquationOf(Combination(system[row], unknowns), MathNode.FromNumber(system[row][^1])));
        }

        // Krok 3: porównanie współczynników.
        steps.Add(Step(steps.Count + 1, "Porównanie współczynników", "laplace.coefficients.compare",
            $"Porównujemy współczynniki przy s^{n - 1}, …, s⁰ po obu stronach: {n} równa{(n == 1 ? "nie" : n < 5 ? "nia" : "ń")} liniowych z {n} niewiadomymi.",
            [.. equations]));
        // Rozwiązanie układu i postać schodkowa do pokazania.
        BigRational[] values = Solve(system, out BigRational[][] echelon);
        // Równania po eliminacji.
        var reduced = new List<MathNode>();
        // Każdy wiersz postaci schodkowej.
        for (int row = 0; row < n; row++)
        {
            // Wiersz jako równanie.
            reduced.Add(MathNode.EquationOf(Combination(echelon[row], unknowns), MathNode.FromNumber(echelon[row][^1])));
        }

        // Krok 4: rozwiązanie układu i wartości liter.
        steps.Add(Step(steps.Count + 1, "Rozwiązanie układu", "laplace.coefficients.solve",
            "Eliminacja Gaussa: od kolejnych równań odejmujemy wielokrotności poprzednich, aż każde ma o jedną niewiadomą mniej; potem podstawiamy od ostatniego.",
            [.. reduced, .. unknowns.Select((u, i) => MathNode.EquationOf(new MathNode.Symbol(u), MathNode.FromNumber(values[i])))]));
        // Ułamki proste z wyliczonymi współczynnikami.
        ImmutableArray<FractionPart> parts = [.. Parts(pieces, values)];
        // Suma ułamków jako jedna funkcja wymierna.
        RationalFunction sum = parts.Aggregate(RationalFunction.Zero, (acc, part) => acc + part.ToRationalFunction());
        // Funkcja wyjściowa bez części całkowitej, do porównania.
        RationalFunction target = RationalFunction.FromPolynomial(prepared.Numerator.ToPolynomial(Symbol.S)) / RationalFunction.FromPolynomial(d.ToPolynomial(Symbol.S));
        // Krok z wynikiem: rozkład na ułamki.
        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(fraction, Sum(parts.Select(Display)))));
        // Drugie sprawdzenie: współczynniki z residuów.
        bool residues = AgreesWithResidues(prepared, parts);
        // Krok sprawdzenia: suma ułamków równa funkcji.
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "suma ułamków", "funkcją wyjściową", sum == target,
            "Dodajemy otrzymane ułamki i porównujemy z N(s)/D(s)."));
        // Krok sprawdzenia: zgodność z metodą residuów.
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "residua", "współczynnikami z metody residuów", residues,
            "Każdy współczynnik liczymy drugi raz z residuów (dla trójmianu: B = r₁ + r₂, C = −(r₁s₂ + r₂s₁))."));
        // Gdy któreś sprawdzenie nie przeszło, nie pokazujemy wyniku.
        if (sum != target || !residues)
        {
            // Komunikat o błędzie programu.
            message = "Sprawdzenie rozkładu nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            // Kończymy bez rozwiązania.
            return false;
        }

        // Gotowe rozwiązanie z tytułem, metodą, krokami i wynikiem.
        solution = new Solution("Rozkład na ułamki proste", "porównanie współczynników", steps,
            MathNode.EquationOf(fraction, Sum(parts.Select(Display))), verifiedBy: ["residua"]);
        // Udało się.
        return true;
    }

    /// <summary>
    /// Whether every coefficient agrees with the residues: for (s − p)ʲ the coefficient is the residue of (s − p)^(j−1)·N/D at p,
    /// for a quadratic with roots s₁, s₂ B = r₁ + r₂ and C = −(r₁s₂ + r₂s₁).
    /// </summary>
    // Sprawdza każdy ułamek drugą metodą: residua (dla trójmianu B = r₁ + r₂, C = −(r₁s₂ + r₂s₁)).
    public static bool AgreesWithResidues(PreparedInverse prepared, IReadOnlyList<FractionPart> parts)
    {
        // Przygotowanie musi być podane.
        ArgumentNullException.ThrowIfNull(prepared);
        // Ułamki muszą być podane.
        ArgumentNullException.ThrowIfNull(parts);
        // Sprawdzamy ułamki po kolei.
        foreach (FractionPart part in parts)
        {
            // Czynnik mianownika, do którego należy ułamek.
            ExactFactor factor = prepared.Denominator.Factors.First(f => f.Polynomial == part.Factor);
            // Iloczyn pozostałych czynników mianownika.
            UnivariatePolynomial others = prepared.Denominator.Factors.Where(other => !ReferenceEquals(other, factor))
                .Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, other) => acc * other.Polynomial.Pow(other.Power));
            // Czynnik liniowy: wzór na residuum z pochodną.
            if (factor.Polynomial.Degree == 1)
            {
                // A_j = 1/(n−j)!·dⁿ⁻ʲ/dsⁿ⁻ʲ[(s − p)ⁿF] at p.
                int k = factor.Power - part.Power;
                // Pochodna rzędu k z N/reszta w biegunie, podzielona przez k!.
                ExactComplex value = new UnivariateRational(prepared.Numerator, others).Derivative(k).Evaluate(factor.Roots[0]) * (BigRational.One / Factorial(k));
                // Porównujemy z licznikiem ułamka.
                if (value != (ExactComplex)part.Numerator.Evaluate(BigRational.Zero))
                {
                    // Niezgodność: sprawdzenie nie przeszło.
                    return false;
                }
            }
            // Trójmian w pierwszej potędze: residua w obu pierwiastkach zespolonych.
            else if (factor.Power == 1)
            {
                // Funkcja bez tego czynnika.
                var rest = new UnivariateRational(prepared.Numerator, others);
                // Pierwszy pierwiastek trójmianu.
                ExactComplex s1 = factor.Roots[0];
                // Drugi pierwiastek trójmianu.
                ExactComplex s2 = factor.Roots[1];
                // Residuum w pierwszym pierwiastku.
                ExactComplex r1 = rest.Evaluate(s1) / (s1 - s2);
                // Residuum w drugim pierwiastku.
                ExactComplex r2 = rest.Evaluate(s2) / (s2 - s1);
                // B: współczynnik przy s w liczniku (albo zero).
                BigRational b = part.Numerator.Degree == 1 ? part.Numerator.Coefficients[0] : BigRational.Zero;
                // C: wyraz wolny licznika (albo zero).
                BigRational c = part.Numerator.IsZero ? BigRational.Zero : part.Numerator.Coefficients[^1];
                // Porównujemy B i C z wzorami z residuów.
                if (r1 + r2 != (ExactComplex)b || -((r1 * s2) + (r2 * s1)) != (ExactComplex)c)
                {
                    // Niezgodność: sprawdzenie nie przeszło.
                    return false;
                }
            }
        }

        // Wszystkie ułamki zgodne.
        return true;
    }

    // Jeden ułamek w budowie: czynnik, potęga, litery licznika i dopełnienie do D(s).
    private sealed record Piece(UnivariatePolynomial Factor, int Power, string[] Letters, UnivariatePolynomial Cofactor);

    // Buduje listę ułamków i macierz układu (ostatnia kolumna to licznik).
    private static bool TryBuild(UnivariatePolynomial numerator, ExactFactorization denominator, [NotNullWhen(true)] out List<Piece>? pieces, [NotNullWhen(true)] out BigRational[][]? system)
    {
        // Na start brak ułamków.
        pieces = null;
        // Na start brak układu.
        system = null;
        // Potrzebny dokładny rozkład i niezerowy licznik.
        if (!denominator.IsExact || numerator.IsZero)
        {
            // Nie da się ułożyć układu.
            return false;
        }

        // Mianownik rozwinięty.
        UnivariatePolynomial d = denominator.Expand();
        // Liczba niewiadomych.
        int n = d.Degree;
        // Za dużo niewiadomych na dostępne litery.
        if (n > Alphabet.Length)
        {
            // Rezygnujemy.
            return false;
        }

        // Lista ułamków.
        var list = new List<Piece>();
        // Indeks następnej wolnej litery.
        int letter = 0;
        // Dla każdego czynnika mianownika.
        foreach (ExactFactor factor in denominator.Factors)
        {
            // Rational roots stay linear; irrational and complex pairs are kept as the rational quadratic.
            for (int power = 1; power <= factor.Power; power++)
            {
                // Dopełnienie: D(s) podzielone przez czynnik w tej potędze.
                UnivariatePolynomial cofactor = d.DivideWithRemainder(factor.Polynomial.Pow(power), out _);
                // Czynnik liniowy ma jedną literę, trójmian dwie (licznik As + B).
                string[] letters = factor.Polynomial.Degree == 1 ? [Alphabet[letter++]] : [Alphabet[letter++], Alphabet[letter++]];
                // Dodajemy ułamek do listy.
                list.Add(new Piece(factor.Polynomial, power, letters, cofactor));
            }
        }

        // Column j: the coefficients of the polynomial multiplying the j-th unknown (cofactor, or s·cofactor for B in B·s + C).
        var columns = new List<UnivariatePolynomial>();
        // Każdy ułamek daje jedną albo dwie kolumny.
        foreach (Piece piece in list)
        {
            // Trójmian: najpierw kolumna dla A (s razy dopełnienie).
            if (piece.Letters.Length == 2)
            {
                // Kolumna s·dopełnienie.
                columns.Add(piece.Cofactor * UnivariatePolynomial.FromCoefficients([BigRational.One, BigRational.Zero]));
            }

            // Kolumna samego dopełnienia.
            columns.Add(piece.Cofactor);
        }

        // Macierz n wierszy.
        var rows = new BigRational[n][];
        // Wiersz dla każdej potęgi s.
        for (int row = 0; row < n; row++)
        {
            // Potęga s dla tego wiersza (od najwyższej).
            int power = n - 1 - row;
            // Współczynniki kolumn przy tej potędze i na końcu współczynnik licznika.
            rows[row] = [.. columns.Select(column => CoefficientAt(column, power)), CoefficientAt(numerator, power)];
        }

        // Zwracamy ułamki.
        pieces = list;
        // Zwracamy układ.
        system = rows;
        // Udało się.
        return true;
    }

    // Współczynnik wielomianu przy danej potędze s (zero, gdy go nie ma).
    private static BigRational CoefficientAt(UnivariatePolynomial polynomial, int power)
    {
        // Indeks w tablicy współczynników (od najwyższej potęgi).
        int index = polynomial.Degree - power;
        // Odczyt z tablicy albo zero poza zakresem.
        return index >= 0 && index < polynomial.Coefficients.Length ? polynomial.Coefficients[index] : BigRational.Zero;
    }

    // Gaussian elimination with back substitution; echelon is the triangular system (each row starts with 1).
    private static BigRational[] Solve(BigRational[][] system, out BigRational[][] echelon)
    {
        // Liczba równań.
        int n = system.Length;
        // Kopia macierzy, żeby nie zmieniać wejścia.
        BigRational[][] m = [.. system.Select(row => row.ToArray())];
        // Eliminacja kolumna po kolumnie.
        for (int col = 0; col < n; col++)
        {
            // Pierwszy wiersz z niezerowym elementem w tej kolumnie.
            int pivot = Enumerable.Range(col, n - col).First(r => !m[r][col].IsZero);
            // Zamiana wierszy.
            (m[col], m[pivot]) = (m[pivot], m[col]);
            // Element główny.
            BigRational lead = m[col][col];
            // Dzielimy wiersz, żeby element główny był równy 1.
            m[col] = [.. m[col].Select(x => x / lead)];
            // Zerujemy kolumnę w wierszach poniżej.
            for (int r = col + 1; r < n; r++)
            {
                // Mnożnik dla tego wiersza.
                BigRational factor = m[r][col];
                // Tylko gdy jest co zerować.
                if (!factor.IsZero)
                {
                    // Od wiersza odejmujemy wielokrotność wiersza głównego.
                    m[r] = [.. m[r].Select((x, i) => x - (factor * m[col][i]))];
                }
            }
        }

        // Kopia postaci schodkowej do pokazania.
        echelon = [.. m.Select(row => row.ToArray())];
        // Wartości niewiadomych.
        var x = new BigRational[n];
        // Podstawianie wstecz od ostatniego wiersza.
        for (int r = n - 1; r >= 0; r--)
        {
            // Prawa strona wiersza.
            BigRational value = m[r][n];
            // Odejmujemy znane już niewiadome.
            for (int c = r + 1; c < n; c++)
            {
                // Odejmujemy składnik z wyliczoną niewiadomą.
                value -= m[r][c] * x[c];
            }

            // Wartość niewiadomej.
            x[r] = value;
        }

        // Zwracamy rozwiązanie.
        return x;
    }

    // Zamienia wartości niewiadomych na ułamki proste.
    private static IEnumerable<FractionPart> Parts(List<Piece> pieces, BigRational[] values)
    {
        // Indeks następnej wartości.
        int i = 0;
        // Dla każdego ułamka.
        foreach (Piece piece in pieces)
        {
            // Licznik: stała albo As + B.
            UnivariatePolynomial numerator = piece.Letters.Length == 1
                ? UnivariatePolynomial.FromCoefficients([values[i++]])
                : UnivariatePolynomial.FromCoefficients([values[i++], values[i++]]);
            // Zwracamy ułamek z wyliczonym licznikiem.
            yield return new FractionPart(piece.Factor, piece.Power, piece.Letters, numerator);
        }
    }

    // Kombinacja liniowa niewiadomych z wiersza jako wzór.
    private static MathNode Combination(BigRational[] row, string[] unknowns)
    {
        // Składniki sumy.
        var terms = new List<MathNode.SumTerm>();
        // Dla każdej niewiadomej.
        for (int i = 0; i < unknowns.Length; i++)
        {
            // Pomijamy zerowe współczynniki.
            if (row[i].IsZero)
            {
                // Dalej.
                continue;
            }

            // Symbol niewiadomej.
            MathNode letter = new MathNode.Symbol(unknowns[i]);
            // Moduł współczynnika.
            BigRational magnitude = row[i].Abs();
            // Składnik ze znakiem; współczynnik 1 pomijamy.
            terms.Add(new MathNode.SumTerm(row[i].Sign < 0, magnitude == BigRational.One ? letter : MathNode.ProductOf(new MathNode.Number(magnitude), letter)));
        }

        // Brak składników to zero; jeden dodatni bez sumy; inaczej suma.
        return terms.Count == 0 ? new MathNode.Number(BigRational.Zero)
            : terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    // Ułamek z literami: A/(czynnik)ᵏ albo (As + B)/(czynnik)ᵏ.
    private static MathNode Letters(Piece piece)
    {
        // Licznik: litera albo As + B.
        MathNode top = piece.Letters.Length == 1 ? new MathNode.Symbol(piece.Letters[0])
            : MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol(piece.Letters[0]), new MathNode.Symbol("s"))), MathNode.Plus(new MathNode.Symbol(piece.Letters[1])));
        // Ułamek z czynnikiem w potędze.
        return new MathNode.Fraction(top, Power(piece.Factor, piece.Power));
    }

    // Litera razy dopełnienie (prawa strona po sprowadzeniu do wspólnego mianownika).
    private static MathNode LetterTimesCofactor(Piece piece)
    {
        // Licznik: litera albo (As + B) w nawiasie.
        MathNode top = piece.Letters.Length == 1 ? new MathNode.Symbol(piece.Letters[0])
            : new MathNode.Group(MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol(piece.Letters[0]), new MathNode.Symbol("s"))), MathNode.Plus(new MathNode.Symbol(piece.Letters[1]))));
        // Gdy dopełnienie jest stałą, zostaje sam licznik.
        return piece.Cofactor.Degree == 0 ? top : MathNode.ProductOf(top, new MathNode.Group(Poly(piece.Cofactor)));
    }

    // Ułamek prosty z liczbami do wyświetlenia.
    private static MathNode Display(FractionPart part) => new MathNode.Fraction(Poly(part.Numerator), Power(part.Factor, part.Power));

    // Czynnik w potędze, z nawiasem gdy trzeba.
    private static MathNode Power(UnivariatePolynomial factor, int power)
    {
        // Wzór czynnika.
        MathNode inner = Poly(factor);
        // Samo s nie potrzebuje nawiasu.
        bool bare = factor.Degree == 1 && factor.Coefficients[1].IsZero;
        // Pierwsza potęga bez wykładnika.
        return power == 1 ? inner : new MathNode.Power(bare ? inner : new MathNode.Group(inner), new MathNode.Number(power));
    }

    // Suma wzorów (jeden wzór bez sumy).
    private static MathNode Sum(IEnumerable<MathNode> nodes)
    {
        // Lista wzorów.
        MathNode[] list = [.. nodes];
        // Jeden wzór albo suma.
        return list.Length == 1 ? list[0] : MathNode.SumOf([.. list.Select(MathNode.Plus)]);
    }

    // Wielomian jako wzór.
    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    // Silnia n jako liczba wymierna.
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(System.Numerics.BigInteger.One, (acc, i) => acc * i));

    // Krok rozwiązania z tytułem, regułą, opisem i wzorami.
    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
