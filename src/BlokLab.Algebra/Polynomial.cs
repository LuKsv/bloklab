// Biblioteki: kolekcje niezmienne, atrybuty analizy null, duże liczby całkowite i StringBuilder.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// Immutable sparse polynomial in any number of symbols with exact rational coefficients.
/// Terms are sorted by <see cref="Monomial"/> order (ascending), every monomial occurs once
/// and no coefficient is zero, so equal polynomials have equal term lists.
/// </summary>
// Wielomian wielu zmiennych o dokładnych współczynnikach (np. 1 + G1·H1 − 2G2); klasa niezmienna.
public sealed class Polynomial : IEquatable<Polynomial>
{
    // Wyrazy: pary (jednomian, współczynnik), posortowane, bez zerowych współczynników.
    private readonly ImmutableArray<(Monomial Monomial, BigRational Coefficient)> _terms;
    // Skrót (hash) liczony raz w konstruktorze.
    private readonly int _hashCode;

    // Trusted: sorted by monomial order, distinct monomials, non-zero coefficients.
    // Prywatny konstruktor dla listy wyrazów już uporządkowanej (tworzą go tylko metody tej klasy).
    private Polynomial(ImmutableArray<(Monomial Monomial, BigRational Coefficient)> terms)
    {
        // Zapisujemy wyrazy.
        _terms = terms;
        // Obiekt do liczenia skrótu.
        var hash = new HashCode();
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in terms)
        {
            // Jednomian wchodzi do skrótu.
            hash.Add(monomial);
            // Współczynnik też.
            hash.Add(coefficient);
        }

        // Zapisujemy gotowy skrót.
        _hashCode = hash.ToHashCode();
    }

    /// <summary>The zero polynomial (no terms).</summary>
    // Wielomian zerowy: brak wyrazów.
    public static Polynomial Zero { get; } = new([]);

    /// <summary>The constant 1.</summary>
    // Wielomian stały 1.
    public static Polynomial One { get; } = Constant(BigRational.One);

    /// <summary>Terms sorted by monomial order (constant first); coefficients are never zero.</summary>
    // Wyrazy tylko do odczytu, od wyrazu wolnego w górę.
    public IReadOnlyList<(Monomial Monomial, BigRational Coefficient)> Terms => _terms;

    /// <summary>True for the zero polynomial.</summary>
    // Zero, gdy nie ma wyrazów.
    public bool IsZero => _terms.IsEmpty;

    /// <summary>True when no symbol occurs (zero included).</summary>
    // Stała, gdy nie ma wyrazów albo jest jeden wyraz bez symboli.
    public bool IsConstant => _terms.IsEmpty || (_terms.Length == 1 && _terms[0].Monomial.IsOne);

    /// <summary>All symbols that occur, sorted by <see cref="SymbolOrder"/>.</summary>
    // Lista wszystkich symboli z wyrazów, bez powtórzeń, w ustalonej kolejności.
    public IReadOnlyList<Symbol> Variables =>
        [.. _terms.SelectMany(t => t.Monomial.Factors.Select(f => f.Symbol)).Distinct().Order(SymbolOrder.Comparer)];

    /// <summary>The constant <paramref name="value"/> (zero gives <see cref="Zero"/>).</summary>
    // Wielomian stały o danej wartości (stała 0 daje wielomian zerowy).
    public static Polynomial Constant(BigRational value) =>
        value.IsZero ? Zero : new Polynomial([(Monomial.One, value)]);

    /// <summary>The polynomial consisting of the single symbol <paramref name="symbol"/>.</summary>
    // Wielomian złożony z jednego symbolu, np. G1.
    public static Polynomial Of(Symbol symbol) => new([(Monomial.Of(symbol), BigRational.One)]);

    /// <summary>Sum of the given terms; equal monomials are combined and zero coefficients dropped.</summary>
    // Tworzy wielomian z listy wyrazów; takie same jednomiany się sumują.
    public static Polynomial FromTerms(IEnumerable<(Monomial Monomial, BigRational Coefficient)> terms)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(terms);
        // Słownik posortowany: jednomian → suma współczynników.
        var sums = new SortedDictionary<Monomial, BigRational>();
        // Przechodzimy po podanych wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in terms)
        {
            // Jednomian nie może być null.
            ArgumentNullException.ThrowIfNull(monomial, nameof(terms));
            // Dodajemy współczynnik do sumy dla tego jednomianu.
            sums[monomial] = sums.GetValueOrDefault(monomial) + coefficient;
        }

        // Tworzymy wielomian z wyrazów o niezerowej sumie.
        return new Polynomial([.. sums.Where(t => !t.Value.IsZero).Select(t => (t.Key, t.Value))]);
    }

    /// <summary>Negation.</summary>
    // Wielomian przeciwny (minus przed wielomianem).
    public static Polynomial operator -(Polynomial value)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(value);
        // Zmieniamy znak każdego współczynnika.
        return new Polynomial([.. value._terms.Select(t => (t.Monomial, -t.Coefficient))]);
    }

    /// <summary>Exact sum.</summary>
    // Dodawanie wielomianów (wspólna metoda Combine).
    public static Polynomial operator +(Polynomial left, Polynomial right) => Combine(left, right, negateRight: false);

    /// <summary>Exact difference.</summary>
    // Odejmowanie: Combine z odwróconym znakiem prawego wielomianu.
    public static Polynomial operator -(Polynomial left, Polynomial right) => Combine(left, right, negateRight: true);

    /// <summary>Exact product.</summary>
    // Mnożenie wielomianów: każdy wyraz z każdym.
    public static Polynomial operator *(Polynomial left, Polynomial right)
    {
        // Lewy czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Mnożenie przez zero daje zero.
        if (left.IsZero || right.IsZero)
        {
            // Zwracamy zero.
            return Zero;
        }

        // Lewy czynnik jest stałą…
        if (left._terms.Length == 1 && left._terms[0].Monomial.IsOne)
        {
            // …więc mnożymy prawy przez liczbę (szybciej).
            return left._terms[0].Coefficient * right;
        }

        // Prawy czynnik jest stałą…
        if (right._terms.Length == 1 && right._terms[0].Monomial.IsOne)
        {
            // …więc mnożymy lewy przez liczbę.
            return left * right._terms[0].Coefficient;
        }

        // Słownik: jednomian iloczynu → suma współczynników.
        var sums = new Dictionary<Monomial, BigRational>(left._terms.Length * right._terms.Length);
        // Każdy wyraz lewego wielomianu…
        foreach ((Monomial leftMonomial, BigRational leftCoefficient) in left._terms)
        {
            // …mnożymy przez każdy wyraz prawego.
            foreach ((Monomial rightMonomial, BigRational rightCoefficient) in right._terms)
            {
                // Iloczyn jednomianów.
                Monomial monomial = leftMonomial * rightMonomial;
                // Dodajemy iloczyn współczynników do już zebranej sumy dla tego jednomianu.
                sums[monomial] = sums.GetValueOrDefault(monomial) + (leftCoefficient * rightCoefficient);
            }
        }

        // Sorting by monomial order makes the result independent of the dictionary's order.
        // Wynik: niezerowe wyrazy posortowane po jednomianach, więc nie zależy od kolejności słownika.
        return new Polynomial([.. sums.Where(t => !t.Value.IsZero).Select(t => (t.Key, t.Value)).OrderBy(t => t.Key)]);
    }

    /// <summary>Adds a constant.</summary>
    // Wielomian plus liczba.
    public static Polynomial operator +(Polynomial left, BigRational right) => left + Constant(right);

    /// <summary>Adds a constant.</summary>
    // Liczba plus wielomian.
    public static Polynomial operator +(BigRational left, Polynomial right) => Constant(left) + right;

    /// <summary>Subtracts a constant.</summary>
    // Wielomian minus liczba.
    public static Polynomial operator -(Polynomial left, BigRational right) => left - Constant(right);

    /// <summary>Subtracts from a constant.</summary>
    // Liczba minus wielomian.
    public static Polynomial operator -(BigRational left, Polynomial right) => Constant(left) - right;

    /// <summary>Multiplies every coefficient by a constant.</summary>
    // Wielomian razy liczba.
    public static Polynomial operator *(Polynomial left, BigRational right)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Mnożenie przez 0 daje zero.
        if (right.IsZero)
        {
            // Zwracamy zero.
            return Zero;
        }

        // Mnożenie przez 1 nic nie zmienia, inaczej mnożymy każdy współczynnik.
        return right == BigRational.One ? left : new Polynomial([.. left._terms.Select(t => (t.Monomial, t.Coefficient * right))]);
    }

    /// <summary>Multiplies every coefficient by a constant.</summary>
    // Liczba razy wielomian (mnożenie jest przemienne).
    public static Polynomial operator *(BigRational left, Polynomial right) => right * left;

    /// <summary>this^<paramref name="exponent"/> by repeated squaring; p^0 = 1 (also 0^0).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The exponent is negative.</exception>
    // Potęga wielomianu (szybkie potęgowanie przez podnoszenie do kwadratu).
    public Polynomial Pow(int exponent)
    {
        // Wykładnik nie może być ujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        // Wynik zaczyna od 1.
        Polynomial result = One;
        // Bieżąca potęga: p, p², p⁴, …
        Polynomial power = this;
        // Dopóki zostały bity wykładnika.
        while (exponent > 0)
        {
            // Najniższy bit równy 1…
            if ((exponent & 1) == 1)
            {
                // …mnożymy wynik przez bieżącą potęgę.
                result *= power;
            }

            // Przesuwamy wykładnik o bit w prawo (dzielenie przez 2).
            exponent >>= 1;
            // Jeśli coś jeszcze zostało…
            if (exponent > 0)
            {
                // …podnosimy potęgę do kwadratu.
                power *= power;
            }
        }

        // Zwracamy potęgę.
        return result;
    }

    /// <summary>Highest exponent of <paramref name="symbol"/> (0 when it does not occur); -1 for <see cref="Zero"/>.</summary>
    // Najwyższy wykładnik danego symbolu (−1 dla wielomianu zerowego).
    public int Degree(Symbol symbol)
    {
        // Symbol nie może być null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Zero daje −1, inaczej największy wykładnik symbolu po wszystkich wyrazach.
        return IsZero ? -1 : _terms.Max(t => t.Monomial.DegreeOf(symbol));
    }

    /// <summary>
    /// Coefficients as polynomials in the other symbols, from the highest power of <paramref name="symbol"/> down to
    /// the power 0: <c>p = Σ c[i]·symbol^(n−i)</c> with <c>n = Degree(symbol)</c>. Empty for <see cref="Zero"/>;
    /// the first coefficient is never zero.
    /// </summary>
    // Współczynniki przy kolejnych potęgach symbolu, od najwyższej do zerowej (same mogą być wielomianami innych symboli).
    public IReadOnlyList<Polynomial> CoefficientsIn(Symbol symbol)
    {
        // Stopień względem tego symbolu.
        int degree = Degree(symbol);
        // Wielomian zerowy nie ma współczynników.
        if (degree < 0)
        {
            // Zwracamy pustą listę.
            return [];
        }

        // Tablica list wyrazów: jedna na każdą potęgę.
        var parts = new List<(Monomial, BigRational)>[degree + 1];
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            // Wykładnik symbolu w tym wyrazie.
            int exponent = monomial.DegreeOf(symbol);
            // Reszta jednomianu bez tego symbolu.
            Monomial rest = exponent == 0 ? monomial : Monomial.FromFactors(monomial.Factors.Where(f => f.Symbol != symbol));
            // Dopisujemy wyraz do listy jego potęgi (tworząc listę, gdy jej nie było).
            (parts[degree - exponent] ??= []).Add((rest, coefficient));
        }

        // Z każdej listy budujemy wielomian (brak listy = zero).
        return [.. parts.Select(p => p is null ? Zero : FromTerms(p))];
    }

    /// <summary>The coefficient of the highest power of <paramref name="symbol"/>; <see cref="Zero"/> for zero.</summary>
    // Współczynnik przy najwyższej potędze symbolu.
    public Polynomial LeadingCoefficient(Symbol symbol)
    {
        // Stopień względem symbolu.
        int degree = Degree(symbol);
        // Zero dla wielomianu zerowego, inaczej współczynnik przy potędze o tym stopniu.
        return degree < 0 ? Zero : CoefficientOf(symbol, degree);
    }

    // The coefficient of symbol^exponent (a polynomial in the other symbols), without building the others.
    // Współczynnik przy symbol^wykładnik bez budowania pozostałych.
    private Polynomial CoefficientOf(Symbol symbol, int exponent)
    {
        // Budowniczy wyrazów wyniku.
        var terms = ImmutableArray.CreateBuilder<(Monomial, BigRational)>();
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            // Wyraz ma symbol dokładnie w tej potędze.
            if (monomial.DegreeOf(symbol) == exponent)
            {
                // Dopisujemy jednomian bez tego symbolu i jego współczynnik.
                terms.Add((exponent == 0 ? monomial : Monomial.FromFactors(monomial.Factors.Where(f => f.Symbol != symbol)), coefficient));
            }
        }

        // Removing the same power of one symbol keeps distinct monomials distinct, but not their order.
        // Dla potęgi 0 kolejność się nie zmienia; inaczej sortujemy przez FromTerms.
        return exponent == 0 ? new Polynomial(terms.ToImmutable()) : FromTerms(terms);
    }

    /// <summary><c>Σ c[i]·symbol^(n−i)</c> with <c>n = coefficients.Count − 1</c> (highest power first).</summary>
    // Buduje wielomian Σ c[i]·symbol^(n−i) z listy współczynników (od najwyższej potęgi).
    public static Polynomial FromCoefficients(Symbol symbol, IReadOnlyList<Polynomial> coefficients)
    {
        // Symbol nie może być null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(coefficients);
        // Wynik zaczyna od zera.
        Polynomial result = Zero;
        // Stopień to liczba współczynników minus 1.
        int degree = coefficients.Count - 1;
        // Przechodzimy po współczynnikach.
        for (int i = 0; i <= degree; i++)
        {
            // Żaden współczynnik nie może być null.
            ArgumentNullException.ThrowIfNull(coefficients[i], nameof(coefficients));
            // Zerowe współczynniki pomijamy.
            if (!coefficients[i].IsZero)
            {
                // Dodajemy c[i]·symbol^(n−i).
                result += coefficients[i] * new Polynomial([(Monomial.Of(symbol, degree - i), BigRational.One)]);
            }
        }

        // Zwracamy wielomian.
        return result;
    }

    /// <summary>
    /// The symbol with the highest degree; on a tie the first one in <see cref="SymbolOrder"/>.
    /// Null for constants. Used as the main variable of recursive algorithms (division, GCD).
    /// </summary>
    // Główna zmienna: symbol o najwyższym stopniu (przy remisie pierwszy w kolejności); używana w dzieleniu i NWD.
    public Symbol? MainVariable
    {
        // Właściwość liczona przy każdym odczycie.
        get
        {
            // Najlepszy dotąd symbol.
            Symbol? best = null;
            // Jego stopień.
            int bestDegree = 0;
            // Przechodzimy po symbolach.
            foreach (Symbol symbol in Variables)
            {
                // Stopień tego symbolu.
                int degree = Degree(symbol);
                // Wyższy stopień wygrywa (remis zostawia wcześniejszy).
                if (degree > bestDegree)
                {
                    // Zapamiętujemy symbol.
                    best = symbol;
                    // I jego stopień.
                    bestDegree = degree;
                }
            }

            // Zwracamy symbol (null dla stałej).
            return best;
        }
    }

    /// <summary>
    /// Exact division: true and <paramref name="quotient"/> = <paramref name="dividend"/> / <paramref name="divisor"/>
    /// when the remainder is zero; otherwise false.
    /// </summary>
    /// <remarks>
    /// Algorithm: a single-term divisor divides term by term. Otherwise long division with respect to the
    /// divisor's main variable x: the leading coefficient (in x) of the dividend is divided exactly by the
    /// divisor's leading coefficient, recursively (they have fewer variables), until the degree in x drops
    /// below the divisor's. In Q[x1..xn] (a unique factorization domain) b | a implies lc(b) | lc(a),
    /// so a failure at any point means b does not divide a.
    /// </remarks>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    // Dzielenie wielomianów bez reszty; zwraca false, gdy reszta nie jest zerem.
    public static bool TryDivideExact(Polynomial dividend, Polynomial divisor, [NotNullWhen(true)] out Polynomial? quotient)
    {
        // Dzielna nie może być null.
        ArgumentNullException.ThrowIfNull(dividend);
        // Dzielnik nie może być null.
        ArgumentNullException.ThrowIfNull(divisor);
        // Przez zero dzielić nie wolno.
        if (divisor.IsZero)
        {
            // Zgłaszamy wyjątek.
            throw new DivideByZeroException("Division of a polynomial by zero.");
        }

        // Na razie brak wyniku.
        quotient = null;
        // Zero podzielone przez cokolwiek to zero.
        if (dividend.IsZero)
        {
            // Iloraz to zero.
            quotient = Zero;
            // Dzielenie się udało.
            return true;
        }

        // Dzielnik z jednym wyrazem: dzielimy wyraz po wyrazie.
        if (divisor._terms.Length == 1)
        {
            // Osobna, szybsza metoda.
            return TryDivideByTerm(dividend, divisor._terms[0].Monomial, divisor._terms[0].Coefficient, out quotient);
        }

        // Zmienna, względem której dzielimy pisemnie.
        Symbol x = divisor.MainVariable!;
        // Stopień dzielnika w tej zmiennej.
        int divisorDegree = divisor.Degree(x);
        // Współczynnik dzielnika przy najwyższej potędze.
        Polynomial divisorLeading = divisor.LeadingCoefficient(x);
        // Reszta zaczyna jako cała dzielna.
        Polynomial remainder = dividend;
        // Iloraz zaczyna od zera.
        Polynomial result = Zero;
        // Stopień reszty.
        int remainderDegree = remainder.Degree(x);
        // Dzielenie pisemne, dopóki reszta ma stopień co najmniej taki jak dzielnik.
        while (!remainder.IsZero && remainderDegree >= divisorDegree)
        {
            // Współczynnik wiodący reszty musi się dzielić przez wiodący dzielnika (rekurencja, mniej zmiennych).
            if (!TryDivideExact(remainder.CoefficientOf(x, remainderDegree), divisorLeading, out Polynomial? leadingQuotient))
            {
                // Inaczej dzielenie bez reszty jest niemożliwe.
                return false;
            }

            // Kolejny wyraz ilorazu: iloraz współczynników razy x^(różnica stopni).
            Polynomial step = leadingQuotient * Power(x, remainderDegree - divisorDegree);
            // Dodajemy go do ilorazu.
            result += step;
            // Odejmujemy wyraz·dzielnik od reszty.
            remainder -= step * divisor;
            // Nowy stopień reszty.
            remainderDegree = remainder.Degree(x);
        }

        // Została niezerowa reszta…
        if (!remainder.IsZero)
        {
            // …więc dzielenie nie jest dokładne.
            return false;
        }

        // Zwracamy iloraz.
        quotient = result;
        // Dzielenie się udało.
        return true;
    }

    /// <summary>
    /// Pseudo-remainder of <paramref name="dividend"/> by <paramref name="divisor"/> with respect to <paramref name="symbol"/>:
    /// the remainder of <c>lc(divisor)^(n − m + 1) · dividend</c> divided by <c>divisor</c>, where n and m are the degrees in
    /// <paramref name="symbol"/> and lc is the leading coefficient in it. Needs no division of coefficients.
    /// When n &lt; m the result is the dividend.
    /// </summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    // Pseudoreszta: reszta z dzielenia lc^(n−m+1)·dzielna przez dzielnik; nie wymaga dzielenia współczynników.
    public static Polynomial PseudoRemainder(Polynomial dividend, Polynomial divisor, Symbol symbol)
    {
        // Dzielna nie może być null.
        ArgumentNullException.ThrowIfNull(dividend);
        // Dzielnik nie może być null.
        ArgumentNullException.ThrowIfNull(divisor);
        // Symbol nie może być null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Dzielnik nie może być zerem.
        if (divisor.IsZero)
        {
            // Zgłaszamy wyjątek.
            throw new DivideByZeroException("Pseudo-division of a polynomial by zero.");
        }

        // Stopień dzielnika w zmiennej.
        int divisorDegree = divisor.Degree(symbol);
        // Stopień dzielnej w zmiennej.
        int dividendDegree = dividend.Degree(symbol);
        // Dzielna niższego stopnia…
        if (dividendDegree < divisorDegree)
        {
            // …jest swoją własną resztą.
            return dividend;
        }

        // Współczynnik wiodący dzielnika.
        Polynomial divisorLeading = divisor.LeadingCoefficient(symbol);
        // Reszta zaczyna jako dzielna.
        Polynomial remainder = dividend;
        // Ile mnożeń przez lc jeszcze „brakuje” do wykładnika n − m + 1.
        int unusedFactors = dividendDegree - divisorDegree + 1;
        // Bieżący stopień reszty.
        int remainderDegree = dividendDegree;
        // Dzielimy, dopóki stopień reszty jest co najmniej stopniem dzielnika.
        while (!remainder.IsZero && remainderDegree >= divisorDegree)
        {
            // Wyraz do odjęcia: wiodący współczynnik reszty razy x^(różnica stopni).
            Polynomial step = remainder.CoefficientOf(symbol, remainderDegree) * Power(symbol, remainderDegree - divisorDegree);
            // Mnożymy resztę przez lc (zamiast dzielić) i odejmujemy wyraz·dzielnik.
            remainder = (divisorLeading * remainder) - (step * divisor);
            // Nowy stopień reszty.
            remainderDegree = remainder.Degree(symbol);
            // Jedno mnożenie przez lc zostało wykorzystane.
            unusedFactors--;
        }

        // Dopełniamy brakujące potęgi lc, żeby wynik zgadzał się z definicją.
        return divisorLeading.Pow(unusedFactors) * remainder;
    }

    /// <summary>
    /// Positive rational content: gcd of the coefficients' numerators over lcm of their denominators, so that
    /// every coefficient divided by it is an integer and these integers are coprime. 0 for <see cref="Zero"/>.
    /// </summary>
    // Zawartość liczbowa: NWD liczników współczynników podzielone przez NWW mianowników.
    public BigRational NumericContent
    {
        // Liczona przy odczycie.
        get
        {
            // NWD liczników (zaczyna od 0, bo NWD(0, a) = a).
            BigInteger numeratorGcd = BigInteger.Zero;
            // NWW mianowników (zaczyna od 1).
            BigInteger denominatorLcm = BigInteger.One;
            // Przechodzimy po współczynnikach.
            foreach ((_, BigRational coefficient) in _terms)
            {
                // Aktualizujemy NWD liczników.
                numeratorGcd = BigInteger.GreatestCommonDivisor(numeratorGcd, coefficient.Numerator);
                // Aktualizujemy NWW mianowników: a/NWD(a, b)·b.
                denominatorLcm = denominatorLcm / BigInteger.GreatestCommonDivisor(denominatorLcm, coefficient.Denominator) * coefficient.Denominator;
            }

            // Dla zera 0, inaczej ułamek NWD/NWW.
            return IsZero ? BigRational.Zero : new BigRational(numeratorGcd, denominatorLcm);
        }
    }

    /// <summary>The greatest monomial dividing every term (<see cref="Monomial.One"/> for constants and zero).</summary>
    // Największy jednomian dzielący każdy wyraz (np. G1 w G1² + G1H1).
    public Monomial MonomialContent
    {
        // Liczony przy odczycie.
        get
        {
            // Wielomian zerowy…
            if (IsZero)
            {
                // …ma zawartość 1.
                return Monomial.One;
            }

            // Zaczynamy od pierwszego jednomianu.
            Monomial result = _terms[0].Monomial;
            // Po kolei liczymy NWD z kolejnymi jednomianami (przerywamy, gdy wyjdzie 1).
            for (int i = 1; i < _terms.Length && !result.IsOne; i++)
            {
                // NWD dotychczasowego wyniku i kolejnego jednomianu.
                result = Monomial.Gcd(result, _terms[i].Monomial);
            }

            // Zwracamy wspólny jednomian.
            return result;
        }
    }

    /// <summary>
    /// Primitive part: integer, coprime coefficients with the sign of docs/MATH.md §7 (when the polynomial
    /// depends on <c>s</c>, the coefficient of the highest power of <c>s</c> is normalized the same way and must be
    /// positive; otherwise the constant term, or when there is none the first term, is positive).
    /// <see cref="Zero"/> for zero.
    /// </summary>
    // Część pierwotna: współczynniki całkowite, względnie pierwsze, ze znakiem według docs/MATH.md §7.
    public Polynomial PrimitivePart() => PrimitivePart(out _);

    /// <summary>Like <see cref="PrimitivePart()"/>; <paramref name="factor"/> satisfies <c>this = factor · result</c> (0 for zero).</summary>
    // Część pierwotna i czynnik, przez który ją pomnożyć, żeby wrócić do tego wielomianu.
    public Polynomial PrimitivePart(out BigRational factor)
    {
        // Wielomian zerowy.
        if (IsZero)
        {
            // Czynnik 0.
            factor = BigRational.Zero;
            // Część pierwotna zera to zero.
            return Zero;
        }

        // Czynnik to zawartość liczbowa ze znakiem, który czyni wynik „dodatnim”.
        factor = NormalSign() < 0 ? -NumericContent : NumericContent;
        // Gdy czynnik to 1, wielomian już jest pierwotny; inaczej dzielimy przez czynnik.
        return factor == BigRational.One ? this : this * factor.Inverse();
    }

    /// <summary>
    /// Greatest common divisor in primitive form (<see cref="PrimitivePart()"/>): gcd(0, 0) = 0, gcd(a, 0) = pp(a),
    /// and 1 when either argument is a non-zero constant. Works for any number of variables.
    /// </summary>
    /// <remarks>
    /// <para>Recursive algorithm with primitive polynomial remainder sequences, over Q[x1..xn] (constants are units):</para>
    /// <list type="number">
    /// <item>Fast paths: zero, constants, and the common monomial content gcd(mc(a), mc(b)) is taken out first, so a
    /// single-term argument finishes immediately.</item>
    /// <item>Pick a variable x (one that occurs in only one argument if any, otherwise a common one of the lowest degree).
    /// View a and b as polynomials in x with coefficients in the other variables.</item>
    /// <item>The content in x, cont_x(p), is the gcd of these coefficients, computed recursively (they have fewer
    /// variables). Then gcd(a, b) = gcd(cont_x(a), cont_x(b)) · gcd(pp_x(a), pp_x(b)) with pp_x(p) = p / cont_x(p)
    /// (Gauss's lemma). When x occurs in only one argument, say b, simply gcd(a, b) = gcd(a, coefficients of b),
    /// which usually reaches 1 after a few coefficients.</item>
    /// <item>gcd of the primitive parts: Euclid's algorithm with pseudo-remainders, each made primitive in x:
    /// (a, b) ← (b, pp_x(prem(a, b, x))). Pseudo-remainders need no fractions; it stops at zero (the gcd is the last
    /// non-zero element) or at a non-zero element free of x (then the gcd is 1).</item>
    /// </list>
    /// <para>The result is normalized with <see cref="PrimitivePart()"/>, so it is unique.</para>
    /// </remarks>
    // NWD wielomianów wielu zmiennych w postaci pierwotnej (algorytm opisany wyżej w komentarzu XML).
    public static Polynomial Gcd(Polynomial a, Polynomial b)
    {
        // Pierwszy argument nie może być null.
        ArgumentNullException.ThrowIfNull(a);
        // Drugi argument nie może być null.
        ArgumentNullException.ThrowIfNull(b);
        // NWD(0, b) = b…
        if (a.IsZero)
        {
            // …w postaci pierwotnej.
            return b.PrimitivePart();
        }

        // NWD(a, 0) = a…
        if (b.IsZero)
        {
            // …w postaci pierwotnej.
            return a.PrimitivePart();
        }

        // Gdy któryś argument to stała różna od zera…
        if (a.IsConstant || b.IsConstant)
        {
            // …NWD to 1.
            return One;
        }

        // Wspólny jednomian pierwszego wielomianu.
        Monomial contentA = a.MonomialContent;
        // Wspólny jednomian drugiego wielomianu.
        Monomial contentB = b.MonomialContent;
        // Wspólna część tych jednomianów wchodzi do NWD.
        Monomial commonMonomial = Monomial.Gcd(contentA, contentB);
        // NWD tego, co zostaje po wyciągnięciu jednomianów.
        Polynomial rest = GcdOfNonZero(DivideByMonomial(a, contentA), DivideByMonomial(b, contentB));
        // Wynik: NWD reszt razy wspólny jednomian, w postaci pierwotnej.
        return (rest * new Polynomial([(commonMonomial, BigRational.One)])).PrimitivePart();
    }

    // gcd of non-zero polynomials, up to a constant factor.
    // NWD dwóch niezerowych wielomianów z dokładnością do stałej.
    private static Polynomial GcdOfNonZero(Polynomial a, Polynomial b)
    {
        // Stała po którejś stronie…
        if (a.IsConstant || b.IsConstant)
        {
            // …daje NWD 1.
            return One;
        }

        // Szybki dowód, że wielomiany są względnie pierwsze…
        if (ProvablyCoprime(a, b))
        {
            // …daje NWD 1.
            return One;
        }

        // Wybieramy zmienną, względem której liczymy.
        Symbol x = ChooseGcdVariable(a, b);
        // Pierwszy wielomian nie zawiera tej zmiennej…
        if (a.Degree(x) == 0)
        {
            // …więc NWD to NWD pierwszego z współczynnikami drugiego.
            return GcdWithCoefficients(a, b, x);
        }

        // Drugi wielomian nie zawiera tej zmiennej…
        if (b.Degree(x) == 0)
        {
            // …analogicznie z zamienionymi rolami.
            return GcdWithCoefficients(b, a, x);
        }

        // Zawartość pierwszego względem x (NWD jego współczynników).
        Polynomial contentA = GcdWithCoefficients(Zero, a, x);
        // Zawartość drugiego względem x.
        Polynomial contentB = GcdWithCoefficients(Zero, b, x);
        // NWD zawartości.
        Polynomial content = Gcd(contentA, contentB);
        // Część pierwotna pierwszego względem x.
        Polynomial primitiveA = DivideExactly(a, contentA);
        // Część pierwotna drugiego względem x.
        Polynomial primitiveB = DivideExactly(b, contentB);
        // Gdy któraś część pierwotna nie zawiera x…
        if (primitiveA.Degree(x) == 0 || primitiveB.Degree(x) == 0)
        {
            // …NWD to sama wspólna zawartość.
            return content;
        }

        // NWD = wspólna zawartość razy NWD części pierwotnych (lemat Gaussa).
        return content * PrimitiveRemainderSequenceGcd(primitiveA, primitiveB, x);
    }

    // gcd(g, c1, c2, ...) over the coefficients ci of p in x (the smallest first, so that it reaches 1 early).
    // With g = 0 this is the content of p in x; with g free of x it is gcd(g, p).
    // NWD g z kolejnymi współczynnikami p względem x, od najkrótszych, żeby szybko dojść do 1.
    private static Polynomial GcdWithCoefficients(Polynomial g, Polynomial p, Symbol x)
    {
        // Niezerowe współczynniki, posortowane po liczbie wyrazów.
        foreach (Polynomial coefficient in p.CoefficientsIn(x).Where(c => !c.IsZero).OrderBy(c => c._terms.Length))
        {
            // Uwzględniamy kolejny współczynnik w NWD.
            g = Gcd(g, coefficient);
            // NWD stało się stałą…
            if (g.IsConstant)
            {
                // …więc dalej będzie już 1.
                return One;
            }
        }

        // Zwracamy NWD.
        return g;
    }

    // Euclid's algorithm for polynomials primitive in x, both of positive degree in x.
    // Algorytm Euklidesa z pseudoresztami dla wielomianów pierwotnych względem x.
    private static Polynomial PrimitiveRemainderSequenceGcd(Polynomial a, Polynomial b, Symbol x)
    {
        // Pierwszy ma mieć stopień nie mniejszy niż drugi.
        if (a.Degree(x) < b.Degree(x))
        {
            // Zamieniamy je miejscami.
            (a, b) = (b, a);
        }

        // Powtarzamy kroki Euklidesa.
        while (true)
        {
            // Pseudoreszta z dzielenia a przez b.
            Polynomial remainder = PseudoRemainder(a, b, x);
            // Reszta zero: b jest NWD.
            if (remainder.IsZero)
            {
                // Zwracamy b.
                return b;
            }

            // Reszta bez x (stopień 0) oznacza, że NWD to stała.
            if (remainder.Degree(x) == 0)
            {
                // Zwracamy 1.
                return One;
            }

            // Następna para: (b, część pierwotna reszty), żeby współczynniki nie rosły.
            (a, b) = (b, DivideExactly(remainder, GcdWithCoefficients(Zero, remainder, x)).PrimitivePart());
        }
    }

    // Fast exact proof that gcd(a, b) is a constant, for the common case of coprime multivariate arguments (the
    // remainder sequences of the general algorithm are slow there). For each variable x common to a and b, the other
    // variables get fixed small integer values. When the leading coefficient of a in x does not vanish there and the
    // two univariate images have a constant gcd, then deg_x gcd(a, b) = 0: with a = g·h, lc_x(g) divides lc_x(a), so
    // the image of g keeps its degree in x and divides both images. When this holds for every common variable, the
    // gcd is free of all of them, hence constant (a variable in only one argument cannot occur in the gcd).
    // False means only "not proven"; the general algorithm then decides.
    // Szybki dowód względnej pierwszości przez podstawienie liczb za pozostałe zmienne (opis w komentarzu powyżej).
    private static bool ProvablyCoprime(Polynomial a, Polynomial b)
    {
        // Zmienne wspólne obu wielomianom.
        List<Symbol> common = [.. a.Variables.Intersect(b.Variables).Order(SymbolOrder.Comparer)];
        // Mniej niż dwie wspólne zmienne: ta metoda się nie opłaca.
        if (common.Count < 2)
        {
            // Nie udowadniamy.
            return false;
        }

        // Wszystkie zmienne obu wielomianów.
        List<Symbol> all = [.. a.Variables.Union(b.Variables).Order(SymbolOrder.Comparer)];
        // Dla każdej wspólnej zmiennej…
        foreach (Symbol x in common)
        {
            // …obrazy po podstawieniu muszą być względnie pierwsze.
            if (!ImagesCoprimeIn(a, b, x, all))
            {
                // Inaczej nie udało się udowodnić.
                return false;
            }
        }

        // Dla wszystkich wspólnych zmiennych się udało: NWD jest stałą.
        return true;
    }

    // Sprawdza względną pierwszość obrazów jednej zmiennej po podstawieniu liczb za pozostałe.
    private static bool ImagesCoprimeIn(Polynomial a, Polynomial b, Symbol x, List<Symbol> all)
    {
        // Liczba prób z różnymi liczbami.
        const int Attempts = 3;
        // Stopień pierwszego wielomianu w x.
        int degree = a.Degree(x);
        // Kolejne próby.
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            // Wartości do podstawienia.
            var values = new Dictionary<Symbol, BigRational>();
            // Dla każdej zmiennej…
            for (int k = 0; k < all.Count; k++)
            {
                // …oprócz x…
                if (all[k] != x)
                {
                    // …ustalamy małą liczbę całkowitą zależną od numeru zmiennej i próby.
                    values[all[k]] = 2 + k + (attempt * all.Count);
                }
            }

            // Obraz pierwszego wielomianu po podstawieniu.
            Polynomial imageA = a.PartialEvaluate(values);
            // Gdy współczynnik wiodący się wyzerował, stopień spada…
            if (imageA.Degree(x) != degree)
            {
                // Takie podstawienie nic nie dowodzi, więc próbujemy następnych liczb.
                continue; // The leading coefficient vanishes here; try other values.
            }

            // Obraz drugiego wielomianu.
            Polynomial imageB = b.PartialEvaluate(values);
            // Drugi obraz zerowy nic nie dowodzi; inaczej NWD obrazów bez x oznacza względną pierwszość.
            return imageB.IsZero ? false : Gcd(imageA, imageB).Degree(x) == 0;
        }

        // Żadna próba nie wyszła: nie udowodniono.
        return false;
    }

    // A variable occurring in only one argument (the first in SymbolOrder) if there is one, because then the
    // recursion goes straight to the contents; otherwise the common variable of the lowest degree.
    // Wybór zmiennej do NWD: najlepiej taka, która jest tylko w jednym wielomianie, inaczej wspólna o najniższym stopniu.
    private static Symbol ChooseGcdVariable(Polynomial a, Polynomial b)
    {
        // Najlepsza dotąd zmienna.
        Symbol? best = null;
        // Jej „koszt” (stopień).
        int bestDegree = int.MaxValue;
        // Przechodzimy po wszystkich zmiennych obu wielomianów.
        foreach (Symbol symbol in a.Variables.Union(b.Variables).Order(SymbolOrder.Comparer))
        {
            // Stopień w pierwszym.
            int degreeA = a.Degree(symbol);
            // Stopień w drugim.
            int degreeB = b.Degree(symbol);
            // Zmienna tylko w jednym wielomianie ma koszt 0, inaczej większy ze stopni.
            int degree = degreeA == 0 || degreeB == 0 ? 0 : Math.Max(degreeA, degreeB);
            // Niższy koszt wygrywa.
            if (degree < bestDegree)
            {
                // Zapamiętujemy zmienną.
                best = symbol;
                // I jej koszt.
                bestDegree = degree;
            }
        }

        // Zwracamy wybraną zmienną (zawsze jakaś istnieje).
        return best!;
    }

    // Dzielenie przez jednomian (przez 1 nic nie robi).
    private static Polynomial DivideByMonomial(Polynomial p, Monomial monomial) =>
        monomial.IsOne ? p : DivideExactly(p, new Polynomial([(monomial, BigRational.One)]));

    // Dzielenie, które musi wyjść bez reszty; inaczej to błąd programu.
    private static Polynomial DivideExactly(Polynomial dividend, Polynomial divisor) =>
        divisor == One ? dividend : TryDivideExact(dividend, divisor, out Polynomial? quotient)
            ? quotient
            : throw new InvalidOperationException($"Internal error: {divisor} does not divide {dividend}.");

    // Znak, który postać znormalizowana ma uczynić dodatnim: współczynnik przy najwyższej potędze s, a bez s pierwszy wyraz.
    // Sign that the normalized form must make positive (docs/MATH.md §7).
    private int NormalSign() =>
        Degree(Symbol.S) > 0 ? LeadingCoefficient(Symbol.S).NormalSign() : _terms[0].Coefficient.Sign;

    // symbol^exponent as a polynomial.
    // Symbol w potędze jako wielomian.
    private static Polynomial Power(Symbol symbol, int exponent) => new([(Monomial.Of(symbol, exponent), BigRational.One)]);

    // Dzielenie przez jeden wyraz (jednomian ze współczynnikiem).
    private static bool TryDivideByTerm(Polynomial dividend, Monomial monomial, BigRational coefficient, out Polynomial? quotient)
    {
        // Na razie brak wyniku.
        quotient = null;
        // Budowniczy wyrazów ilorazu.
        var terms = ImmutableArray.CreateBuilder<(Monomial, BigRational)>(dividend._terms.Length);
        // Przechodzimy po wyrazach dzielnej.
        foreach ((Monomial m, BigRational c) in dividend._terms)
        {
            // Jednomian musi się dzielić przez jednomian dzielnika…
            if (!m.TryDivide(monomial, out Monomial? q))
            {
                // …inaczej dzielenie się nie udaje.
                return false;
            }

            // Dopisujemy iloraz jednomianów i iloraz współczynników.
            terms.Add((q, c / coefficient));
        }

        // Dividing every monomial by the same monomial keeps their order (a monomial order), so the terms stay sorted.
        // Kolejność wyrazów się nie zmienia, więc tworzymy wielomian od razu.
        quotient = new Polynomial(terms.DrainToImmutable());
        // Dzielenie się udało.
        return true;
    }

    /// <summary>Value for the given values of all symbols that occur.</summary>
    /// <exception cref="KeyNotFoundException">A symbol that occurs has no value; the message names it.</exception>
    // Wartość wielomianu dla podanych wartości wszystkich symboli.
    public BigRational Evaluate(IReadOnlyDictionary<Symbol, BigRational> values)
    {
        // Słownik wartości nie może być null.
        ArgumentNullException.ThrowIfNull(values);
        // Suma zaczyna od zera.
        BigRational sum = BigRational.Zero;
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            // Wartość wyrazu zaczyna od współczynnika.
            BigRational term = coefficient;
            // Przechodzimy po czynnikach jednomianu.
            foreach ((Symbol symbol, int exponent) in monomial.Factors)
            {
                // Symbol bez wartości…
                if (!values.TryGetValue(symbol, out BigRational value))
                {
                    // …to błąd z nazwą symbolu.
                    throw new KeyNotFoundException($"No value for symbol '{symbol.Name}'.");
                }

                // Mnożymy przez wartość symbolu w potędze.
                term *= value.Pow(exponent);
            }

            // Dodajemy wyraz do sumy.
            sum += term;
        }

        // Zwracamy wartość.
        return sum;
    }

    /// <summary>Replaces the symbols that have a value; the other symbols stay.</summary>
    // Podstawia wartości tylko za niektóre symbole; pozostałe zostają.
    public Polynomial PartialEvaluate(IReadOnlyDictionary<Symbol, BigRational> values)
    {
        // Słownik nie może być null.
        ArgumentNullException.ThrowIfNull(values);
        // Lista nowych wyrazów.
        var terms = new List<(Monomial, BigRational)>(_terms.Length);
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            // Nowy współczynnik zaczyna od starego.
            BigRational newCoefficient = coefficient;
            // Czynniki, które zostaną (bez wartości).
            var remaining = new List<(Symbol, int)>();
            // Przechodzimy po czynnikach jednomianu.
            foreach ((Symbol symbol, int exponent) in monomial.Factors)
            {
                // Symbol ma wartość…
                if (values.TryGetValue(symbol, out BigRational value))
                {
                    // …więc wchodzi do współczynnika.
                    newCoefficient *= value.Pow(exponent);
                }
                // Symbol bez wartości…
                else
                {
                    // …zostaje w jednomianie.
                    remaining.Add((symbol, exponent));
                }
            }

            // Dopisujemy wyraz (jednomian bez zmian, jeśli nic nie podstawiono).
            terms.Add((remaining.Count == monomial.Factors.Count ? monomial : Monomial.FromFactors(remaining), newCoefficient));
        }

        // Sumujemy wyrazy (takie same jednomiany się łączą).
        return FromTerms(terms);
    }

    /// <summary>Replaces every occurrence of <paramref name="symbol"/> by <paramref name="replacement"/>.</summary>
    // Podstawia wielomian w miejsce symbolu, np. G1 → G2 + 1.
    public Polynomial Substitute(Symbol symbol, Polynomial replacement)
    {
        // Symbol nie może być null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Wielomian podstawiany nie może być null.
        ArgumentNullException.ThrowIfNull(replacement);

        // Powers of the replacement, computed once each: powers[k] = replacement^k.
        // Lista potęg podstawianego wielomianu: powers[k] = podstawienie^k (każda liczona raz).
        var powers = new List<Polynomial> { One };
        // Wynik dla wyrazów z symbolem.
        Polynomial result = Zero;
        // Wyrazy bez symbolu przepisujemy bez zmian.
        var unchanged = new List<(Monomial, BigRational)>();
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            // Wykładnik symbolu w tym wyrazie.
            int exponent = monomial.DegreeOf(symbol);
            // Symbolu nie ma…
            if (exponent == 0)
            {
                // …przepisujemy wyraz.
                unchanged.Add((monomial, coefficient));
                // I przechodzimy do następnego.
                continue;
            }

            // Brakuje potrzebnej potęgi…
            while (powers.Count <= exponent)
            {
                // …dopisujemy kolejną.
                powers.Add(powers[^1] * replacement);
            }

            // Jednomian bez podstawianego symbolu.
            Monomial rest = Monomial.FromFactors(monomial.Factors.Where(f => f.Symbol != symbol));
            // Dodajemy reszta·współczynnik·podstawienie^wykładnik.
            result += new Polynomial([(rest, coefficient)]) * powers[exponent];
        }

        // Wynik plus wyrazy niezmienione.
        return result + FromTerms(unchanged);
    }

    // Merges two sorted term lists in linear time.
    // Dodawanie/odejmowanie: scalanie dwóch posortowanych list wyrazów w czasie liniowym.
    private static Polynomial Combine(Polynomial left, Polynomial right, bool negateRight)
    {
        // Lewy nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Dodanie zera…
        if (right.IsZero)
        {
            // …nic nie zmienia.
            return left;
        }

        // Lewy jest zerem…
        if (left.IsZero)
        {
            // …wynik to prawy (z minusem przy odejmowaniu).
            return negateRight ? -right : right;
        }

        // Budowniczy wyniku.
        var result = ImmutableArray.CreateBuilder<(Monomial, BigRational)>(left._terms.Length + right._terms.Length);
        // Indeks w lewym.
        int i = 0;
        // Indeks w prawym.
        int j = 0;
        // Dopóki w którejś liście zostały wyrazy.
        while (i < left._terms.Length || j < right._terms.Length)
        {
            // Który jednomian jest pierwszy (lista skończona przegrywa).
            int order = i == left._terms.Length ? 1
                : j == right._terms.Length ? -1
                : left._terms[i].Monomial.CompareTo(right._terms[j].Monomial);
            // Lewy jest wcześniej…
            if (order < 0)
            {
                // …przepisujemy go.
                result.Add(left._terms[i++]);
                // I przechodzimy dalej.
                continue;
            }

            // Bierzemy wyraz z prawej.
            (Monomial monomial, BigRational coefficient) = right._terms[j++];
            // Przy odejmowaniu…
            if (negateRight)
            {
                // …zmieniamy znak współczynnika.
                coefficient = -coefficient;
            }

            // Ten sam jednomian po obu stronach…
            if (order == 0)
            {
                // …dodajemy współczynnik z lewej.
                coefficient += left._terms[i++].Coefficient;
            }

            // Wyraz o zerowym współczynniku pomijamy…
            if (!coefficient.IsZero)
            {
                // …inne dopisujemy.
                result.Add((monomial, coefficient));
            }
        }

        // Tworzymy wielomian z gotowej listy.
        return new Polynomial(result.DrainToImmutable());
    }

    /// <inheritdoc />
    // Równość: ten sam obiekt albo ten sam skrót i te same wyrazy.
    public bool Equals(Polynomial? other) =>
        other is not null && (ReferenceEquals(this, other) || (_hashCode == other._hashCode && _terms.SequenceEqual(other._terms)));

    /// <inheritdoc />
    // Równość z dowolnym obiektem.
    public override bool Equals(object? obj) => Equals(obj as Polynomial);

    /// <inheritdoc />
    // Skrót policzony w konstruktorze.
    public override int GetHashCode() => _hashCode;

    /// <summary>Value equality.</summary>
    // Operator == z obsługą null.
    public static bool operator ==(Polynomial? left, Polynomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Value inequality.</summary>
    // Operator != to zaprzeczenie ==.
    public static bool operator !=(Polynomial? left, Polynomial? right) => !(left == right);

    /// <summary>Diagnostic text in term order, e.g. <c>1 + 2*G1 - 1/2*G1^2*H1</c>; <c>0</c> for zero.</summary>
    // Tekst diagnostyczny, np. "1 + 2*G1 - 1/2*G1^2*H1".
    public override string ToString()
    {
        // Wielomian zerowy…
        if (IsZero)
        {
            // …to "0".
            return "0";
        }

        // Budowniczy tekstu.
        var text = new StringBuilder();
        // Przechodzimy po wyrazach.
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            // Wartość bezwzględna współczynnika (znak piszemy osobno).
            BigRational magnitude = coefficient.Abs();
            // Pierwszy wyraz…
            if (text.Length == 0)
            {
                // …ma tylko minus, gdy jest ujemny.
                text.Append(coefficient.Sign < 0 ? "-" : "");
            }
            // Kolejne wyrazy…
            else
            {
                // …oddzielamy „ - ” albo „ + ”.
                text.Append(coefficient.Sign < 0 ? " - " : " + ");
            }

            // Wyraz wolny…
            if (monomial.IsOne)
            {
                // …to sama liczba.
                text.Append(magnitude);
            }
            // Współczynnik 1…
            else if (magnitude == BigRational.One)
            {
                // …pomijamy, piszemy sam jednomian.
                text.Append(monomial);
            }
            // W pozostałych przypadkach…
            else
            {
                // …liczba, gwiazdka i jednomian.
                text.Append(magnitude).Append('*').Append(monomial);
            }
        }

        // Zwracamy tekst.
        return text.ToString();
    }
}
