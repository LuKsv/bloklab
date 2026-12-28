// Biblioteki: kolekcje współbieżne i niezmienne, liczby zespolone i wyświetlanie wzorów.
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra.Display;

// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A polynomial written as a product over the rationals: a constant, linear factors of its rational roots (with powers)
/// and the rest as factors without rational roots, for example <c>s(s + 1)(s + 2)</c> or <c>(s + 1)²(s² + 2s + 5)</c>.
/// Every factor has integer coefficients without a common divisor and a positive leading coefficient; the constant takes the rest.
/// </summary>
// Wielomian rozłożony na czynniki nad liczbami wymiernymi, np. (s + 1)²(s² + 2s + 5).
public sealed class FactoredPolynomial
{
    // Prywatny konstruktor: obiekt tworzy tylko metoda Of.
    private FactoredPolynomial(BigRational constant, ImmutableArray<PolynomialFactor> factors)
    {
        // Zapamiętujemy stałą przed iloczynem.
        Constant = constant;
        // Zapamiętujemy czynniki.
        Factors = factors;
    }

    /// <summary>The constant in front of the product.</summary>
    // Stała przed iloczynem.
    public BigRational Constant { get; }

    /// <summary>The factors: linear ones first (the larger root first), then by degree.</summary>
    // Czynniki: najpierw liniowe (większy pierwiastek pierwszy), potem według stopnia.
    public ImmutableArray<PolynomialFactor> Factors { get; }

    /// <summary>Factors a polynomial.</summary>
    /// <param name="polynomial">The polynomial, not zero.</param>
    /// <exception cref="ArgumentException">The polynomial is zero.</exception>
    // Rozkłada wielomian na czynniki.
    public static FactoredPolynomial Of(UnivariatePolynomial polynomial)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomianu zerowego…
        if (polynomial.IsZero)
        {
            // …nie da się rozłożyć: błąd.
            throw new ArgumentException("Wielomianu zerowego nie rozkłada się na czynniki.", nameof(polynomial));
        }

        // Rozkład już policzony (wynik jest niezmienny)…
        if (Cache.TryGetValue(polynomial, out FactoredPolynomial? known))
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

    // Ile rozkładów pamiętamy.
    private const int CacheSize = 256;

    // Policzone rozkłady.
    private static readonly ConcurrentDictionary<UnivariatePolynomial, FactoredPolynomial> Cache = new();

    // Rozkład bez pamięci.
    private static FactoredPolynomial Compute(UnivariatePolynomial polynomial)
    {

        // Znalezione czynniki z pierwiastkiem i informacją, czy są liniowe.
        List<(PolynomialFactor Factor, BigRational Root, bool Linear)> found = [];
        // Dla każdej części bez pierwiastków wielokrotnych (z jej krotnością)…
        foreach ((UnivariatePolynomial part, int multiplicity) in RootFinder.SquareFreeParts(polynomial))
        {
            // …reszta do rozkładu.
            UnivariatePolynomial rest = part;
            // Odrywamy pierwiastki wymierne…
            foreach (BigRational root in RootFinder.RationalRoots(ref rest))
            {
                // r = p/q gives the factor (q·s − p).
                // Pierwiastek p/q daje czynnik (q·s − p).
                UnivariatePolynomial linear = UnivariatePolynomial.FromCoefficients([root.Denominator, -root.Numerator]);
                // Dodajemy czynnik liniowy.
                found.Add((new PolynomialFactor(linear, multiplicity), root, true));
            }

            // Została reszta stopnia co najmniej 1…
            if (rest.Degree >= 1)
            {
                // …zapisujemy ją ze współczynnikami całkowitymi bez wspólnego dzielnika…
                UnivariatePolynomial primitive = UnivariatePolynomial.FromCoefficients(rest.ToIntegerCoefficients(out _).Select(c => new BigRational(c)));
                // …i dodajemy jako czynnik bez pierwiastków wymiernych.
                found.Add((new PolynomialFactor(primitive, multiplicity), BigRational.Zero, false));
            }
        }

        // Kolejność: liniowe malejąco po pierwiastku, potem pozostałe według stopnia i współczynników.
        ImmutableArray<PolynomialFactor> factors =
        [
            .. found.Where(item => item.Linear).OrderByDescending(item => item.Root).Select(item => item.Factor),
            .. found.Where(item => !item.Linear).Select(item => item.Factor)
                .OrderBy(factor => factor.Polynomial.Degree)
                .ThenBy(factor => factor.Polynomial, CoefficientOrder.Instance),
        ];
        // Iloczyn czynników (do wyliczenia stałej).
        UnivariatePolynomial product = factors.Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, factor) => acc * factor.Polynomial.Pow(factor.Power));
        // Stała = współczynnik wiodący wielomianu / współczynnik wiodący iloczynu.
        return new FactoredPolynomial(polynomial.LeadingCoefficient / product.LeadingCoefficient, factors);
    }

    /// <summary>Multiplies everything out again.</summary>
    // Wymnaża czynniki z powrotem (sprawdzenie rozkładu).
    public UnivariatePolynomial Expand() =>
        Factors.Aggregate(UnivariatePolynomial.FromCoefficients([Constant]), (acc, factor) => acc * factor.Polynomial.Pow(factor.Power));

    /// <summary>The product as a display tree: <c>s(s + 1)(s + 2)</c>, <c>(s + 1)²(s² + 2s + 5)</c>, a negative constant as a minus before the product.</summary>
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
        foreach (PolynomialFactor factor in Factors)
        {
            // …wzór czynnika…
            MathNode inner = DisplayBuilder.FromPolynomial(factor.Polynomial.ToPolynomial(variable));
            // …czy to samo s (bez nawiasu)…
            bool bare = factor.Polynomial.Degree == 1 && factor.Polynomial.Coefficients[1].IsZero && factor.Polynomial.Coefficients[0] == BigRational.One;
            // A lone factor needs no parentheses.
            // Jeden czynnik bez stałej i potęgi nie potrzebuje nawiasu.
            bool alone = Factors.Length == 1 && factor.Power == 1 && magnitude == BigRational.One;
            // Inaczej czynnik w nawiasie.
            MathNode node = bare || alone ? inner : new MathNode.Group(inner);
            // Dodajemy z potęgą, gdy większa od 1.
            parts.Add(factor.Power == 1 ? node : new MathNode.Power(node, new MathNode.Number(factor.Power)));
        }

        // Jedna część to ona sama, kilka to iloczyn.
        MathNode product = parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts);
        // Ujemna stała: minus przed iloczynem.
        return Constant.Sign < 0 ? MathNode.Negate(product) : product;
    }

    // Porównywarka wielomianów po kolejnych współczynnikach (stała kolejność czynników).
    private sealed class CoefficientOrder : IComparer<UnivariatePolynomial>
    {
        // Jedna wspólna instancja.
        public static CoefficientOrder Instance { get; } = new();

        // Porównuje dwa wielomiany.
        public int Compare(UnivariatePolynomial? x, UnivariatePolynomial? y)
        {
            // Przechodzimy po współczynnikach obu wielomianów.
            for (int i = 0; i < x!.Coefficients.Length && i < y!.Coefficients.Length; i++)
            {
                // Porównujemy współczynnik.
                int result = x.Coefficients[i].CompareTo(y.Coefficients[i]);
                // Pierwszy różny…
                if (result != 0)
                {
                    // …rozstrzyga.
                    return result;
                }
            }

            // Wszystkie równe.
            return 0;
        }
    }
}
