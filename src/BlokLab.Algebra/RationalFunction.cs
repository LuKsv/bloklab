// Biblioteka z dużymi liczbami całkowitymi.
using System.Numerics;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// Exact rational function: a quotient of two <see cref="Polynomial"/>s, always kept in canonical form, so that two
/// equal functions have equal numerators and equal denominators.
/// </summary>
/// <remarks>
/// Canonical form (docs/MATH.md §7):
/// <list type="number">
/// <item>reduced: the numerator and the denominator have no common factor (divided by <see cref="Polynomial.Gcd"/>);</item>
/// <item>all coefficients of the numerator and of the denominator are integers without a common divisor
/// (so <c>(2G1)/(4G1H1)</c> becomes <c>1/(2H1)</c>, not <c>(1/2)/H1</c>);</item>
/// <item>the sign of the denominator follows the rule of <see cref="Polynomial.PrimitivePart()"/>: with <c>s</c>, the
/// coefficient of its highest power is positive, otherwise the constant term (or the first term) is positive;</item>
/// <item>zero is <c>0/1</c>.</item>
/// </list>
/// </remarks>
// Funkcja wymierna (np. transmitancja G1/(1 + G1H1)): iloraz dwóch wielomianów, zawsze w postaci kanonicznej.
public sealed class RationalFunction : IEquatable<RationalFunction>
{
    /// <summary>Creates <paramref name="numerator"/> / <paramref name="denominator"/> in canonical form.</summary>
    /// <exception cref="DivideByZeroException">The denominator is zero.</exception>
    // Konstruktor publiczny: licznik/mianownik, od razu skracany i normalizowany.
    public RationalFunction(Polynomial numerator, Polynomial denominator)
    {
        // Licznik nie może być null.
        ArgumentNullException.ThrowIfNull(numerator);
        // Mianownik nie może być null.
        ArgumentNullException.ThrowIfNull(denominator);
        // Mianownik zero jest niedozwolony.
        if (denominator.IsZero)
        {
            // Zgłaszamy dzielenie przez zero.
            throw new DivideByZeroException("A rational function with a zero denominator.");
        }

        // Zapisujemy licznik i mianownik po sprowadzeniu do postaci kanonicznej (krotka przypisuje oba naraz).
        (Numerator, Denominator) = Normalize(numerator, denominator, reduced: false);
    }

    // For results that are known to be reduced already (no common factor): only the integer scale and sign are fixed.
    // Konstruktor prywatny dla wyników, o których wiemy, że są już skrócone (oszczędza liczenia NWD).
    private RationalFunction(Polynomial numerator, Polynomial denominator, bool reduced)
    {
        // Tylko ustawiamy skalę liczbową i znak.
        (Numerator, Denominator) = Normalize(numerator, denominator, reduced);
    }

    /// <summary>The zero function, 0/1.</summary>
    // Funkcja zerowa 0/1.
    public static RationalFunction Zero { get; } = new(Polynomial.Zero, Polynomial.One);

    /// <summary>The constant 1, 1/1.</summary>
    // Funkcja stała 1/1.
    public static RationalFunction One { get; } = new(Polynomial.One, Polynomial.One);

    /// <summary>The numerator (canonical form, see the remarks of the type).</summary>
    // Licznik w postaci kanonicznej.
    public Polynomial Numerator { get; }

    /// <summary>The denominator (canonical form, see the remarks of the type); never zero.</summary>
    // Mianownik w postaci kanonicznej, nigdy zero.
    public Polynomial Denominator { get; }

    /// <summary>True for the zero function.</summary>
    // Czy funkcja jest zerem (licznik zerowy).
    public bool IsZero => Numerator.IsZero;

    /// <summary>The polynomial as a rational function (denominator 1 up to the integer normalization).</summary>
    // Wielomian jako funkcja wymierna (mianownik 1).
    public static RationalFunction FromPolynomial(Polynomial polynomial) => new(polynomial, Polynomial.One);

    /// <summary>A single symbol, e.g. <c>G1</c> or <c>s</c>.</summary>
    // Funkcja z jednego symbolu, np. G1 albo s.
    public static RationalFunction Of(Symbol symbol) => FromPolynomial(Polynomial.Of(symbol));

    /// <summary>A constant.</summary>
    // Funkcja stała.
    public static RationalFunction Constant(BigRational value) => FromPolynomial(Polynomial.Constant(value));

    /// <summary>The polynomial as a rational function.</summary>
    // Niejawna zamiana wielomianu na funkcję wymierną.
    public static implicit operator RationalFunction(Polynomial polynomial) => FromPolynomial(polynomial);

    /// <summary>The constant as a rational function.</summary>
    // Niejawna zamiana liczby wymiernej.
    public static implicit operator RationalFunction(BigRational value) => Constant(value);

    /// <summary>The integer as a rational function.</summary>
    // Niejawna zamiana liczby całkowitej.
    public static implicit operator RationalFunction(int value) => Constant(value);

    /// <summary>−f.</summary>
    // Funkcja przeciwna −f.
    public static RationalFunction operator -(RationalFunction value)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(value);
        // Zmieniamy znak.
        return value.Negate();
    }

    /// <summary>Sum over the least common multiple of the denominators.</summary>
    // Dodawanie funkcji wymiernych przez najmniejszą wspólną wielokrotność mianowników.
    public static RationalFunction operator +(RationalFunction left, RationalFunction right)
    {
        // Lewy składnik nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy składnik nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // 0 + f = f.
        if (left.IsZero)
        {
            // Zwracamy prawy.
            return right;
        }

        // f + 0 = f.
        if (right.IsZero)
        {
            // Zwracamy lewy.
            return left;
        }

        // a/b + c/d with g = gcd(b, d): (a·(d/g) + c·(b/g)) / lcm(b, d), where lcm(b, d) = (b/g)·d.
        // NWD mianowników.
        Polynomial gcd = Polynomial.Gcd(left.Denominator, right.Denominator);
        // Lewy mianownik bez wspólnej części.
        Polynomial leftRest = Quotient(left.Denominator, gcd);
        // Prawy mianownik bez wspólnej części.
        Polynomial rightRest = Quotient(right.Denominator, gcd);
        // Licznik sumy: a·(d/g) + c·(b/g).
        Polynomial numerator = (left.Numerator * rightRest) + (right.Numerator * leftRest);
        // Mianownik sumy: NWW = (b/g)·d; konstruktor jeszcze raz skraca wynik.
        return new RationalFunction(numerator, leftRest * right.Denominator);
    }

    /// <summary>Difference, <c>left + (−right)</c>.</summary>
    // Odejmowanie: dodanie funkcji przeciwnej.
    public static RationalFunction operator -(RationalFunction left, RationalFunction right)
    {
        // Prawy argument nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // left + (−right).
        return left + right.Negate();
    }

    /// <summary>Product; common factors are cancelled crosswise before multiplying.</summary>
    // Mnożenie funkcji wymiernych; wspólne czynniki skracamy na krzyż przed mnożeniem.
    public static RationalFunction operator *(RationalFunction left, RationalFunction right)
    {
        // Lewy czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Mnożenie przez zero…
        if (left.IsZero || right.IsZero)
        {
            // …daje zero.
            return Zero;
        }

        // (a/b)·(c/d) with a, b coprime and c, d coprime: cancel gcd(a, d) and gcd(c, b); the result is reduced.
        // NWD licznika lewej i mianownika prawej.
        Polynomial gcdAD = Polynomial.Gcd(left.Numerator, right.Denominator);
        // NWD licznika prawej i mianownika lewej.
        Polynomial gcdCB = Polynomial.Gcd(right.Numerator, left.Denominator);
        // Licznik iloczynu po skróceniu.
        Polynomial numerator = Quotient(left.Numerator, gcdAD) * Quotient(right.Numerator, gcdCB);
        // Mianownik iloczynu po skróceniu.
        Polynomial denominator = Quotient(left.Denominator, gcdCB) * Quotient(right.Denominator, gcdAD);
        // Wynik jest już skrócony, więc używamy szybkiego konstruktora.
        return new RationalFunction(numerator, denominator, reduced: true);
    }

    /// <summary>Quotient, <c>left · right⁻¹</c>.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="right"/> is zero.</exception>
    // Dzielenie: mnożenie przez odwrotność.
    public static RationalFunction operator /(RationalFunction left, RationalFunction right)
    {
        // Dzielnik nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // left · (1/right).
        return left * right.Inverse();
    }

    /// <summary>−f.</summary>
    // Funkcja przeciwna: zero zostaje zerem, inaczej minus przy liczniku.
    public RationalFunction Negate() => IsZero ? this : new RationalFunction(-Numerator, Denominator, reduced: true);

    /// <summary>1/f.</summary>
    /// <exception cref="DivideByZeroException">The function is zero.</exception>
    // Odwrotność 1/f: zero nie ma odwrotności, inaczej zamieniamy licznik z mianownikiem.
    public RationalFunction Inverse() =>
        IsZero
            ? throw new DivideByZeroException("The inverse of the zero function.")
            : new RationalFunction(Denominator, Numerator, reduced: true);

    /// <summary>f^exponent; a negative exponent gives the power of the inverse (f must not be zero then); f^0 = 1.</summary>
    /// <exception cref="DivideByZeroException">A negative exponent of the zero function.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="exponent"/> is <see cref="int.MinValue"/>.</exception>
    // Potęga funkcji wymiernej.
    public RationalFunction Pow(int exponent)
    {
        // Najmniejszej liczby int nie da się zanegować.
        ArgumentOutOfRangeException.ThrowIfEqual(exponent, int.MinValue);
        // Wykładnik ujemny…
        if (exponent < 0)
        {
            // …to potęga odwrotności.
            return Inverse().Pow(-exponent);
        }

        // Powers of coprime polynomials are coprime.
        // f^0 = 1, inaczej potęgujemy licznik i mianownik (potęgi względnie pierwszych są względnie pierwsze).
        return exponent == 0 ? One : new RationalFunction(Numerator.Pow(exponent), Denominator.Pow(exponent), reduced: true);
    }

    /// <summary>The symbols of the numerator and the denominator, in <see cref="SymbolOrder"/>.</summary>
    // Wszystkie symbole licznika i mianownika, bez powtórzeń, posortowane.
    public IReadOnlyList<Symbol> Variables =>
        [.. Numerator.Variables.Union(Denominator.Variables).Order(SymbolOrder.Comparer)];

    /// <summary>Exact value for the given values of all symbols.</summary>
    /// <exception cref="KeyNotFoundException">A symbol has no value.</exception>
    /// <exception cref="DivideByZeroException">The denominator is zero at this point.</exception>
    // Dokładna wartość funkcji dla podanych wartości symboli.
    public BigRational Evaluate(IReadOnlyDictionary<Symbol, BigRational> values)
    {
        // Słownik nie może być null.
        ArgumentNullException.ThrowIfNull(values);
        // Wartość mianownika.
        BigRational denominator = Denominator.Evaluate(values);
        // Mianownik zero w tym punkcie…
        if (denominator.IsZero)
        {
            // …zgłaszamy dzielenie przez zero.
            throw new DivideByZeroException($"The denominator {Denominator} is zero at this point.");
        }

        // Wartość = licznik / mianownik.
        return Numerator.Evaluate(values) / denominator;
    }

    /// <summary>Replaces every occurrence of <paramref name="symbol"/> by <paramref name="value"/>.</summary>
    // Podstawia funkcję w miejsce jednego symbolu.
    public RationalFunction Substitute(Symbol symbol, RationalFunction value)
    {
        // Symbol nie może być null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Wartość nie może być null.
        ArgumentNullException.ThrowIfNull(value);
        // Korzysta z podstawiania wielu symboli naraz.
        return SubstituteAll(new Dictionary<Symbol, RationalFunction> { [symbol] = value });
    }

    /// <summary>
    /// Replaces the symbols simultaneously (a value may contain replaced symbols; they are not replaced again).
    /// Symbols without a value stay.
    /// </summary>
    /// <exception cref="DivideByZeroException">The result has a zero denominator.</exception>
    // Podstawia wiele symboli jednocześnie (podstawione wyrażenia nie są podstawiane ponownie).
    public RationalFunction SubstituteAll(IReadOnlyDictionary<Symbol, RationalFunction> values)
    {
        // Słownik nie może być null.
        ArgumentNullException.ThrowIfNull(values);
        // Licznik po podstawieniu jako ułamek wielomianów.
        (Polynomial topN, Polynomial topD) = SubstituteInto(Numerator, values);
        // Mianownik po podstawieniu jako ułamek wielomianów.
        (Polynomial bottomN, Polynomial bottomD) = SubstituteInto(Denominator, values);

        // (topN/topD) / (bottomN/bottomD)
        // Mianownik wyszedł zerowy…
        if (bottomN.IsZero)
        {
            // …zgłaszamy błąd.
            throw new DivideByZeroException("After the substitution the denominator is zero.");
        }

        // (topN/topD)/(bottomN/bottomD) = (topN·bottomD)/(topD·bottomN).
        return new RationalFunction(topN * bottomD, topD * bottomN);
    }

    /// <summary>Exact equivalence by cross-multiplication: N1·D2 − N2·D1 = 0.</summary>
    // Dokładna równoważność dwóch funkcji przez mnożenie na krzyż: N1·D2 − N2·D1 = 0.
    public static bool IsEquivalent(RationalFunction a, RationalFunction b)
    {
        // Pierwsza nie może być null.
        ArgumentNullException.ThrowIfNull(a);
        // Druga nie może być null.
        ArgumentNullException.ThrowIfNull(b);
        // Różnica iloczynów na krzyż musi być wielomianem zerowym.
        return ((a.Numerator * b.Denominator) - (b.Numerator * a.Denominator)).IsZero;
    }

    /// <summary>
    /// Fast probabilistic equality test (Schwartz–Zippel): compares the values at <paramref name="points"/> random rational
    /// points (from <paramref name="seed"/>), skipping points where a denominator is zero. Different functions agree at a
    /// random point only with a tiny probability; equal functions always pass.
    /// </summary>
    // Szybki test równości przez porównanie wartości w losowych punktach (lemat Schwartza–Zippela).
    public static bool ProbablyEqual(RationalFunction a, RationalFunction b, int seed, int points = 3)
    {
        // Pierwsza nie może być null.
        ArgumentNullException.ThrowIfNull(a);
        // Druga nie może być null.
        ArgumentNullException.ThrowIfNull(b);
        // Potrzebny co najmniej jeden punkt.
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 1);
        // Wszystkie symbole obu funkcji, posortowane (dla powtarzalności).
        Symbol[] symbols = [.. a.Variables.Union(b.Variables).Order(SymbolOrder.Comparer)];
        // Generator liczb losowych ze stałym ziarnem (wynik zawsze ten sam).
        var random = new Random(seed);
        // Wartości symboli w bieżącym punkcie.
        var values = new Dictionary<Symbol, BigRational>();
        // Liczba sprawdzonych punktów.
        int checkedPoints = 0;
        // Losujemy punkty, aż sprawdzimy ich tyle, ile trzeba.
        for (int attempt = 0; checkedPoints < points; attempt++)
        {
            // Zbyt wiele nieudanych prób…
            if (attempt >= MaxAttemptsPerPoint * points)
            {
                // …zgłaszamy błąd.
                throw new InvalidOperationException("Could not find points where the denominators are not zero.");
            }

            // Każdemu symbolowi…
            foreach (Symbol symbol in symbols)
            {
                // …losujemy ułamek z zakresu ±1000.
                values[symbol] = new BigRational(random.Next(-RandomRange, RandomRange + 1), random.Next(1, RandomRange + 1));
            }

            // Mianownik pierwszej funkcji w punkcie.
            BigRational denominatorA = a.Denominator.Evaluate(values);
            // Mianownik drugiej funkcji w punkcie.
            BigRational denominatorB = b.Denominator.Evaluate(values);
            // W punkcie, gdzie mianownik jest zerem…
            if (denominatorA.IsZero || denominatorB.IsZero)
            {
                // …nie da się porównać, losujemy następny.
                continue;
            }

            // a.N/a.D = b.N/b.D  ⇔  a.N·b.D = b.N·a.D (both denominators are non-zero here).
            // Porównujemy wartości mnożąc na krzyż; różne wartości…
            if (a.Numerator.Evaluate(values) * denominatorB != b.Numerator.Evaluate(values) * denominatorA)
            {
                // …oznaczają, że funkcje są różne.
                return false;
            }

            // Punkt sprawdzony.
            checkedPoints++;
        }

        // Wszystkie punkty zgodne: funkcje (prawie na pewno) są równe.
        return true;
    }

    // Zakres losowanych liczb.
    private const int RandomRange = 1000;
    // Limit prób na jeden punkt.
    private const int MaxAttemptsPerPoint = 50;

    // p with the symbols replaced, as numerator/denominator polynomials: for each replaced x = n/d of degree k in p,
    // p is multiplied by d^k, so every term c·x^e·rest becomes c·n^e·d^(k−e)·rest (a polynomial); the denominator is Π d^k.
    // Podstawia symbole do wielomianu i zwraca wynik jako licznik i mianownik (opis wzoru wyżej).
    private static (Polynomial Numerator, Polynomial Denominator) SubstituteInto(Polynomial p, IReadOnlyDictionary<Symbol, RationalFunction> values)
    {
        // Lista podstawianych symboli z ich stopniem i potęgami licznika i mianownika wartości.
        var replaced = new List<(Symbol Symbol, int Degree, List<Polynomial> NumeratorPowers, List<Polynomial> DenominatorPowers)>();
        // Wspólny mianownik wyniku.
        Polynomial denominator = Polynomial.One;
        // Przechodzimy po symbolach wielomianu.
        foreach (Symbol symbol in p.Variables)
        {
            // Symbol ma wartość do podstawienia…
            if (values.TryGetValue(symbol, out RationalFunction? value))
            {
                // …która nie może być null.
                ArgumentNullException.ThrowIfNull(value, nameof(values));
                // Stopień symbolu w wielomianie.
                int degree = p.Degree(symbol);
                // Potęgi licznika wartości: 1, n, n², …
                List<Polynomial> numeratorPowers = Powers(value.Numerator, degree);
                // Potęgi mianownika wartości: 1, d, d², …
                List<Polynomial> denominatorPowers = Powers(value.Denominator, degree);
                // Zapamiętujemy dane symbolu.
                replaced.Add((symbol, degree, numeratorPowers, denominatorPowers));
                // Mianownik wyniku mnożymy przez d^stopień.
                denominator *= denominatorPowers[degree];
            }
        }

        // Nic do podstawienia…
        if (replaced.Count == 0)
        {
            // …wielomian zostaje, mianownik 1.
            return (p, Polynomial.One);
        }

        // Licznik wyniku.
        Polynomial numerator = Polynomial.Zero;
        // Przechodzimy po wyrazach wielomianu.
        foreach ((Monomial monomial, BigRational coefficient) in p.Terms)
        {
            // Wyraz bez podstawianych symboli (sam współczynnik i reszta).
            Polynomial term = Polynomial.FromTerms([(Monomial.FromFactors(monomial.Factors.Where(f => !values.ContainsKey(f.Symbol))), coefficient)]);
            // Dla każdego podstawianego symbolu…
            foreach ((Symbol symbol, int degree, List<Polynomial> numeratorPowers, List<Polynomial> denominatorPowers) in replaced)
            {
                // …jego wykładnik w tym wyrazie…
                int exponent = monomial.DegreeOf(symbol);
                // …mnożymy wyraz przez n^e·d^(k−e), żeby wszystkie wyrazy miały wspólny mianownik.
                term *= numeratorPowers[exponent] * denominatorPowers[degree - exponent];
            }

            // Dodajemy wyraz do licznika.
            numerator += term;
        }

        // Zwracamy licznik i mianownik.
        return (numerator, denominator);
    }

    // [1, p, p², ..., p^n]
    // Lista potęg wielomianu [1, p, p², …, p^n].
    private static List<Polynomial> Powers(Polynomial p, int n)
    {
        // Lista z miejscem na n + 1 potęg, zaczyna od 1.
        var powers = new List<Polynomial>(n + 1) { Polynomial.One };
        // Kolejne potęgi…
        for (int k = 1; k <= n; k++)
        {
            // …to poprzednia razy p.
            powers.Add(powers[^1] * p);
        }

        // Zwracamy listę.
        return powers;
    }

    // Sprowadza licznik i mianownik do postaci kanonicznej (docs/MATH.md §7).
    private static (Polynomial Numerator, Polynomial Denominator) Normalize(Polynomial numerator, Polynomial denominator, bool reduced)
    {
        // Licznik zero…
        if (numerator.IsZero)
        {
            // …daje zawsze 0/1.
            return (Polynomial.Zero, Polynomial.One);
        }

        // 1. Reduce by the gcd (skipped when one side is a constant: then the gcd is 1).
        // Skracamy przez NWD, chyba że wiadomo, że już skrócone albo któraś strona jest stałą.
        if (!reduced && !numerator.IsConstant && !denominator.IsConstant)
        {
            // NWD licznika i mianownika.
            Polynomial gcd = Polynomial.Gcd(numerator, denominator);
            // Jest wspólny czynnik…
            if (gcd != Polynomial.One)
            {
                // …dzielimy przez niego licznik…
                numerator = Quotient(numerator, gcd);
                // …i mianownik.
                denominator = Quotient(denominator, gcd);
            }
        }

        // 2. Common integer scale: divide both by the joint content gcd(content(N), content(D)), with the sign
        //    that makes the denominator normal.
        // Czynnik, który nadaje mianownikowi właściwy znak.
        denominator.PrimitivePart(out BigRational denominatorFactor);
        // Wspólna skala liczbowa: NWD zawartości liczbowych licznika i mianownika.
        BigRational scale = RationalGcd(numerator.NumericContent, denominator.NumericContent);
        // Gdy mianownik ma mieć zmieniony znak…
        if (denominatorFactor.Sign < 0)
        {
            // …skala jest ujemna.
            scale = -scale;
        }

        // Skala 1 oznacza, że nic nie trzeba zmieniać.
        if (scale == BigRational.One)
        {
            // Zwracamy bez zmian.
            return (numerator, denominator);
        }

        // Odwrotność skali.
        BigRational inverse = scale.Inverse();
        // Dzielimy licznik i mianownik przez skalę (mnożąc przez odwrotność).
        return (numerator * inverse, denominator * inverse);
    }

    // gcd of two positive rationals in lowest terms: gcd of the numerators over lcm of the denominators.
    // NWD dwóch dodatnich ułamków: NWD liczników przez NWW mianowników.
    private static BigRational RationalGcd(BigRational a, BigRational b)
    {
        // NWD liczników.
        BigInteger numerator = BigInteger.GreatestCommonDivisor(a.Numerator, b.Numerator);
        // NWW mianowników.
        BigInteger denominator = a.Denominator / BigInteger.GreatestCommonDivisor(a.Denominator, b.Denominator) * b.Denominator;
        // Wynik jako ułamek.
        return new BigRational(numerator, denominator);
    }

    // Dzielenie, które musi wyjść bez reszty (dzielimy przez NWD); inaczej to błąd programu.
    private static Polynomial Quotient(Polynomial dividend, Polynomial divisor) =>
        divisor == Polynomial.One ? dividend : Polynomial.TryDivideExact(dividend, divisor, out Polynomial? quotient)
            ? quotient
            : throw new InvalidOperationException($"Internal error: the gcd {divisor} does not divide {dividend}.");

    /// <inheritdoc/>
    // Równość: postać kanoniczna jest jednoznaczna, więc porównujemy licznik i mianownik.
    public bool Equals(RationalFunction? other) =>
        other is not null && Numerator == other.Numerator && Denominator == other.Denominator;

    /// <inheritdoc/>
    // Równość z dowolnym obiektem.
    public override bool Equals(object? obj) => Equals(obj as RationalFunction);

    /// <inheritdoc/>
    // Skrót zgodny z Equals.
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    /// <summary>Structural equality of the canonical forms (equal functions are equal).</summary>
    // Operator == z obsługą null.
    public static bool operator ==(RationalFunction? left, RationalFunction? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Negation of <see cref="op_Equality"/>.</summary>
    // Operator != to zaprzeczenie ==.
    public static bool operator !=(RationalFunction? left, RationalFunction? right) => !(left == right);

    /// <summary>Plain text such as <c>G1/(1 - G1*H1)</c>, for debugging and test messages.</summary>
    // Tekst diagnostyczny, np. "G1/(1 - G1*H1)".
    public override string ToString()
    {
        // Mianownik 1…
        if (Denominator == Polynomial.One)
        {
            // …to sam licznik.
            return Numerator.ToString();
        }

        // Licznik i mianownik w nawiasach, gdy trzeba.
        return $"{Wrap(Numerator)}/{Wrap(Denominator)}";
    }

    // Dokłada nawias, gdy wielomian ma kilka wyrazów, współczynnik albo ułamek.
    private static string Wrap(Polynomial p)
    {
        // Tekst wielomianu.
        string text = p.ToString();
        // Warunek, kiedy potrzebny jest nawias; jeśli tak, otaczamy tekst nawiasami.
        return p.Terms.Count > 1 || (p.Terms.Count == 1 && !p.Terms[0].Monomial.IsOne && p.Terms[0].Coefficient != BigRational.One) || text.Contains('/', StringComparison.Ordinal)
            ? $"({text})"
            : text;
    }
}
