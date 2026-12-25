// Biblioteki: ułamki dokładne i wielomiany.
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// A fraction of polynomials in <c>s</c> that is deliberately not reduced, so that a factor that cancels between
/// blocks stays visible. Sums use the least common denominator, so a shared denominator is not a "cancellation".
/// </summary>
// Ułamek wielomianów bez skracania (do wykrycia czynnika skróconego).
internal readonly record struct UnreducedFraction(UnivariatePolynomial Numerator, UnivariatePolynomial Denominator)
{
    // Wielomian 1.
    private static readonly UnivariatePolynomial One = UnivariatePolynomial.FromCoefficients([BigRational.One]);

    // Stała jako ułamek.
    public static UnreducedFraction Constant(BigRational value) => new(UnivariatePolynomial.FromCoefficients([value]), One);

    // Funkcja wymierna jako ułamek.
    public static UnreducedFraction Of(RationalFunction function) => new(
        UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S),
        UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S));

    // Iloczyn ułamków bez skracania.
    public UnreducedFraction Times(UnreducedFraction other) => new(Numerator * other.Numerator, Denominator * other.Denominator);

    // Suma ułamków na najmniejszym wspólnym mianowniku.
    public UnreducedFraction Plus(UnreducedFraction other)
    {
        // NWW mianowników.
        UnivariatePolynomial common = Lcm(Denominator, other.Denominator);
        // Licznik lewego po rozszerzeniu.
        UnivariatePolynomial left = Numerator * common.DivideWithRemainder(Denominator, out _);
        // Licznik prawego po rozszerzeniu.
        UnivariatePolynomial right = other.Numerator * common.DivideWithRemainder(other.Denominator, out _);
        // Suma liczników nad wspólnym mianownikiem.
        return new UnreducedFraction(left - (right * new BigRational(-1)), common);
    }

    // Najmniejsza wspólna wielokrotność wielomianów.
    public static UnivariatePolynomial Lcm(UnivariatePolynomial a, UnivariatePolynomial b)
    {
        // NWD.
        UnivariatePolynomial gcd = UnivariatePolynomial.Gcd(a, b);
        // a·b/NWD.
        return (a * b).DivideWithRemainder(gcd, out _);
    }

    /// <summary>The polynomial with every block symbol replaced by its value (unreduced); null when a symbol has no value.</summary>
    // Podstawia ułamki za symbole wielomianu (brak, gdy jakiegoś symbolu nie ma).
    public static UnreducedFraction? Evaluate(Polynomial polynomial, IReadOnlyDictionary<Symbol, UnreducedFraction> values)
    {
        // Suma na start zero.
        UnreducedFraction total = Constant(BigRational.Zero);
        // Dla każdego składnika.
        foreach ((Monomial monomial, BigRational coefficient) in polynomial.Terms)
        {
            // Składnik zaczyna się od współczynnika.
            UnreducedFraction term = Constant(coefficient);
            // Dla każdego symbolu.
            foreach ((Symbol symbol, int exponent) in monomial.Factors)
            {
                // Symbol bez wartości.
                if (!values.TryGetValue(symbol, out UnreducedFraction value))
                {
                    // Nie da się podstawić.
                    return null;
                }

                // Potęga przez kolejne mnożenia.
                for (int i = 0; i < exponent; i++)
                {
                    // Mnożymy przez wartość.
                    term = term.Times(value);
                }
            }

            // Dodajemy składnik.
            total = total.Plus(term);
        }

        // Wynik.
        return total;
    }
}
