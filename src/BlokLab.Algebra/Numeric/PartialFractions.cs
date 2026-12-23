// Biblioteki: kolekcje niezmienne i wyświetlanie wzorów.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A rational function in one variable as a sum of a polynomial (the whole part) and partial fractions over the rationals:
/// <c>A/(s − p)^k</c> for a rational pole and <c>(As + B)/(s² + as + b)^k</c> for a pair of complex poles.
/// The result is exact; a factor without rational roots of degree above two stays one term with a numerator of lower degree.
/// </summary>
// Rozkład funkcji wymiernej na część całkowitą i ułamki proste (dokładnie, na ułamkach).
public sealed class PartialFractions
{
    // Prywatny konstruktor: obiekt tworzy tylko metoda Of.
    private PartialFractions(Symbol variable, UnivariatePolynomial whole, ImmutableArray<PartialFractionTerm> terms)
    {
        // Zapamiętujemy zmienną.
        Variable = variable;
        // Zapamiętujemy część całkowitą.
        WholePart = whole;
        // Zapamiętujemy ułamki.
        Terms = terms;
    }

    /// <summary>The variable of the function.</summary>
    // Zmienna funkcji.
    public Symbol Variable { get; }

    /// <summary>The whole part (the quotient of the division of the numerator by the denominator); zero when the function is proper.</summary>
    // Część całkowita (zero dla funkcji właściwej).
    public UnivariatePolynomial WholePart { get; }

    /// <summary>The fractions: by factor as in <see cref="FactoredPolynomial"/> (larger real pole first), then by growing power.</summary>
    // Ułamki proste w stałej kolejności.
    public ImmutableArray<PartialFractionTerm> Terms { get; }

    /// <summary>Decomposes <paramref name="function"/>.</summary>
    /// <param name="function">A rational function whose only symbol is <paramref name="variable"/>.</param>
    /// <param name="variable">The variable, usually <c>s</c>.</param>
    /// <exception cref="ArgumentException">The function contains another symbol.</exception>
    // Rozkłada funkcję na ułamki proste.
    public static PartialFractions Of(RationalFunction function, Symbol variable)
    {
        // Funkcja nie może być null.
        ArgumentNullException.ThrowIfNull(function);
        // Zmienna nie może być null.
        ArgumentNullException.ThrowIfNull(variable);
        // Licznik jako wielomian jednej zmiennej.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(function.Numerator, variable);
        // Mianownik jako wielomian jednej zmiennej.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, variable);
        // Dzielenie z resztą: część całkowita i reszta.
        UnivariatePolynomial whole = numerator.DivideWithRemainder(denominator, out UnivariatePolynomial rest);
        // Reszta zero…
        if (rest.IsZero)
        {
            // …same części całkowitej.
            return new PartialFractions(variable, whole, []);
        }

        // Unknowns: the coefficients of the numerator of every fraction. Their sum over the common denominator is the rest.
        // Mianownik rozłożony na czynniki.
        FactoredPolynomial factored = FactoredPolynomial.Of(denominator);
        // Miejsca na ułamki: czynnik, potęga i reszta mianownika (kofaktor).
        List<(PolynomialFactor Factor, int Power, UnivariatePolynomial Cofactor)> slots = [];
        // Dla każdego czynnika…
        foreach (PolynomialFactor factor in factored.Factors)
        {
            // …dla każdej potęgi od 1 do krotności…
            for (int power = 1; power <= factor.Power; power++)
            {
                // …dzielimy mianownik przez czynnik w tej potędze…
                UnivariatePolynomial cofactor = denominator.DivideWithRemainder(factor.Polynomial.Pow(power), out UnivariatePolynomial none);
                // …reszta musi być zero…
                if (!none.IsZero)
                {
                    // …inaczej to błąd programu.
                    throw new InvalidOperationException("The factor does not divide the denominator.");
                }

                // Zapamiętujemy miejsce na ułamek.
                slots.Add((factor, power, cofactor));
            }
        }

        // Liczba niewiadomych = stopień mianownika.
        int size = denominator.Degree;
        // Macierz układu równań [A | b].
        BigRational[,] matrix = new BigRational[size, size + 1];
        // Numer bieżącej kolumny.
        int column = 0;
        // Niewiadome: numer miejsca i numer współczynnika.
        List<(int Slot, int Index)> unknowns = [];
        // Dla każdego miejsca…
        for (int slot = 0; slot < slots.Count; slot++)
        {
            // …stopień czynnika = liczba współczynników licznika…
            int degree = slots[slot].Factor.Polynomial.Degree;
            // …dla każdego współczynnika…
            for (int j = 0; j < degree; j++)
            {
                // s^j · cofactor contributes to the coefficient of s^k in row k.
                // Kofaktor przesunięty o s^j.
                UnivariatePolynomial shifted = UnivariatePolynomial.FromCoefficients([BigRational.One, .. Enumerable.Repeat(BigRational.Zero, j)]) * slots[slot].Cofactor;
                // Jego współczynniki wpisujemy do kolumny.
                for (int k = 0; k <= shifted.Degree; k++)
                {
                    // Współczynnik przy s^k idzie do wiersza k.
                    matrix[k, column] = shifted.Coefficients[shifted.Degree - k];
                }

                // Zapamiętujemy niewiadomą.
                unknowns.Add((slot, j));
                // Następna kolumna.
                column++;
            }
        }

        // Prawa strona: współczynniki reszty.
        for (int k = 0; k <= rest.Degree; k++)
        {
            // Wpisujemy do ostatniej kolumny.
            matrix[k, size] = rest.Coefficients[rest.Degree - k];
        }

        // Rozwiązujemy układ.
        BigRational[] solution = Solve(matrix, size);
        // Budowniczy listy ułamków.
        ImmutableArray<PartialFractionTerm>.Builder terms = ImmutableArray.CreateBuilder<PartialFractionTerm>();
        // Pozycja w rozwiązaniu.
        int next = 0;
        // Dla każdego miejsca…
        for (int slot = 0; slot < slots.Count; slot++)
        {
            // …stopień czynnika…
            int degree = slots[slot].Factor.Polynomial.Degree;
            // Coefficients are collected from s^0 upwards; FromCoefficients wants the highest first.
            // …licznik z kolejnych niewiadomych…
            UnivariatePolynomial top = UnivariatePolynomial.FromCoefficients(solution.Skip(next).Take(degree).Reverse());
            // …przesuwamy pozycję…
            next += degree;
            // …ułamek z zerowym licznikiem pomijamy…
            if (!top.IsZero)
            {
                // …inne dodajemy.
                terms.Add(new PartialFractionTerm(top, slots[slot].Factor.Polynomial, slots[slot].Power));
            }
        }

        // Wynik rozkładu.
        return new PartialFractions(variable, whole, terms.ToImmutable());
    }

    /// <summary>Adds everything up again; equal to the original function.</summary>
    // Dodaje wszystko z powrotem (sprawdzenie: wynik równy funkcji).
    public RationalFunction ToRationalFunction()
    {
        // Zaczynamy od części całkowitej.
        RationalFunction sum = RationalFunction.FromPolynomial(WholePart.ToPolynomial(Variable));
        // Dodajemy każdy ułamek.
        foreach (PartialFractionTerm term in Terms)
        {
            // licznik / podstawa^potęga.
            sum += new RationalFunction(term.Numerator.ToPolynomial(Variable), term.Base.Pow(term.Power).ToPolynomial(Variable));
        }

        // Suma.
        return sum;
    }

    /// <summary>The sum as a display tree: <c>1/s − 1/(s + 1)</c>, with the whole part first.</summary>
    // Suma jako drzewo wzoru, część całkowita pierwsza.
    public MathNode ToMathNode()
    {
        // Lista składników.
        List<MathNode.SumTerm> parts = [];
        // Część całkowita niezerowa…
        if (!WholePart.IsZero)
        {
            // …jej wzór…
            MathNode whole = DisplayBuilder.FromPolynomial(WholePart.ToPolynomial(Variable));
            // …dodajemy jako pierwszy składnik.
            parts.Add(MathNode.Plus(whole));
        }

        // Dla każdego ułamka…
        foreach (PartialFractionTerm term in Terms)
        {
            // …czy licznik zaczyna się od minusa…
            bool negative = term.Numerator.LeadingCoefficient.Sign < 0;
            // …licznik bez minusa…
            UnivariatePolynomial numerator = negative ? term.Numerator * new BigRational(-1) : term.Numerator;
            // …wzór licznika…
            MathNode top = DisplayBuilder.FromPolynomial(numerator.ToPolynomial(Variable));
            // …wzór podstawy…
            MathNode inner = DisplayBuilder.FromPolynomial(term.Base.ToPolynomial(Variable));
            // …czy podstawa to samo s…
            bool bare = term.Base.Degree == 1 && term.Base.Coefficients[1].IsZero && term.Base.Coefficients[0] == BigRational.One;
            // …mianownik bez nawiasu albo w nawiasie…
            MathNode bottom = bare ? inner : new MathNode.Group(inner);
            // …potęga większa od 1…
            if (term.Power > 1)
            {
                // …dopisujemy potęgę.
                bottom = new MathNode.Power(bottom, new MathNode.Number(term.Power));
            }

            // Dodajemy ułamek ze znakiem.
            parts.Add(new MathNode.SumTerm(negative, new MathNode.Fraction(top, bottom)));
        }

        // Brak składników to 0, inaczej suma.
        return parts.Count == 0 ? new MathNode.Number(BigRational.Zero) : MathNode.SumOf(parts);
    }

    // Gauss–Jordan elimination on [A | b] with exact fractions; the matrix of a partial fraction system is never singular.
    // Eliminacja Gaussa–Jordana na [A | b] na ułamkach dokładnych.
    private static BigRational[] Solve(BigRational[,] matrix, int size)
    {
        // Dla każdej kolumny (element główny)…
        for (int pivot = 0; pivot < size; pivot++)
        {
            // …szukamy wiersza z niezerowym elementem…
            int row = pivot;
            // …pomijamy wiersze z zerem…
            while (row < size && matrix[row, pivot].IsZero)
            {
                // …następny wiersz.
                row++;
            }

            // Brak takiego wiersza…
            if (row == size)
            {
                // …układ osobliwy (błąd programu).
                throw new InvalidOperationException("The partial fraction system is singular.");
            }

            // Wiersz inny niż bieżący…
            if (row != pivot)
            {
                // …zamieniamy wiersze…
                for (int c = 0; c <= size; c++)
                {
                    // …element po elemencie.
                    (matrix[pivot, c], matrix[row, c]) = (matrix[row, c], matrix[pivot, c]);
                }
            }

            // Element główny.
            BigRational divisor = matrix[pivot, pivot];
            // Dzielimy wiersz przez niego…
            for (int c = pivot; c <= size; c++)
            {
                // …tak, żeby był równy 1.
                matrix[pivot, c] /= divisor;
            }

            // Dla każdego innego wiersza…
            for (int other = 0; other < size; other++)
            {
                // …ten sam albo z zerem w kolumnie…
                if (other == pivot || matrix[other, pivot].IsZero)
                {
                    // …pomijamy.
                    continue;
                }

                // Mnożnik.
                BigRational factor = matrix[other, pivot];
                // Odejmujemy wiersz główny razy mnożnik…
                for (int c = pivot; c <= size; c++)
                {
                    // …zerując kolumnę.
                    matrix[other, c] -= factor * matrix[pivot, c];
                }
            }
        }

        // Rozwiązanie: ostatnia kolumna.
        return [.. Enumerable.Range(0, size).Select(i => matrix[i, size])];
    }
}
