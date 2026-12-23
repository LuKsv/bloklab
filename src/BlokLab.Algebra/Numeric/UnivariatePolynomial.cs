// Biblioteki: kolekcje niezmienne, liczby zespolone i StringBuilder.
using System.Collections.Immutable;
using System.Numerics;
using System.Text;

// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>
/// Immutable dense polynomial in one variable with exact rational coefficients, stored from the highest power down
/// (<c>c[0]·x^n + … + c[n]</c>). The first coefficient is never zero; the zero polynomial has no coefficients.
/// </summary>
// Wielomian jednej zmiennej o współczynnikach wymiernych, od najwyższej potęgi; niezmienny, porównywalny (IEquatable).
public sealed class UnivariatePolynomial : IEquatable<UnivariatePolynomial>
{
    // Współczynniki od najwyższej potęgi (pole prywatne: enkapsulacja).
    private readonly ImmutableArray<BigRational> _coefficients;

    // Prywatny konstruktor: z zewnątrz tylko przez FromCoefficients (pilnuje braku zer na początku).
    private UnivariatePolynomial(ImmutableArray<BigRational> coefficients) => _coefficients = coefficients;

    /// <summary>The zero polynomial.</summary>
    // Wielomian zerowy (bez współczynników).
    public static UnivariatePolynomial Zero { get; } = new([]);

    /// <summary>Coefficients from the highest power down to the constant term; empty for zero.</summary>
    // Współczynniki od najwyższej potęgi do wyrazu wolnego.
    public ImmutableArray<BigRational> Coefficients => _coefficients;

    /// <summary>Degree of the polynomial; -1 for zero.</summary>
    // Stopień; −1 dla zera.
    public int Degree => _coefficients.Length - 1;

    /// <summary>Whether this is the zero polynomial.</summary>
    // Czy to wielomian zerowy.
    public bool IsZero => _coefficients.IsEmpty;

    /// <summary>The coefficient of the highest power (zero for the zero polynomial).</summary>
    // Współczynnik przy najwyższej potędze.
    public BigRational LeadingCoefficient => _coefficients.IsEmpty ? BigRational.Zero : _coefficients[0];

    /// <summary>Builds a polynomial from coefficients listed from the highest power down; leading zeros are dropped.</summary>
    /// <param name="coefficients">Coefficients, highest power first.</param>
    // Tworzy wielomian ze współczynników; zera na początku są usuwane.
    public static UnivariatePolynomial FromCoefficients(IEnumerable<BigRational> coefficients)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(coefficients);
        // Kopiujemy współczynniki.
        ImmutableArray<BigRational> all = [.. coefficients];
        // Indeks pierwszego niezerowego.
        int start = 0;
        // Pomijamy zera na początku…
        while (start < all.Length && all[start].IsZero)
        {
            // …przesuwamy indeks.
            start++;
        }

        // Same zera to wielomian zerowy, inaczej reszta współczynników.
        return start == all.Length ? Zero : new UnivariatePolynomial(start == 0 ? all : [.. all.Skip(start)]);
    }

    /// <summary>Converts a polynomial in the single symbol <paramref name="variable"/> (other symbols are not allowed).</summary>
    /// <param name="polynomial">The polynomial.</param>
    /// <param name="variable">The variable.</param>
    /// <exception cref="ArgumentException">The polynomial contains a symbol other than <paramref name="variable"/>.</exception>
    // Zamienia wielomian wielu zmiennych (z jedną zmienną) na wielomian jednej zmiennej.
    public static UnivariatePolynomial FromPolynomial(Polynomial polynomial, Symbol variable)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Zmienna nie może być null.
        ArgumentNullException.ThrowIfNull(variable);
        // Inny symbol niż zmienna…
        if (polynomial.Variables.Any(symbol => symbol != variable))
        {
            // …to błąd.
            throw new ArgumentException($"The polynomial contains symbols other than {variable}.", nameof(polynomial));
        }

        // Współczynniki przy kolejnych potęgach zmiennej (każdy to liczba).
        return FromCoefficients(polynomial.CoefficientsIn(variable).Select(c => c.IsZero ? BigRational.Zero : c.Terms[0].Coefficient));
    }

    /// <summary>Converts back to a sparse polynomial in <paramref name="variable"/>.</summary>
    /// <param name="variable">The variable.</param>
    // Zamienia z powrotem na zwykły wielomian w podanej zmiennej.
    public Polynomial ToPolynomial(Symbol variable)
    {
        // Zmienna nie może być null.
        ArgumentNullException.ThrowIfNull(variable);
        // Każdy niezerowy współczynnik daje wyraz współczynnik·zmienna^potęga.
        return Polynomial.FromTerms(_coefficients.Select((coefficient, index) =>
            (Monomial.Of(variable, Degree - index), coefficient)).Where(t => !t.coefficient.IsZero).Select(t => (t.Item1, t.coefficient)));
    }

    /// <summary>Exact value at <paramref name="x"/> by Horner's scheme.</summary>
    /// <param name="x">The argument.</param>
    // Dokładna wartość w punkcie wymiernym (schemat Hornera).
    public BigRational Evaluate(BigRational x)
    {
        // Zaczynamy od zera.
        BigRational result = BigRational.Zero;
        // Dla każdego współczynnika…
        foreach (BigRational coefficient in _coefficients)
        {
            // …wynik = wynik·x + współczynnik.
            result = (result * x) + coefficient;
        }

        // Wartość.
        return result;
    }

    /// <summary>Exact value at <paramref name="x"/> (a number a + b√d) by Horner's scheme.</summary>
    /// <param name="x">The argument.</param>
    // Dokładna wartość w punkcie a + b√d (schemat Hornera).
    public QuadraticSurd Evaluate(QuadraticSurd x)
    {
        // Zaczynamy od zera.
        QuadraticSurd result = QuadraticSurd.Zero;
        // Dla każdego współczynnika…
        foreach (BigRational coefficient in _coefficients)
        {
            // …wynik = wynik·x + współczynnik.
            result = (result * x) + new QuadraticSurd(coefficient);
        }

        // Wartość.
        return result;
    }

    /// <summary>Exact value at the complex number <paramref name="x"/> by Horner's scheme.</summary>
    /// <param name="x">The argument.</param>
    // Dokładna wartość w punkcie zespolonym (schemat Hornera).
    public ExactComplex Evaluate(ExactComplex x)
    {
        // Zaczynamy od zera.
        ExactComplex result = ExactComplex.Zero;
        // Dla każdego współczynnika…
        foreach (BigRational coefficient in _coefficients)
        {
            // …wynik = wynik·x + współczynnik.
            result = (result * x) + coefficient;
        }

        // Wartość.
        return result;
    }

    /// <summary>Approximate complex value at <paramref name="x"/> by Horner's scheme (numerical part, uses floating point).</summary>
    /// <param name="x">The argument.</param>
    // Przybliżona wartość w punkcie zespolonym (część numeryczna, liczby zmiennoprzecinkowe).
    public Complex Evaluate(Complex x)
    {
        // Zaczynamy od zera.
        Complex result = Complex.Zero;
        // Dla każdego współczynnika…
        foreach (BigRational coefficient in _coefficients)
        {
            // …wynik = wynik·x + współczynnik.
            result = (result * x) + coefficient.ToDouble();
        }

        // Wartość.
        return result;
    }

    /// <summary>Divides with remainder: <c>this = quotient · divisor + remainder</c> with the remainder of a lower degree than the divisor.</summary>
    /// <param name="divisor">The divisor, not zero.</param>
    /// <param name="remainder">The remainder.</param>
    /// <returns>The quotient.</returns>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    // Dzielenie z resztą: ten = iloraz·dzielnik + reszta.
    public UnivariatePolynomial DivideWithRemainder(UnivariatePolynomial divisor, out UnivariatePolynomial remainder)
    {
        // Dzielnik nie może być null.
        ArgumentNullException.ThrowIfNull(divisor);
        // Dzielnik zerowy…
        if (divisor.IsZero)
        {
            // …to błąd.
            throw new DivideByZeroException("Nie można dzielić przez wielomian zerowy.");
        }

        // Kopia współczynników (z niej zostanie reszta).
        BigRational[] rest = [.. _coefficients];
        // Liczba współczynników ilorazu.
        int quotientLength = Math.Max(0, Degree - divisor.Degree + 1);
        // Tablica ilorazu.
        BigRational[] quotient = new BigRational[quotientLength];
        // Dzielenie pisemne: dla każdej pozycji ilorazu…
        for (int index = 0; index < quotientLength; index++)
        {
            // …kolejny współczynnik ilorazu…
            BigRational factor = rest[index] / divisor.LeadingCoefficient;
            // …zapisujemy go…
            quotient[index] = factor;
            // …odejmujemy dzielnik razy ten współczynnik.
            for (int term = 0; term < divisor._coefficients.Length; term++)
            {
                // …od reszty, wyraz po wyrazie.
                rest[index + term] -= factor * divisor._coefficients[term];
            }
        }

        // Reszta: to, co zostało po ilorazie.
        remainder = FromCoefficients(rest.Skip(quotientLength));
        // Iloraz.
        return FromCoefficients(quotient);
    }

    /// <summary>The difference of two polynomials.</summary>
    /// <param name="left">The minuend.</param>
    /// <param name="right">The subtrahend.</param>
    // Różnica dwóch wielomianów.
    public static UnivariatePolynomial operator -(UnivariatePolynomial left, UnivariatePolynomial right)
    {
        // Lewy nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Długość wyniku.
        int length = Math.Max(left._coefficients.Length, right._coefficients.Length);
        // Tablica wyniku.
        BigRational[] result = new BigRational[length];
        // Dla każdej potęgi (od wyrazu wolnego)…
        for (int power = 0; power < length; power++)
        {
            // …współczynnik lewego albo 0…
            BigRational a = power < left._coefficients.Length ? left._coefficients[left._coefficients.Length - 1 - power] : BigRational.Zero;
            // …współczynnik prawego albo 0…
            BigRational b = power < right._coefficients.Length ? right._coefficients[right._coefficients.Length - 1 - power] : BigRational.Zero;
            // …różnica.
            result[length - 1 - power] = a - b;
        }

        // Wynik (zera na początku usunięte).
        return FromCoefficients(result);
    }

    /// <summary>The product of two polynomials.</summary>
    /// <param name="left">The first factor.</param>
    /// <param name="right">The second factor.</param>
    // Iloczyn dwóch wielomianów.
    public static UnivariatePolynomial operator *(UnivariatePolynomial left, UnivariatePolynomial right)
    {
        // Lewy nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Gdy któryś jest zerem…
        if (left.IsZero || right.IsZero)
        {
            // …iloczyn to zero.
            return Zero;
        }

        // Tablica wyniku (stopnie się dodają).
        BigRational[] result = new BigRational[left._coefficients.Length + right._coefficients.Length - 1];
        // Każdy współczynnik lewego…
        for (int i = 0; i < left._coefficients.Length; i++)
        {
            // …razy każdy współczynnik prawego…
            for (int j = 0; j < right._coefficients.Length; j++)
            {
                // …dodajemy do pozycji i + j.
                result[i + j] += left._coefficients[i] * right._coefficients[j];
            }
        }

        // Wynik.
        return FromCoefficients(result);
    }

    /// <summary>The polynomial with every coefficient multiplied by <paramref name="factor"/>.</summary>
    /// <param name="polynomial">The polynomial.</param>
    /// <param name="factor">The number.</param>
    // Wielomian razy liczba.
    public static UnivariatePolynomial operator *(UnivariatePolynomial polynomial, BigRational factor)
    {
        // Wielomian nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Każdy współczynnik razy liczba.
        return FromCoefficients(polynomial._coefficients.Select(c => c * factor));
    }

    /// <summary>The power of the polynomial.</summary>
    /// <param name="exponent">The exponent, at least 0.</param>
    // Potęga wielomianu.
    public UnivariatePolynomial Pow(int exponent)
    {
        // Wykładnik nie może być ujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        // Zaczynamy od 1.
        UnivariatePolynomial result = FromCoefficients([BigRational.One]);
        // Mnożymy tyle razy, ile wynosi wykładnik…
        for (int i = 0; i < exponent; i++)
        {
            // …razy ten wielomian.
            result *= this;
        }

        // Wynik.
        return result;
    }

    /// <summary>The monic greatest common divisor of two polynomials (zero when both are zero).</summary>
    /// <param name="a">The first polynomial.</param>
    /// <param name="b">The second polynomial.</param>
    // NWD dwóch wielomianów (algorytm Euklidesa), unormowany.
    public static UnivariatePolynomial Gcd(UnivariatePolynomial a, UnivariatePolynomial b)
    {
        // Pierwszy nie może być null.
        ArgumentNullException.ThrowIfNull(a);
        // Drugi nie może być null.
        ArgumentNullException.ThrowIfNull(b);
        // Dopóki drugi nie jest zerem…
        while (!b.IsZero)
        {
            // …reszta z dzielenia…
            a.DivideWithRemainder(b, out UnivariatePolynomial remainder);
            // …(a, b) ← (b, reszta).
            (a, b) = (b, remainder);
        }

        // Zero zostaje zerem, inaczej dzielimy przez współczynnik wiodący.
        return a.IsZero ? a : a.Monic();
    }

    /// <summary>The polynomial divided by its leading coefficient.</summary>
    // Wielomian unormowany (współczynnik wiodący 1).
    public UnivariatePolynomial Monic() => IsZero ? this : FromCoefficients(_coefficients.Select(c => c / LeadingCoefficient));

    /// <summary>The derivative.</summary>
    // Pochodna: każdy współczynnik razy jego potęga, wyraz wolny znika.
    public UnivariatePolynomial Derivative() =>
        Degree < 1 ? Zero : FromCoefficients(_coefficients.Take(Degree).Select((coefficient, index) => coefficient * (Degree - index)));

    /// <summary>
    /// Splits the polynomial as <c>factor · integer polynomial</c>: the integer coefficients have no common divisor
    /// and keep the sign of the original; <c>factor</c> is a positive rational.
    /// </summary>
    /// <param name="factor">The positive rational factor (1 for zero).</param>
    /// <returns>Integer coefficients from the highest power down.</returns>
    // Rozdziela wielomian na dodatni ułamek razy wielomian o współczynnikach całkowitych bez wspólnego dzielnika.
    public ImmutableArray<BigInteger> ToIntegerCoefficients(out BigRational factor)
    {
        // Wielomian zerowy…
        if (IsZero)
        {
            // …ułamek 1…
            factor = BigRational.One;
            // …i brak współczynników.
            return [];
        }

        // NWW mianowników.
        BigInteger lcm = BigInteger.One;
        // Dla każdego współczynnika…
        foreach (BigRational coefficient in _coefficients)
        {
            // …NWW = NWW / NWD · mianownik.
            lcm = lcm / BigInteger.GreatestCommonDivisor(lcm, coefficient.Denominator) * coefficient.Denominator;
        }

        // Współczynniki razy NWW: liczby całkowite.
        ImmutableArray<BigInteger> scaled = [.. _coefficients.Select(c => (c.Numerator * (lcm / c.Denominator)))];
        // NWD tych liczb.
        BigInteger gcd = scaled.Aggregate(BigInteger.Zero, (a, b) => BigInteger.GreatestCommonDivisor(a, b));
        // Ułamek = NWD / NWW.
        factor = new BigRational(gcd, lcm);
        // Liczby całkowite podzielone przez NWD.
        return [.. scaled.Select(c => c / gcd)];
    }

    /// <inheritdoc />
    // Równość: te same współczynniki.
    public bool Equals(UnivariatePolynomial? other) => other is not null && _coefficients.SequenceEqual(other._coefficients);

    /// <inheritdoc />
    // Równość z dowolnym obiektem.
    public override bool Equals(object? obj) => Equals(obj as UnivariatePolynomial);

    /// <inheritdoc />
    // Skrót do słowników: z wszystkich współczynników.
    public override int GetHashCode()
    {
        // Budowniczy skrótu.
        HashCode hash = new();
        // Dla każdego współczynnika…
        foreach (BigRational coefficient in _coefficients)
        {
            // …dodajemy go.
            hash.Add(coefficient);
        }

        // Skrót.
        return hash.ToHashCode();
    }

    /// <summary>Equality of polynomials.</summary>
    // Operator ==.
    public static bool operator ==(UnivariatePolynomial? left, UnivariatePolynomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Inequality of polynomials.</summary>
    // Operator !=.
    public static bool operator !=(UnivariatePolynomial? left, UnivariatePolynomial? right) => !(left == right);

    /// <inheritdoc />
    // Tekst do debugowania, np. 2x^2 - x + 1.
    public override string ToString()
    {
        // Zero…
        if (IsZero)
        {
            // …to „0”.
            return "0";
        }

        // Budowniczy tekstu.
        StringBuilder text = new();
        // Dla każdego współczynnika…
        for (int index = 0; index < _coefficients.Length; index++)
        {
            // …współczynnik…
            BigRational c = _coefficients[index];
            // …zerowy…
            if (c.IsZero)
            {
                // …pomijamy.
                continue;
            }

            // Potęga x.
            int power = Degree - index;
            // Znak: na początku tylko minus, dalej „ + ” albo „ - ”.
            text.Append(text.Length == 0 ? (c.Sign < 0 ? "-" : string.Empty) : (c.Sign < 0 ? " - " : " + "));
            // Wartość bezwzględna.
            BigRational abs = c.Abs();
            // Liczba różna od 1 (albo wyraz wolny)…
            if (power == 0 || abs != BigRational.One)
            {
                // …dopisujemy.
                text.Append(abs);
            }

            // Potęga dodatnia…
            if (power > 0)
            {
                // …dopisujemy x albo x^n.
                text.Append(power == 1 ? "x" : $"x^{power}");
            }
        }

        // Gotowy tekst.
        return text.ToString();
    }
}
