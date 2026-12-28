// Biblioteki: kolekcje współbieżne i niezmienne, duże liczby całkowite i wyświetlanie wzorów.
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra.Display;

// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A polynomial as it is written in a textbook before a partial-fraction expansion (LAL-004): the leading coefficient
/// in front and monic factors, e.g. 3s + 1 = 3(s + 1/3). Factors without rational roots are split further:
/// a quadratic one into its exact roots (irrational real ones p ± q√d or a complex pair σ ± jω, by <see cref="QuadraticRoots"/>),
/// a quartic one into two rational quadratics when it splits (s⁴ + 4 = (s² − 2s + 2)(s² + 2s + 2)). What cannot be written
/// exactly (for example s³ + s + 1) stays as one factor of kind <see cref="ExactFactorKind.Approximate"/>, so
/// <see cref="IsExact"/> is false and the result must be marked as approximate.
/// </summary>
// Rozkład wielomianu jak w podręczniku przed rozkładem na ułamki proste: stała razy unormowane czynniki, np. 3(s + 1/3).
public sealed class ExactFactorization
{
    // Granica szukania dzielników (żeby nie liczyć w nieskończoność dla wielkich liczb).
    private const long DivisorSearchLimit = 1_000_000_000_000;

    // Prywatny konstruktor: obiekt tworzy tylko metoda Of.
    private ExactFactorization(BigRational constant, ImmutableArray<ExactFactor> factors)
    {
        // Zapamiętujemy stałą.
        Constant = constant;
        // Zapamiętujemy czynniki.
        Factors = factors;
    }

    /// <summary>The constant in front: the leading coefficient of the polynomial.</summary>
    // Stała przed iloczynem: współczynnik wiodący wielomianu.
    public BigRational Constant { get; }

    /// <summary>The monic factors: rational roots first (the larger root first), then irrational real pairs, complex pairs and approximate factors.</summary>
    // Unormowane czynniki: wymierne, niewymierne rzeczywiste, zespolone, przybliżone.
    public ImmutableArray<ExactFactor> Factors { get; }

    /// <summary>False when some factor has only approximate roots.</summary>
    // Fałsz, gdy któryś czynnik ma tylko pierwiastki przybliżone.
    public bool IsExact => Factors.All(factor => factor.IsExact);

    /// <summary>Factors <paramref name="polynomial"/>.</summary>
    /// <exception cref="ArgumentException">The polynomial is zero.</exception>
    // Rozkłada wielomian.
    public static ExactFactorization Of(UnivariatePolynomial polynomial)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Rozkład już policzony (wynik jest niezmienny)…
        if (Cache.TryGetValue(polynomial, out ExactFactorization? known))
        {
            // …zwracamy go.
            return known;
        }

        // Pamięć pełna…
        if (Cache.Count >= CacheSize)
        {
            // …czyścimy ją.
            Cache.Clear();
        }

        // Liczymy i zapamiętujemy.
        return Cache[polynomial] = Compute(polynomial);
    }

    // Ile rozkładów pamiętamy (wybór metody, residua i sprawdzenia rozkładają ten sam mianownik).
    private const int CacheSize = 256;

    // Policzone rozkłady.
    private static readonly ConcurrentDictionary<UnivariatePolynomial, ExactFactorization> Cache = new();

    // Rozkład bez pamięci.
    private static ExactFactorization Compute(UnivariatePolynomial polynomial)
    {
        // Najpierw rozkład nad liczbami wymiernymi.
        FactoredPolynomial rational = FactoredPolynomial.Of(polynomial);
        // Znalezione czynniki z rangą rodzaju i numerem (do sortowania).
        List<(int Rank, int Index, ExactFactor Factor)> found = [];
        // Dla każdego czynnika wymiernego…
        foreach (PolynomialFactor factor in rational.Factors)
        {
            // …jego wersja unormowana…
            UnivariatePolynomial monic = factor.Polynomial.Monic();
            // …czynnik stopnia 4 próbujemy rozbić na dwa kwadratowe…
            foreach (UnivariatePolynomial part in factor.Polynomial.Degree == 4 ? SplitQuartic(factor.Polynomial) : [monic])
            {
                // …ustalamy rodzaj pierwiastków…
                ExactFactor classified = Classify(part.Monic(), factor.Power);
                // …i dodajemy.
                found.Add(((int)classified.Kind, found.Count, classified));
            }
        }

        // Sortujemy: najpierw według rodzaju, potem w kolejności znalezienia.
        ImmutableArray<ExactFactor> factors = [.. found.OrderBy(item => item.Rank).ThenBy(item => item.Index).Select(item => item.Factor)];
        // Wynik ze stałą = współczynnik wiodący.
        return new ExactFactorization(polynomial.LeadingCoefficient, factors);
    }

    /// <summary>Multiplies everything out again (an approximate factor is multiplied as its monic polynomial).</summary>
    // Wymnaża czynniki z powrotem (sprawdzenie rozkładu).
    public UnivariatePolynomial Expand() =>
        Factors.Aggregate(UnivariatePolynomial.FromCoefficients([Constant]), (acc, factor) => acc * factor.Polynomial.Pow(factor.Power));

    /// <summary>The product as a display tree: <c>3(s + 1/3)</c>, <c>(s + 2)²(s² + 4s + 13)</c>; a negative constant as a minus before the product.</summary>
    /// <param name="variable">The symbol of the variable (usually <c>s</c>).</param>
    // Iloczyn jako drzewo wzoru.
    public MathNode ToMathNode(Symbol variable)
    {
        // Zmienna nie może być null.
        ArgumentNullException.ThrowIfNull(variable);
        // Lista części iloczynu.
        List<MathNode> parts = [];
        // Wartość bezwzględna stałej.
        BigRational magnitude = Constant.Abs();
        // Stała różna od 1 (albo brak czynników)…
        if (magnitude != BigRational.One || Factors.IsEmpty)
        {
            // …idzie na początek.
            parts.Add(new MathNode.Number(magnitude));
        }

        // Dla każdego czynnika…
        foreach (ExactFactor factor in Factors)
        {
            // …wzór czynnika…
            MathNode inner = DisplayBuilder.FromPolynomial(factor.Polynomial.ToPolynomial(variable));
            // …czy to samo s (bez nawiasu)…
            bool bare = factor.Polynomial.Degree == 1 && factor.Polynomial.Coefficients[1].IsZero;
            // …czy jest jedynym czynnikiem (też bez nawiasu)…
            bool alone = Factors.Length == 1 && factor.Power == 1 && magnitude == BigRational.One;
            // …inaczej w nawiasie…
            MathNode node = bare || alone ? inner : new MathNode.Group(inner);
            // …z potęgą, gdy większa od 1.
            parts.Add(factor.Power == 1 ? node : new MathNode.Power(node, new MathNode.Number(factor.Power)));
        }

        // Jedna część to ona sama, kilka to iloczyn.
        MathNode product = parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts);
        // Ujemna stała: minus przed iloczynem.
        return Constant.Sign < 0 ? MathNode.Negate(product) : product;
    }

    // Ustala rodzaj pierwiastków czynnika unormowanego.
    private static ExactFactor Classify(UnivariatePolynomial monic, int power)
    {
        // Wybór według stopnia.
        switch (monic.Degree)
        {
            // Stopień 1…
            case 1:
                // …pierwiastek wymierny −b.
                return new ExactFactor(monic, power, ExactFactorKind.RationalRoot, [new ExactComplex(new QuadraticSurd(-monic.Coefficients[1]), QuadraticSurd.Zero)], []);
            // Stopień 2…
            case 2:
                // …pierwiastki ze wzoru kwadratowego…
                QuadraticRoots roots = QuadraticRoots.Of(monic);
                // …zespolone, dwa wymierne albo niewymierne rzeczywiste.
                return new ExactFactor(
                    monic,
                    power,
                    roots.Kind == QuadraticRootsKind.Complex ? ExactFactorKind.ComplexPair : roots.Kind == QuadraticRootsKind.TwoReal && roots.Roots.All(root => root.Real.IsRational) ? ExactFactorKind.RationalRoot : ExactFactorKind.IrrationalRealRoots,
                    roots.Roots,
                    []);
            // Stopień 3 i wyżej…
            default:
                // …tylko pierwiastki przybliżone (każdy powtórzony według krotności).
                return new ExactFactor(monic, power, ExactFactorKind.Approximate, [], [.. RootFinder.Roots(monic).SelectMany(root => Enumerable.Repeat(root.Value, root.Multiplicity))]);
        }
    }

    // A quartic without rational roots split into two quadratics with rational coefficients, or itself when it does not split.
    // Wielomian stopnia 4 bez pierwiastków wymiernych rozbity na dwa kwadratowe, albo on sam.
    private static IEnumerable<UnivariatePolynomial> SplitQuartic(UnivariatePolynomial quartic)
    {
        // Współczynniki całkowite.
        ImmutableArray<BigInteger> coefficients = quartic.ToIntegerCoefficients(out _);
        // Współczynnik wiodący.
        BigInteger lead = coefficients[0];
        // Wyraz wolny.
        BigInteger constant = coefficients[4];
        // Współczynnik przy s³.
        BigRational a3 = new(coefficients[1]);
        // Współczynnik przy s².
        BigRational a2 = new(coefficients[2]);
        // Współczynnik przy s.
        BigRational a1 = new(coefficients[3]);
        // Zerowy wyraz wolny albo za duże liczby…
        if (constant.IsZero || BigInteger.Abs(constant) > DivisorSearchLimit || BigInteger.Abs(lead) > DivisorSearchLimit)
        {
            // …nie rozbijamy.
            return [quartic];
        }

        // Dla każdego dzielnika współczynnika wiodącego…
        foreach (BigInteger l1 in Divisors(BigInteger.Abs(lead)))
        {
            // …drugi współczynnik wiodący…
            BigInteger l2 = lead / l1;
            // …dla każdego dzielnika wyrazu wolnego (z oboma znakami)…
            foreach (BigInteger c1 in Divisors(BigInteger.Abs(constant)).SelectMany(d => new[] { d, -d }))
            {
                // …drugi wyraz wolny…
                BigInteger c2 = constant / c1;
                // …dla każdej możliwej wartości p1…
                foreach (BigRational p1 in CandidatesForP1(new BigRational(l1), new BigRational(l2), new BigRational(c1), new BigRational(c2), a3, a2, a1))
                {
                    // …wyliczamy p2 ze współczynnika przy s³…
                    BigRational p2 = (a3 - (new BigRational(l2) * p1)) / new BigRational(l1);
                    // …pierwszy czynnik kwadratowy…
                    UnivariatePolynomial first = UnivariatePolynomial.FromCoefficients([new BigRational(l1), p1, new BigRational(c1)]);
                    // …drugi czynnik kwadratowy…
                    UnivariatePolynomial second = UnivariatePolynomial.FromCoefficients([new BigRational(l2), p2, new BigRational(c2)]);
                    // …gdy oba są kwadratowe i iloczyn się zgadza…
                    if (first.Degree == 2 && second.Degree == 2 && (first * second) == quartic)
                    {
                        // …mamy rozkład.
                        return [first, second];
                    }
                }
            }
        }

        // Nie udało się: wielomian zostaje w całości.
        return [quartic];
    }

    // The coefficient p1 of s in the first quadratic factor, from the s and s² coefficients of the product.
    // Kandydaci na współczynnik p1 przy s w pierwszym czynniku (z równań na współczynniki iloczynu).
    private static IEnumerable<BigRational> CandidatesForP1(
        BigRational l1,
        BigRational l2,
        BigRational c1,
        BigRational c2,
        BigRational a3,
        BigRational a2,
        BigRational a1)
    {
        // Współczynnik przy p1 w równaniu dla s.
        BigRational k = c2 - (c1 * l2 / l1);
        // Prawa strona tego równania.
        BigRational right = a1 - (c1 * a3 / l1);
        // Równanie liniowe ma jedno rozwiązanie…
        if (!k.IsZero)
        {
            // …zwracamy je…
            yield return right / k;
            // …i kończymy.
            yield break;
        }

        // Sprzeczne równanie 0 = coś…
        if (!right.IsZero)
        {
            // …brak kandydatów.
            yield break;
        }

        // The s coefficient says nothing: use the s² coefficient, l1c2 + l2c1 + p1·p2 = a2 with p2 = (a3 − l2p1)/l1.
        // Reszta równania dla s².
        BigRational rest = a2 - (l1 * c2) - (l2 * c1);
        // Równanie kwadratowe na p1.
        QuadraticRoots roots = QuadraticRoots.Of(-l2 / l1, a3 / l1, -rest);
        // Dla każdego pierwiastka…
        foreach (ExactComplex root in roots.Roots)
        {
            // …rzeczywistego i wymiernego…
            if (root.IsReal && root.Real.IsRational)
            {
                // …zwracamy go.
                yield return root.Real.Rational;
            }
        }
    }

    // Wszystkie dodatnie dzielniki liczby.
    private static IEnumerable<BigInteger> Divisors(BigInteger n)
    {
        // Lista dzielników.
        List<BigInteger> result = [];
        // Sprawdzamy i od 1 do √n.
        for (BigInteger i = 1; i * i <= n; i++)
        {
            // i dzieli n…
            if ((n % i).IsZero)
            {
                // …dodajemy i…
                result.Add(i);
                // …i, gdy to inna liczba…
                if (i * i != n)
                {
                    // …także n/i.
                    result.Add(n / i);
                }
            }
        }

        // Lista dzielników.
        return result;
    }
}
