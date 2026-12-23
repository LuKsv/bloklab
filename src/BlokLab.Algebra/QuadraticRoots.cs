// Biblioteki: kolekcje niezmienne i duże liczby całkowite.
using System.Collections.Immutable;
using System.Numerics;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// The exact roots of a·s² + b·s + c (LAL-003): the discriminant Δ = b² − 4ac, √|Δ| simplified (√72 = 6√2), and the roots
/// as <see cref="ExactComplex"/>. Real roots are rational or of the form p + q√d; complex ones are σ ± jω with an exact ω.
/// </summary>
// Dokładne pierwiastki trójmianu a·s² + b·s + c razem z wyróżnikiem Δ (do kroków rozwiązania).
public sealed class QuadraticRoots
{
    // Prywatny konstruktor: obiekt tworzy tylko metoda Of, która wszystko policzy.
    private QuadraticRoots(
        BigRational a,
        BigRational b,
        BigRational c,
        BigRational discriminant,
        QuadraticRootsKind kind,
        QuadraticSurd sqrtOfAbsoluteDiscriminant,
        ImmutableArray<ExactComplex> roots)
    {
        // Zapisujemy współczynnik a.
        A = a;
        // Zapisujemy współczynnik b.
        B = b;
        // Zapisujemy współczynnik c.
        C = c;
        // Zapisujemy wyróżnik Δ.
        Discriminant = discriminant;
        // Zapisujemy rodzaj pierwiastków.
        Kind = kind;
        // Zapisujemy uproszczony pierwiastek z |Δ|.
        SqrtOfAbsoluteDiscriminant = sqrtOfAbsoluteDiscriminant;
        // Zapisujemy listę pierwiastków.
        Roots = roots;
    }

    /// <summary>The coefficient of s² (not zero).</summary>
    // Współczynnik przy s² (nigdy zero).
    public BigRational A { get; }

    /// <summary>The coefficient of s.</summary>
    // Współczynnik przy s.
    public BigRational B { get; }

    /// <summary>The constant term.</summary>
    // Wyraz wolny.
    public BigRational C { get; }

    /// <summary>The discriminant Δ = b² − 4ac.</summary>
    // Wyróżnik Δ = b² − 4ac.
    public BigRational Discriminant { get; }

    /// <summary>Two real roots, a double one or a complex pair.</summary>
    // Rodzaj: dwa rzeczywiste, podwójny albo para zespolona.
    public QuadraticRootsKind Kind { get; }

    /// <summary>√|Δ|, simplified, e.g. 6√2 for Δ = ±72.</summary>
    // √|Δ| w postaci uproszczonej, np. 6√2 dla Δ = 72.
    public QuadraticSurd SqrtOfAbsoluteDiscriminant { get; }

    /// <summary>
    /// The roots: two real roots in ascending order; one root for a double root (with multiplicity 2, listed once);
    /// for a complex pair the root with the positive imaginary part first, then its conjugate.
    /// </summary>
    // Pierwiastki: rzeczywiste rosnąco, podwójny raz, para zespolona od tego z dodatnią częścią urojoną.
    public ImmutableArray<ExactComplex> Roots { get; }

    /// <summary>The real part σ = −b/(2a), the same for both roots of a complex pair.</summary>
    // Część rzeczywista σ = −b/(2a), wspólna dla pary zespolonej.
    public BigRational Sigma => -B / (2 * A);

    /// <summary>The frequency ω = √(−Δ)/(2|a|) of a complex pair (positive); zero when the roots are real.</summary>
    // Pulsacja ω = √(−Δ)/(2|a|) dla pary zespolonej, zero dla pierwiastków rzeczywistych.
    public QuadraticSurd Omega => Kind == QuadraticRootsKind.Complex ? SqrtOfAbsoluteDiscriminant / new QuadraticSurd(2 * A.Abs()) : QuadraticSurd.Zero;

    /// <summary>The discriminant written out for the solution, e.g. <c>Δ = b² − 4ac = 4² − 4·1·13 = −36</c>.</summary>
    // Tekst kroku z wyróżnikiem, np. „Δ = b² − 4ac = 4² − 4·1·13 = −36”.
    public string DiscriminantStep =>
        $"Δ = b² − 4ac = {Show(B)}² − 4·{Show(A)}·{Show(C)} = {Discriminant}";

    /// <summary>Finds the roots of a·s² + b·s + c exactly.</summary>
    /// <exception cref="ArgumentException">a is zero (the polynomial is not quadratic).</exception>
    // Liczy dokładne pierwiastki trójmianu a·s² + b·s + c.
    public static QuadraticRoots Of(BigRational a, BigRational b, BigRational c)
    {
        // Przy a = 0 to nie jest trójmian kwadratowy.
        if (a.IsZero)
        {
            // Zgłaszamy błędny argument.
            throw new ArgumentException("The coefficient of s² must not be zero.", nameof(a));
        }

        // Wyróżnik Δ = b² − 4ac.
        BigRational delta = (b * b) - (4 * a * c);
        // Uproszczony pierwiastek z |Δ|.
        QuadraticSurd root = QuadraticSurd.Sqrt(delta.Abs());
        // Mianownik wzoru 2a.
        BigRational twoA = 2 * a;
        // Część wspólna pierwiastków −b/(2a).
        QuadraticSurd sigma = new(-b / twoA);

        // Δ = 0: jeden pierwiastek podwójny.
        if (delta.IsZero)
        {
            // Zwracamy wynik z jednym pierwiastkiem −b/(2a).
            return new QuadraticRoots(a, b, c, delta, QuadraticRootsKind.Double, root, [sigma]);
        }

        // (−b ± √Δ)/(2a): a negative 2a swaps the order of the two values.
        // Połowa rozstępu: √|Δ|/|2a|; wartość bezwzględna pilnuje kolejności pierwiastków przy ujemnym a.
        QuadraticSurd half = root / new QuadraticSurd(twoA.Abs());
        // Δ < 0: para zespolona σ ± jω.
        if (delta.Sign < 0)
        {
            // Zwracamy wynik z parą sprzężoną (najpierw +jω, potem −jω).
            return new QuadraticRoots(
                a,
                b,
                c,
                delta,
                QuadraticRootsKind.Complex,
                root,
                [new ExactComplex(sigma, half), new ExactComplex(sigma, -half)]);
        }

        // Δ > 0: dwa pierwiastki rzeczywiste, mniejszy pierwszy.
        return new QuadraticRoots(
            a,
            b,
            c,
            delta,
            QuadraticRootsKind.TwoReal,
            root,
            [new ExactComplex(sigma - half, QuadraticSurd.Zero), new ExactComplex(sigma + half, QuadraticSurd.Zero)]);
    }

    /// <summary>Finds the roots of a polynomial of degree 2 given as <paramref name="polynomial"/>.</summary>
    /// <exception cref="ArgumentException">The polynomial is not of degree 2.</exception>
    // Liczy pierwiastki wielomianu jednej zmiennej stopnia 2.
    public static QuadraticRoots Of(Numeric.UnivariatePolynomial polynomial)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomian musi mieć stopień dokładnie 2.
        if (polynomial.Degree != 2)
        {
            // Zgłaszamy błędny argument.
            throw new ArgumentException("The polynomial must have degree 2.", nameof(polynomial));
        }

        // Współczynniki od najwyższej potęgi: a, b, c.
        return Of(polynomial.Coefficients[0], polynomial.Coefficients[1], polynomial.Coefficients[2]);
    }

    // Liczba ujemna w nawiasie, żeby wzór był czytelny, np. 4·1·(−3).
    private static string Show(BigRational value) => value.Sign < 0 ? $"({value})" : value.ToString();
}
