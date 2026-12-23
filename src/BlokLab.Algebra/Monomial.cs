// Biblioteki: kolekcje niezmienne, atrybuty dla analizy null oraz StringBuilder do budowania tekstu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// Immutable product of symbols with positive integer exponents, e.g. <c>G1²H1</c>; <see cref="One"/> is the empty product.
/// Factors are kept sorted by <see cref="SymbolOrder"/>, each symbol at most once.
/// Order (<see cref="CompareTo"/>): total degree ascending, then lexicographically by <see cref="SymbolOrder"/>
/// (reading the monomial as a word of symbols: <c>G1² &lt; G1G2 &lt; G2²</c>).
/// </summary>
// Jednomian, czyli iloczyn symboli w potęgach, np. G1²H1; klasa niezmienna, porównywalna i sortowalna.
public sealed class Monomial : IEquatable<Monomial>, IComparable<Monomial>
{
    // Czynniki: pary (symbol, wykładnik), posortowane, każdy symbol raz.
    private readonly ImmutableArray<(Symbol Symbol, int Exponent)> _factors;
    // Zapamiętany skrót (hash), liczony raz w konstruktorze.
    private readonly int _hashCode;

    // Trusted: sorted by SymbolOrder, distinct symbols, exponents > 0.
    // Prywatny konstruktor: dostaje już uporządkowane czynniki (tworzą go tylko metody tej klasy).
    private Monomial(ImmutableArray<(Symbol Symbol, int Exponent)> factors)
    {
        // Zapisujemy czynniki.
        _factors = factors;
        // Stopień jednomianu liczymy jako sumę wykładników.
        int degree = 0;
        // Obiekt pomocniczy do liczenia skrótu.
        var hash = new HashCode();
        // Przechodzimy po wszystkich czynnikach.
        foreach ((Symbol symbol, int exponent) in factors)
        {
            // Dodajemy wykładnik do stopnia; checked zgłosi przepełnienie zamiast cicho się przekręcić.
            degree = checked(degree + exponent);
            // Symbol wchodzi do skrótu.
            hash.Add(symbol);
            // Wykładnik też wchodzi do skrótu.
            hash.Add(exponent);
        }

        // Zapisujemy stopień.
        Degree = degree;
        // Zapisujemy gotowy skrót.
        _hashCode = hash.ToHashCode();
    }

    /// <summary>The empty product (constant 1).</summary>
    // Jednomian 1: pusty iloczyn.
    public static Monomial One { get; } = new([]);

    /// <summary>Factors sorted by <see cref="SymbolOrder"/>; every exponent is positive.</summary>
    // Czynniki tylko do odczytu (na zewnątrz nie da się ich zmienić).
    public IReadOnlyList<(Symbol Symbol, int Exponent)> Factors => _factors;

    /// <summary>Total degree: the sum of all exponents (0 for <see cref="One"/>).</summary>
    // Stopień całkowity: suma wykładników.
    public int Degree { get; }

    /// <summary>True for the empty product.</summary>
    // Czy to jednomian 1 (brak czynników).
    public bool IsOne => _factors.IsEmpty;

    /// <summary><paramref name="symbol"/>^<paramref name="exponent"/>; exponent 0 gives <see cref="One"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The exponent is negative.</exception>
    // Tworzy symbol w potędze, np. G1² (domyślnie w potędze 1).
    public static Monomial Of(Symbol symbol, int exponent = 1)
    {
        // Symbol nie może być null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Wykładnik nie może być ujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        // Wykładnik 0 daje 1, inaczej jednomian z jednym czynnikiem.
        return exponent == 0 ? One : new Monomial([(symbol, exponent)]);
    }

    /// <summary>Product of the given powers; repeated symbols are combined, zero exponents dropped.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An exponent is negative.</exception>
    // Tworzy jednomian z listy potęg; ten sam symbol może wystąpić kilka razy.
    public static Monomial FromFactors(IEnumerable<(Symbol Symbol, int Exponent)> factors)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(factors);
        // Słownik posortowany po kolejności symboli: symbol → łączny wykładnik.
        var exponents = new SortedDictionary<Symbol, int>(SymbolOrder.Comparer);
        // Przechodzimy po podanych potęgach.
        foreach ((Symbol symbol, int exponent) in factors)
        {
            // Każdy symbol musi istnieć.
            ArgumentNullException.ThrowIfNull(symbol, nameof(factors));
            // Każdy wykładnik musi być nieujemny.
            ArgumentOutOfRangeException.ThrowIfNegative(exponent, nameof(factors));
            // Dodajemy wykładnik do już zebranego dla tego symbolu (G1·G1 = G1²).
            exponents[symbol] = checked(exponents.GetValueOrDefault(symbol) + exponent);
        }

        // Tworzymy jednomian z czynników o dodatnim wykładniku (zera pomijamy).
        return new Monomial([.. exponents.Where(e => e.Value > 0).Select(e => (e.Key, e.Value))]);
    }

    /// <summary>Exponent of <paramref name="symbol"/>; 0 when it does not occur.</summary>
    // Wykładnik danego symbolu w jednomianie.
    public int DegreeOf(Symbol symbol)
    {
        // Przeglądamy czynniki.
        foreach ((Symbol s, int exponent) in _factors)
        {
            // Znaleźliśmy szukany symbol.
            if (s == symbol)
            {
                // Zwracamy jego wykładnik.
                return exponent;
            }
        }

        // Symbolu nie ma, więc wykładnik to 0.
        return 0;
    }

    /// <summary>Product: exponents of equal symbols add up.</summary>
    // Mnożenie jednomianów: wykładniki tych samych symboli się dodają.
    public static Monomial operator *(Monomial left, Monomial right)
    {
        // Lewy czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // 1 · x = x.
        if (left.IsOne)
        {
            // Zwracamy prawy czynnik bez liczenia.
            return right;
        }

        // x · 1 = x.
        if (right.IsOne)
        {
            // Zwracamy lewy czynnik.
            return left;
        }

        // Budowniczy wyniku z miejscem na wszystkie czynniki obu jednomianów.
        var result = ImmutableArray.CreateBuilder<(Symbol, int)>(left._factors.Length + right._factors.Length);
        // Indeks w lewym jednomianie.
        int i = 0;
        // Indeks w prawym jednomianie.
        int j = 0;
        // Scalamy dwie posortowane listy (jak w sortowaniu przez scalanie), dopóki w którejś zostały czynniki.
        while (i < left._factors.Length || j < right._factors.Length)
        {
            // Który symbol jest pierwszy: lewa lista skończona → prawy, prawa skończona → lewy, inaczej porównujemy symbole.
            int order = i == left._factors.Length ? 1
                : j == right._factors.Length ? -1
                : SymbolOrder.Comparer.Compare(left._factors[i].Symbol, right._factors[j].Symbol);
            // Symbol z lewej jest wcześniej.
            if (order < 0)
            {
                // Przepisujemy go z lewej i przesuwamy lewy indeks.
                result.Add(left._factors[i++]);
            }
            // Symbol z prawej jest wcześniej.
            else if (order > 0)
            {
                // Przepisujemy go z prawej i przesuwamy prawy indeks.
                result.Add(right._factors[j++]);
            }
            // Ten sam symbol po obu stronach.
            else
            {
                // Wpisujemy go raz z sumą wykładników i przesuwamy oba indeksy.
                result.Add((left._factors[i].Symbol, checked(left._factors[i++].Exponent + right._factors[j++].Exponent)));
            }
        }

        // Tworzymy jednomian z gotowej, posortowanej listy.
        return new Monomial(result.DrainToImmutable());
    }

    /// <summary>
    /// this / <paramref name="divisor"/> when every exponent of the divisor is at most the exponent here;
    /// otherwise false (the quotient would not be a monomial).
    /// </summary>
    // Dzielenie jednomianów; udaje się, gdy dzielnik „mieści się” w tym jednomianie.
    public bool TryDivide(Monomial divisor, [NotNullWhen(true)] out Monomial? quotient)
    {
        // Dzielnik nie może być null.
        ArgumentNullException.ThrowIfNull(divisor);
        // Na razie brak wyniku.
        quotient = null;
        // Budowniczy czynników ilorazu.
        var result = ImmutableArray.CreateBuilder<(Symbol, int)>(_factors.Length);
        // Indeks w czynnikach dzielnika.
        int j = 0;
        // Przechodzimy po czynnikach dzielnej.
        foreach ((Symbol symbol, int exponent) in _factors)
        {
            // Ile tego symbolu zostanie po dzieleniu.
            int remaining = exponent;
            // Jeśli dzielnik ma ten sam symbol (obie listy są posortowane tak samo)…
            if (j < divisor._factors.Length && divisor._factors[j].Symbol == symbol)
            {
                // …odejmujemy jego wykładnik i przechodzimy do następnego czynnika dzielnika.
                remaining -= divisor._factors[j++].Exponent;
                // Wykładnik ujemny oznacza, że wynik nie byłby jednomianem.
                if (remaining < 0)
                {
                    // Dzielenie się nie udaje.
                    return false;
                }
            }

            // Symbol, który został, trafia do wyniku.
            if (remaining > 0)
            {
                // Dopisujemy go z pozostałym wykładnikiem.
                result.Add((symbol, remaining));
            }
        }

        // A divisor symbol that does not occur here stops j (both lists are sorted the same way).
        // Dzielnik ma symbol, którego tu nie ma.
        if (j < divisor._factors.Length)
        {
            // Wtedy dzielenie też się nie udaje.
            return false;
        }

        // Tworzymy iloraz.
        quotient = new Monomial(result.DrainToImmutable());
        // Dzielenie się udało.
        return true;
    }

    /// <summary>Greatest common divisor: common symbols with the smaller exponent.</summary>
    // NWD jednomianów: wspólne symbole z mniejszym wykładnikiem, np. NWD(G1²H1, G1H1²) = G1H1.
    public static Monomial Gcd(Monomial a, Monomial b)
    {
        // Pierwszy argument nie może być null.
        ArgumentNullException.ThrowIfNull(a);
        // Drugi argument nie może być null.
        ArgumentNullException.ThrowIfNull(b);
        // Budowniczy wyniku.
        var result = ImmutableArray.CreateBuilder<(Symbol, int)>();
        // Przechodzimy po czynnikach pierwszego jednomianu.
        foreach ((Symbol symbol, int exponent) in a._factors)
        {
            // Wspólny wykładnik to mniejszy z dwóch.
            int common = Math.Min(exponent, b.DegreeOf(symbol));
            // Symbol jest w obu jednomianach.
            if (common > 0)
            {
                // Dopisujemy go do NWD.
                result.Add((symbol, common));
            }
        }

        // Tworzymy jednomian NWD.
        return new Monomial(result.ToImmutable());
    }

    /// <inheritdoc />
    // Porządek jednomianów: najpierw stopień, potem słownikowo po symbolach.
    public int CompareTo(Monomial? other)
    {
        // Każdy obiekt jest „większy” od null.
        if (other is null)
        {
            // Zwracamy 1.
            return 1;
        }

        // Najpierw porównujemy stopnie.
        int result = Degree.CompareTo(other.Degree);
        // Różne stopnie rozstrzygają.
        if (result != 0)
        {
            // Zwracamy wynik porównania stopni.
            return result;
        }

        // Same degree: compare as words of symbols, e.g. G1G1H1 vs G1G2H1.
        // Ten sam stopień: porównujemy czynnik po czynniku jak słowa.
        for (int i = 0; i < _factors.Length && i < other._factors.Length; i++)
        {
            // Bieżący czynnik tego jednomianu.
            (Symbol x, int xExponent) = _factors[i];
            // Bieżący czynnik drugiego jednomianu.
            (Symbol y, int yExponent) = other._factors[i];
            // Porównujemy symbole.
            result = SymbolOrder.Comparer.Compare(x, y);
            // Różne symbole rozstrzygają.
            if (result != 0)
            {
                // Zwracamy wynik porównania symboli.
                return result;
            }

            // Ten sam symbol, ale różne wykładniki.
            if (xExponent != yExponent)
            {
                // The word with more copies of the shared symbol has it where the other has a later symbol.
                // Więcej kopii symbolu oznacza wcześniejsze miejsce w porządku (G1² < G1G2).
                return yExponent.CompareTo(xExponent);
            }
        }

        // Equal degree and equal prefix: the factor lists are equal.
        // Wszystko równe: jednomiany są równe.
        return 0;
    }

    /// <inheritdoc />
    // Równość: ten sam obiekt albo ten sam skrót i te same czynniki.
    public bool Equals(Monomial? other) =>
        other is not null && (ReferenceEquals(this, other) || (_hashCode == other._hashCode && _factors.SequenceEqual(other._factors)));

    /// <inheritdoc />
    // Równość z dowolnym obiektem: rzutujemy na Monomial (inny typ daje null, czyli fałsz).
    public override bool Equals(object? obj) => Equals(obj as Monomial);

    /// <inheritdoc />
    // Skrót policzony w konstruktorze.
    public override int GetHashCode() => _hashCode;

    /// <summary>Value equality.</summary>
    // Operator == z obsługą null po obu stronach.
    public static bool operator ==(Monomial? left, Monomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Value inequality.</summary>
    // Operator != to zaprzeczenie ==.
    public static bool operator !=(Monomial? left, Monomial? right) => !(left == right);

    /// <summary>Diagnostic text such as <c>G1^2*H1</c>; <c>1</c> for <see cref="One"/>.</summary>
    // Tekst diagnostyczny, np. "G1^2*H1".
    public override string ToString()
    {
        // Jednomian 1.
        if (IsOne)
        {
            // Zwracamy "1".
            return "1";
        }

        // Budowniczy tekstu.
        var text = new StringBuilder();
        // Przechodzimy po czynnikach.
        foreach ((Symbol symbol, int exponent) in _factors)
        {
            // Przed każdym czynnikiem oprócz pierwszego…
            if (text.Length > 0)
            {
                // …wstawiamy znak mnożenia.
                text.Append('*');
            }

            // Nazwa symbolu.
            text.Append(symbol.Name);
            // Wykładnik większy od 1…
            if (exponent > 1)
            {
                // …dopisujemy jako ^n.
                text.Append('^').Append(exponent);
            }
        }

        // Zwracamy gotowy tekst.
        return text.ToString();
    }
}
