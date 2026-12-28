// Biblioteki: kolekcje niezmienne i liczby zespolone.
using System.Collections.Immutable;
using System.Numerics;

// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>
/// Roots of a polynomial with rational coefficients. The polynomial is first split exactly into parts without repeated
/// roots (Yun's algorithm), so multiplicities are exact; rational roots are found exactly (rational root theorem), the
/// rest by the Aberth–Ehrlich method (quadratics by the formula). Conjugate pairs come out exactly conjugate.
/// </summary>
// Szukanie pierwiastków wielomianu: krotności i pierwiastki wymierne dokładnie, reszta metodą Abertha–Ehrlicha.
public static class RootFinder
{
    // Najwięcej kroków iteracji.
    private const int MaximumIterations = 500;
    // Dokładność, przy której iteracja się zatrzymuje.
    private const double Tolerance = 1e-15;
    // Granica szukania dzielników przy pierwiastkach wymiernych.
    private const int DivisorSearchLimit = 1_000_000;

    /// <summary>All roots, sorted by real part and then by imaginary part.</summary>
    /// <param name="polynomial">The polynomial, not zero.</param>
    /// <returns>The roots with multiplicities; empty for a constant.</returns>
    /// <exception cref="ArgumentException">The polynomial is zero.</exception>
    // Wszystkie pierwiastki z krotnościami, posortowane po części rzeczywistej, potem urojonej.
    public static ImmutableArray<PolynomialRoot> Roots(UnivariatePolynomial polynomial)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomian zerowy…
        if (polynomial.IsZero)
        {
            // …nie ma skończonej listy pierwiastków: błąd.
            throw new ArgumentException("Wielomian zerowy ma każdą liczbę za pierwiastek.", nameof(polynomial));
        }

        // Lista wyników.
        List<PolynomialRoot> roots = [];
        // Dla każdej części bez pierwiastków wielokrotnych (z krotnością)…
        foreach ((UnivariatePolynomial part, int multiplicity) in SquareFreeParts(polynomial))
        {
            // …szukamy jej pierwiastków.
            RootsOfSquareFree(part, multiplicity, roots);
        }

        // Real parts that differ only by rounding noise count as equal, so conjugates and roots on a vertical line sort by imaginary part.
        // Części rzeczywiste zaokrąglone do 9 miejsc (szum zaokrągleń nie psuje kolejności), potem część urojona.
        return [.. roots.OrderBy(root => Math.Round(root.Value.Real, 9)).ThenBy(root => root.Value.Imaginary)];
    }

    // Yun's algorithm: p = Π part_i^i, the parts square-free and pairwise coprime.
    // Algorytm Yuna: wielomian = iloczyn części w kolejnych potęgach (krotność = numer potęgi).
    internal static List<(UnivariatePolynomial Part, int Multiplicity)> SquareFreeParts(UnivariatePolynomial polynomial)
    {
        // Lista części.
        List<(UnivariatePolynomial, int)> parts = [];
        // Pochodna wielomianu.
        UnivariatePolynomial derivative = polynomial.Derivative();
        // NWD wielomianu i pochodnej (zawiera pierwiastki wielokrotne).
        UnivariatePolynomial common = UnivariatePolynomial.Gcd(polynomial, derivative);
        // w = wielomian / NWD.
        UnivariatePolynomial w = polynomial.DivideWithRemainder(common, out _);
        // y = pochodna / NWD.
        UnivariatePolynomial y = derivative.DivideWithRemainder(common, out _);
        // Dopóki w nie jest stałą (numer = krotność)…
        for (int index = 1; w.Degree > 0; index++)
        {
            // …z = y − w′…
            UnivariatePolynomial z = y - w.Derivative();
            // …g = NWD(w, z) to część o tej krotności…
            UnivariatePolynomial g = UnivariatePolynomial.Gcd(w, z);
            // …niestała część…
            if (g.Degree > 0)
            {
                // …trafia na listę…
                parts.Add((g, index));
            }

            // …dzielimy w przez g…
            w = w.DivideWithRemainder(g, out _);
            // …i y = z / g.
            y = z.DivideWithRemainder(g, out _);
        }

        // Części z krotnościami.
        return parts;
    }

    // Pierwiastki części bez pierwiastków wielokrotnych.
    private static void RootsOfSquareFree(UnivariatePolynomial part, int multiplicity, List<PolynomialRoot> roots)
    {
        // Reszta do rozwiązania.
        UnivariatePolynomial rest = part;
        // Najpierw pierwiastki wymierne (dokładne)…
        foreach (BigRational root in RationalRoots(ref rest))
        {
            // …dodajemy z wersją dokładną.
            roots.Add(new PolynomialRoot(new Complex(root.ToDouble(), 0), multiplicity, root));
        }

        // Wybór metody według stopnia reszty.
        switch (rest.Degree)
        {
            // Nic nie zostało…
            case <= 0:
                // …koniec.
                return;
            // Stopień 2…
            case 2:
                // …wzór kwadratowy…
                AddQuadratic(rest, multiplicity, roots);
                // …koniec.
                return;
            // Wyższy stopień…
            default:
                // …metoda Abertha…
                AddAberth(rest, multiplicity, roots);
                // …koniec.
                return;
        }
    }

    // Finds the rational roots of a square-free polynomial exactly and removes them from it.
    // Znajduje dokładnie pierwiastki wymierne i usuwa je z wielomianu (twierdzenie o pierwiastkach wymiernych).
    internal static List<BigRational> RationalRoots(ref UnivariatePolynomial polynomial)
    {
        // Lista znalezionych.
        List<BigRational> found = [];
        // Współczynniki całkowite.
        var integers = polynomial.ToIntegerCoefficients(out _);
        // Wielomian ze współczynnikami całkowitymi.
        UnivariatePolynomial current = UnivariatePolynomial.FromCoefficients(integers.Select(c => new BigRational(c)));
        // Wielomian x (do dzielenia przez pierwiastek 0).
        UnivariatePolynomial x = UnivariatePolynomial.FromCoefficients([BigRational.One, BigRational.Zero]);

        // The root 0 first (the constant term vanishes).
        // Wyraz wolny zero: pierwiastek 0…
        if (current.Degree >= 1 && current.Coefficients[^1].IsZero)
        {
            // …dodajemy go…
            found.Add(BigRational.Zero);
            // …i dzielimy przez x.
            current = current.DivideWithRemainder(x, out _);
        }

        // Gdy coś zostało…
        if (current.Degree >= 1)
        {
            // …wyraz wolny (licznik p kandydata dzieli go)…
            BigInteger last = BigInteger.Abs(current.Coefficients[^1].Numerator);
            // …współczynnik wiodący (mianownik q dzieli go)…
            BigInteger first = BigInteger.Abs(current.Coefficients[0].Numerator);
            // …liczby nie za duże…
            if (last <= DivisorSearchLimit && first <= DivisorSearchLimit)
            {
                // …dla każdego dzielnika wyrazu wolnego…
                foreach (BigInteger numerator in Divisors((int)last))
                {
                    // …i każdego dzielnika współczynnika wiodącego…
                    foreach (BigInteger denominator in Divisors((int)first))
                    {
                        // …ułamek nieskrócony…
                        if (BigInteger.GreatestCommonDivisor(numerator, denominator) != 1)
                        {
                            // …pomijamy.
                            continue;
                        }

                        // Oba znaki.
                        foreach (int sign in new[] { 1, -1 })
                        {
                            // Kandydat ±p/q.
                            BigRational candidate = new(sign * numerator, denominator);
                            // Jest pierwiastkiem…
                            if (current.Degree >= 1 && current.Evaluate(candidate).IsZero)
                            {
                                // …dodajemy go…
                                found.Add(candidate);
                                // …i dzielimy wielomian przez (x − kandydat).
                                current = current.DivideWithRemainder(UnivariatePolynomial.FromCoefficients([BigRational.One, -candidate]), out _);
                            }
                        }
                    }
                }
            }
            // …duże liczby (np. 12! przy dwunastu biegunach)…
            else
            {
                // …kandydaci z pierwiastków przybliżonych, sprawdzani dokładnie.
                current = RoundedRoots(current, first, found);
            }
        }

        // Zwracamy resztę przez parametr ref.
        polynomial = current;
        // Znalezione pierwiastki.
        return found;
    }

    // Rational roots of a polynomial with large coefficients: each real approximate root, times a divisor q of the leading
    // coefficient (or 1), rounded to p/q and checked exactly; the found ones are divided out.
    // Pierwiastki wymierne z zaokrąglenia pierwiastków przybliżonych.
    private static UnivariatePolynomial RoundedRoots(UnivariatePolynomial current, BigInteger first, List<BigRational> found)
    {
        // Pierwiastki przybliżone.
        var approximate = new List<PolynomialRoot>();
        // Metoda Abertha.
        AddAberth(current, 1, approximate);
        // Mianowniki kandydatów.
        BigInteger[] denominators = first <= DivisorSearchLimit ? [.. Divisors((int)first)] : [BigInteger.One];
        // Dla każdego pierwiastka rzeczywistego…
        foreach (Complex root in approximate.Select(r => r.Value).Where(v => Math.Abs(v.Imaginary) <= 1e-6 * (1 + Math.Abs(v.Real))))
        {
            // …i każdego mianownika…
            foreach (BigInteger denominator in denominators)
            {
                // …zaokrąglony licznik…
                var candidate = new BigRational(new BigInteger(Math.Round(root.Real * (double)denominator)), denominator);
                // …dokładnie pierwiastek…
                if (current.Degree >= 1 && current.Evaluate(candidate).IsZero)
                {
                    // …dodajemy go…
                    found.Add(candidate);
                    // …i dzielimy wielomian przez (x − kandydat)…
                    current = current.DivideWithRemainder(UnivariatePolynomial.FromCoefficients([BigRational.One, -candidate]), out _);
                    // …następny pierwiastek.
                    break;
                }
            }
        }

        // Reszta.
        return current;
    }

    // Dodatnie dzielniki liczby (leniwie, przez yield).
    private static IEnumerable<BigInteger> Divisors(int number)
    {
        // Sprawdzamy dzielniki do √liczba.
        for (int divisor = 1; (long)divisor * divisor <= number; divisor++)
        {
            // Dzieli…
            if (number % divisor == 0)
            {
                // …zwracamy dzielnik…
                yield return divisor;
                // …i, gdy to inna liczba…
                if (divisor != number / divisor)
                {
                    // …dzielnik sparowany.
                    yield return number / divisor;
                }
            }
        }
    }

    // Pierwiastki wielomianu kwadratowego ze wzoru (przybliżone).
    private static void AddQuadratic(UnivariatePolynomial quadratic, int multiplicity, List<PolynomialRoot> roots)
    {
        // Współczynnik a.
        BigRational a = quadratic.Coefficients[0];
        // Współczynnik b.
        BigRational b = quadratic.Coefficients[1];
        // Współczynnik c.
        BigRational c = quadratic.Coefficients[2];
        // Wyróżnik Δ = b² − 4ac (dokładnie).
        BigRational discriminant = (b * b) - (4 * a * c);
        // Część rzeczywista −b/2a.
        double real = (-b / (2 * a)).ToDouble();
        // Odchylenie √|Δ|/2|a|.
        double spread = Math.Sqrt(Math.Abs(discriminant.ToDouble())) / (2 * Math.Abs(a.ToDouble()));
        // Δ < 0…
        if (discriminant.Sign < 0)
        {
            // …para zespolona…
            roots.Add(new PolynomialRoot(new Complex(real, -spread), multiplicity, null));
            // …sprzężona.
            roots.Add(new PolynomialRoot(new Complex(real, spread), multiplicity, null));
        }
        // Δ ≥ 0…
        else
        {
            // …dwa pierwiastki rzeczywiste…
            roots.Add(new PolynomialRoot(new Complex(real - spread, 0), multiplicity, null));
            // …mniejszy i większy.
            roots.Add(new PolynomialRoot(new Complex(real + spread, 0), multiplicity, null));
        }
    }

    // Aberth–Ehrlich iteration on a square-free polynomial of degree >= 3 with real coefficients.
    // Metoda Abertha–Ehrlicha dla wielomianu stopnia ≥ 3 bez pierwiastków wielokrotnych.
    private static void AddAberth(UnivariatePolynomial polynomial, int multiplicity, List<PolynomialRoot> roots)
    {
        // Stopień.
        int degree = polynomial.Degree;
        // Pochodna.
        UnivariatePolynomial derivative = polynomial.Derivative();
        // Moduł współczynnika wiodącego.
        double lead = Math.Abs(polynomial.LeadingCoefficient.ToDouble());
        // Promień, w którym leżą wszystkie pierwiastki (oszacowanie Cauchy'ego)…
        double radius = 1 + polynomial.Coefficients.Skip(1).Max(c => Math.Abs(c.ToDouble()) / lead);
        // …albo mniejszy z drugiego oszacowania.
        radius = Math.Min(radius, 1 + polynomial.Coefficients.Skip(1).Select((c, i) => Math.Pow(Math.Abs(c.ToDouble()) / lead, 1.0 / (i + 1))).Max());
        // Starting points on a circle with a different turn and spread on every attempt; two roots that came out as one
        // (a square-free polynomial has none) mean a bad start, so the next attempt starts again from elsewhere.
        // Punkty startowe na okręgu; przy złym starcie (dwa pierwiastki w jednym miejscu) próbujemy znowu inaczej.
        Complex[] z = [];
        // Najwyżej 8 prób.
        for (int attempt = 0; attempt < 8; attempt++)
        {
            // Nowa tablica przybliżeń.
            z = new Complex[degree];
            // Dla każdego punktu startowego…
            for (int k = 0; k < degree; k++)
            {
                // …rozrzut promienia zależny od próby…
                double spread = 1 + (0.15 * attempt * ((k % 3) - 1) / 2.0);
                // …punkt na okręgu z obrotem zależnym od próby.
                z[k] = Complex.FromPolarCoordinates(radius * spread, (2 * Math.PI * k / degree) + 0.4 + (0.37 * attempt));
            }

            // Iterujemy.
            Iterate(polynomial, derivative, z);
            // Skala wyników.
            double size = 1 + z.Max(r => r.Magnitude);
            // Czy wszystkie wyniki są różne.
            bool distinct = true;
            // Sprawdzamy każdą parę…
            for (int i = 0; i < degree && distinct; i++)
            {
                // …z każdym dalszym…
                for (int j = i + 1; j < degree; j++)
                {
                    // …dwa za bliskie siebie…
                    if ((z[i] - z[j]).Magnitude < 1e-7 * size)
                    {
                        // …to zły start…
                        distinct = false;
                        // …przerywamy.
                        break;
                    }
                }
            }

            // Wszystkie różne…
            if (distinct)
            {
                // …kończymy próby.
                break;
            }
        }

        // Real coefficients: real roots have no imaginary part, the others come in exactly conjugate pairs.
        // Skala wyników do progów zaokrągleń.
        double scale = 1 + z.Max(r => r.Magnitude);
        // Dla każdego pierwiastka…
        for (int k = 0; k < z.Length; k++)
        {
            // A real part this small is rounding noise: a purely imaginary root has exactly 0.
            // …część rzeczywista bliska zeru to szum: pierwiastek czysto urojony…
            if (Math.Abs(z[k].Real) < 1e-12 * scale)
            {
                // …ma dokładnie 0.
                z[k] = new Complex(0, z[k].Imaginary);
            }
        }

        // Pierwiastki z górnej półpłaszczyzny.
        List<Complex> upper = [.. z.Where(r => r.Imaginary > 1e-9 * scale)];
        // Pierwiastki rzeczywiste (urojona część to szum)…
        foreach (Complex r in z.Where(r => Math.Abs(r.Imaginary) <= 1e-9 * scale))
        {
            // …dodajemy z urojoną częścią 0.
            roots.Add(new PolynomialRoot(new Complex(r.Real, 0), multiplicity, null));
        }

        // Dla każdego z górnej półpłaszczyzny…
        foreach (Complex r in upper)
        {
            // …dodajemy go…
            roots.Add(new PolynomialRoot(r, multiplicity, null));
            // …i dokładnie sprzężony.
            roots.Add(new PolynomialRoot(Complex.Conjugate(r), multiplicity, null));
        }
    }

    // Iteracja Abertha: poprawia wszystkie przybliżenia naraz.
    private static void Iterate(UnivariatePolynomial polynomial, UnivariatePolynomial derivative, Complex[] z)
    {
        // Liczba przybliżeń.
        int degree = z.Length;
        // Najwyżej MaximumIterations kroków.
        for (int iteration = 0; iteration < MaximumIterations; iteration++)
        {
            // Czy wszystkie przestały się zmieniać.
            bool done = true;
            // Dla każdego przybliżenia…
            for (int k = 0; k < degree; k++)
            {
                // …wartość wielomianu…
                Complex value = polynomial.Evaluate(z[k]);
                // …wartość pochodnej…
                Complex slope = derivative.Evaluate(z[k]);
                // …pochodna zero…
                if (slope == Complex.Zero)
                {
                    // …przesuwamy odrobinę…
                    z[k] += 1e-8;
                    // …nie skończyliśmy…
                    done = false;
                    // …następne przybliżenie.
                    continue;
                }

                // Krok Newtona p/p′.
                Complex newton = value / slope;
                // Suma 1/(z_k − z_j) po innych przybliżeniach.
                Complex sum = Complex.Zero;
                // Dla każdego innego przybliżenia…
                for (int j = 0; j < degree; j++)
                {
                    // …(pomijamy samo siebie)…
                    if (j != k)
                    {
                        // …dodajemy składnik.
                        sum += 1 / (z[k] - z[j]);
                    }
                }

                // Krok Abertha: Newton poprawiony o odpychanie od innych przybliżeń.
                Complex step = newton / (1 - (newton * sum));
                // Poprawiamy przybliżenie.
                z[k] -= step;
                // Krok jeszcze duży…
                if (step.Magnitude > Tolerance * (1 + z[k].Magnitude))
                {
                    // …nie skończyliśmy.
                    done = false;
                }
            }

            // Wszystkie zbieżne…
            if (done)
            {
                // …koniec iteracji.
                break;
            }
        }
    }
}
