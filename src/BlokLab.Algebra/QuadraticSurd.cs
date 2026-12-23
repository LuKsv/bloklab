// Biblioteka z dużymi liczbami całkowitymi.
using System.Numerics;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// An exact number a + b·√d with rational a and b and a square-free integer d ≥ 2 (LAL-001). A number with b = 0 is
/// rational and has d = 1, so every value has exactly one representation and structural equality is mathematical equality.
/// Numbers with different radicands d (both irrational) cannot be combined: the operation throws an
/// <see cref="InvalidOperationException"/> that names both radicands. <c>default(QuadraticSurd)</c> is 0.
/// </summary>
// Dokładna liczba a + b·√d (np. 1 − √2/2); porównywalna i sortowalna.
public readonly struct QuadraticSurd : IEquatable<QuadraticSurd>, IComparable<QuadraticSurd>
{
    // Beyond this the square part of a radicand is not searched for (trial division would take too long).
    // Granica, powyżej której nie szukamy kwadratów w liczbie pod pierwiastkiem (trwałoby to za długo).
    private static readonly BigInteger FactoringLimit = BigInteger.Pow(10, 12);

    // Liczba pod pierwiastkiem d; prywatne pole (0 w wartości domyślnej oznacza 1).
    private readonly BigInteger _radicand;

    // Prywatny konstruktor z trzema częściami.
    private QuadraticSurd(BigRational rational, BigRational irrational, BigInteger radicand)
    {
        // Część wymierna a.
        Rational = rational;
        // Gdy współczynnik przy pierwiastku jest zerem…
        if (irrational.IsZero)
        {
            // …zapisujemy 0…
            Irrational = BigRational.Zero;
            // …a pierwiastek ustawiamy na √1, żeby każda liczba miała jeden zapis.
            _radicand = BigInteger.One;
        }
        // W przeciwnym razie…
        else
        {
            // …zapisujemy współczynnik b…
            Irrational = irrational;
            // …i liczbę pod pierwiastkiem d.
            _radicand = radicand;
        }
    }

    /// <summary>The number 0.</summary>
    // Stała 0: wartość domyślna struktury.
    public static QuadraticSurd Zero => default;

    /// <summary>The number 1.</summary>
    // Stała 1.
    public static QuadraticSurd One { get; } = new(BigRational.One);

    /// <summary>Creates the rational number <paramref name="value"/>.</summary>
    // Konstruktor liczby wymiernej (bez pierwiastka).
    public QuadraticSurd(BigRational value)
    {
        // Część wymierna to podana liczba.
        Rational = value;
        // Brak części z pierwiastkiem.
        Irrational = BigRational.Zero;
        // Pierwiastek √1.
        _radicand = BigInteger.One;
    }

    /// <summary>The rational part a of a + b√d.</summary>
    // Część wymierna a.
    public BigRational Rational { get; }

    /// <summary>The coefficient b of √d (zero for a rational number).</summary>
    // Współczynnik b przy √d.
    public BigRational Irrational { get; }

    /// <summary>The square-free radicand d (1 for a rational number).</summary>
    // Liczba pod pierwiastkiem d (1 dla liczby wymiernej).
    public BigInteger Radicand => _radicand.IsZero ? BigInteger.One : _radicand;

    /// <summary>True when the number has no √ part.</summary>
    // Czy liczba nie ma pierwiastka.
    public bool IsRational => Irrational.IsZero;

    /// <summary>True for 0.</summary>
    // Czy liczba to zero.
    public bool IsZero => Rational.IsZero && Irrational.IsZero;

    /// <summary>The sign of the number, decided exactly: −1, 0 or 1.</summary>
    // Dokładny znak liczby: −1, 0 albo 1.
    public int Sign
    {
        // Liczony przy odczycie.
        get
        {
            // Bez pierwiastka…
            if (Irrational.IsZero)
            {
                // …znak to znak części wymiernej.
                return Rational.Sign;
            }

            // Gdy części mają ten sam znak albo a = 0…
            if (Rational.IsZero || Rational.Sign == Irrational.Sign)
            {
                // …znak wyznacza część z pierwiastkiem.
                return Irrational.Sign;
            }

            // Opposite signs: compare a² with b²·d (never equal, because d is square-free and b ≠ 0).
            // Różne znaki: porównujemy a² z b²·d; większy z nich wyznacza znak.
            return Rational * Rational > Irrational * Irrational * new BigRational(Radicand) ? Rational.Sign : Irrational.Sign;
        }
    }

    /// <summary>Creates a + b·√d; <paramref name="radicand"/> must be square-free and at least 2.</summary>
    /// <exception cref="ArgumentException">The radicand is below 2 or has a square factor (use <see cref="Sqrt"/> to simplify).</exception>
    // Tworzy a + b√d; d musi być bez kwadratów i co najmniej 2.
    public static QuadraticSurd Create(BigRational rational, BigRational irrational, BigInteger radicand)
    {
        // Bez części z pierwiastkiem…
        if (irrational.IsZero)
        {
            // …to zwykła liczba wymierna.
            return new QuadraticSurd(rational);
        }

        // d < 2 albo z czynnikiem kwadratowym jest niedozwolone…
        if (radicand < 2 || !IsSquareFree(radicand))
        {
            // …zgłaszamy błąd (do upraszczania służy Sqrt).
            throw new ArgumentException($"The radicand {radicand} must be a square-free integer of at least 2.", nameof(radicand));
        }

        // Tworzymy liczbę.
        return new QuadraticSurd(rational, irrational, radicand);
    }

    /// <summary>The square root of a non-negative rational number, simplified: √(k²·m) = k√m, √(n/m) = √(nm)/m.</summary>
    /// <exception cref="ArgumentException">The value is negative, or its radicand is too large to simplify.</exception>
    // Pierwiastek kwadratowy z liczby wymiernej, uproszczony, np. √72 = 6√2.
    public static QuadraticSurd Sqrt(BigRational value)
    {
        // Liczba ujemna nie ma pierwiastka rzeczywistego.
        if (value.Sign < 0)
        {
            // Zgłaszamy błąd.
            throw new ArgumentException("The square root of a negative number is not a real number.", nameof(value));
        }

        // √0 = 0.
        if (value.IsZero)
        {
            // Zwracamy zero.
            return Zero;
        }

        // √(n/m) = √(n·m) / m
        // Iloczyn licznika i mianownika, bo √(n/m) = √(n·m)/m.
        BigInteger product = value.Numerator * value.Denominator;
        // Rozkładamy go na kwadrat i resztę bez kwadratów: n·m = (na zewnątrz)²·(wewnątrz).
        (BigInteger outside, BigInteger inside) = SplitSquare(product);
        // Gdy wewnątrz zostało 1, wynik jest wymierny; inaczej to (na zewnątrz/m)·√wewnątrz.
        return inside.IsOne
            ? new QuadraticSurd(new BigRational(outside, value.Denominator))
            : new QuadraticSurd(BigRational.Zero, new BigRational(outside, value.Denominator), inside);
    }

    /// <summary>The nearest <see cref="double"/>; for display of plots and checks only, never for decisions.</summary>
    // Przybliżona wartość double, tylko do wykresów i sprawdzeń.
    public double ToDouble() => Rational.ToDouble() + (Irrational.IsZero ? 0 : Irrational.ToDouble() * Math.Sqrt((double)Radicand));

    /// <summary>The conjugate a − b√d.</summary>
    // Sprzężenie a − b√d.
    public QuadraticSurd Conjugate() => new(Rational, -Irrational, Radicand);

    /// <summary>The reciprocal 1/x.</summary>
    /// <exception cref="DivideByZeroException">The number is zero.</exception>
    // Odwrotność 1/x.
    public QuadraticSurd Inverse()
    {
        // Zero nie ma odwrotności.
        if (IsZero)
        {
            // Zgłaszamy dzielenie przez zero.
            throw new DivideByZeroException("The reciprocal of zero does not exist.");
        }

        // Liczba wymierna…
        if (IsRational)
        {
            // …odwracamy zwyczajnie.
            return new QuadraticSurd(Rational.Inverse());
        }

        // 1/(a + b√d) = (a − b√d)/(a² − b²d)
        // Mianownik po pomnożeniu przez sprzężenie: a² − b²d (liczba wymierna).
        BigRational norm = Rational * Rational - (Irrational * Irrational * new BigRational(Radicand));
        // 1/(a + b√d) = (a − b√d)/(a² − b²d).
        return new QuadraticSurd(Rational / norm, -Irrational / norm, Radicand);
    }

    /// <summary>The integer power; a negative exponent gives the power of the reciprocal.</summary>
    /// <exception cref="DivideByZeroException">Zero to a negative power.</exception>
    // Potęga całkowita (szybkie potęgowanie).
    public QuadraticSurd Pow(int exponent)
    {
        // Wykładnik ujemny…
        if (exponent < 0)
        {
            // …to potęga odwrotności.
            return Inverse().Pow(checked(-exponent));
        }

        // Wynik zaczyna od 1.
        QuadraticSurd result = One;
        // Czynnik do podnoszenia do kwadratu.
        QuadraticSurd factor = this;
        // Przechodzimy po bitach wykładnika.
        for (int n = exponent; n > 0; n >>= 1)
        {
            // Bit równy 1…
            if ((n & 1) == 1)
            {
                // …mnożymy wynik przez czynnik.
                result *= factor;
            }

            // Gdy zostały jeszcze bity…
            if (n > 1)
            {
                // …czynnik do kwadratu.
                factor *= factor;
            }
        }

        // Zwracamy potęgę.
        return result;
    }

    /// <summary>The sign-changed number.</summary>
    // Liczba przeciwna: obie części zmieniają znak.
    public static QuadraticSurd operator -(QuadraticSurd value) => new(-value.Rational, -value.Irrational, value.Radicand);

    /// <summary>The sum.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    // Suma: dodajemy osobno części wymierne i części z pierwiastkiem (pierwiastki muszą być te same).
    public static QuadraticSurd operator +(QuadraticSurd left, QuadraticSurd right) =>
        new(left.Rational + right.Rational, left.Irrational + right.Irrational, CommonRadicand(left, right));

    /// <summary>The difference.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    // Różnica to dodanie liczby przeciwnej.
    public static QuadraticSurd operator -(QuadraticSurd left, QuadraticSurd right) => left + -right;

    /// <summary>The product.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    // Iloczyn (a + b√d)(c + e√d) = (ac + be·d) + (ae + bc)√d.
    public static QuadraticSurd operator *(QuadraticSurd left, QuadraticSurd right)
    {
        // Wspólna liczba pod pierwiastkiem.
        BigInteger d = CommonRadicand(left, right);
        // Ta sama liczba jako ułamek.
        BigRational dd = new(d);
        // Tworzymy wynik według wzoru.
        return new QuadraticSurd(
            (left.Rational * right.Rational) + (left.Irrational * right.Irrational * dd),
            (left.Rational * right.Irrational) + (left.Irrational * right.Rational),
            d);
    }

    /// <summary>The quotient (by multiplying with the conjugate of the divisor).</summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    // Iloraz: mnożenie przez odwrotność dzielnika.
    public static QuadraticSurd operator /(QuadraticSurd left, QuadraticSurd right)
    {
        // Najpierw sprawdzamy, czy pierwiastki są zgodne (inaczej wyjątek).
        _ = CommonRadicand(left, right);
        // Mnożymy przez odwrotność.
        return left * right.Inverse();
    }

    /// <summary>A rational number as a number with a root.</summary>
    // Niejawna zamiana ułamka na liczbę z pierwiastkiem.
    public static implicit operator QuadraticSurd(BigRational value) => new(value);

    /// <summary>An integer as a number with a root.</summary>
    // Niejawna zamiana liczby całkowitej.
    public static implicit operator QuadraticSurd(int value) => new(new BigRational(value));

    /// <summary>Whether <paramref name="left"/> is less than <paramref name="right"/> (exact).</summary>
    // Operator „mniejsze”, porównanie dokładne.
    public static bool operator <(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) < 0;

    /// <summary>Whether <paramref name="left"/> is greater than <paramref name="right"/> (exact).</summary>
    // Operator „większe”.
    public static bool operator >(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) > 0;

    /// <summary>Whether <paramref name="left"/> is at most <paramref name="right"/> (exact).</summary>
    // Operator „mniejsze lub równe”.
    public static bool operator <=(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) <= 0;

    /// <summary>Whether <paramref name="left"/> is at least <paramref name="right"/> (exact).</summary>
    // Operator „większe lub równe”.
    public static bool operator >=(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) >= 0;

    /// <summary>Structural (= mathematical) equality.</summary>
    // Operator == porównuje wartości.
    public static bool operator ==(QuadraticSurd left, QuadraticSurd right) => left.Equals(right);

    /// <summary>Structural (= mathematical) inequality.</summary>
    // Operator != to zaprzeczenie równości.
    public static bool operator !=(QuadraticSurd left, QuadraticSurd right) => !left.Equals(right);

    /// <summary>Compares exactly, through the sign of the difference.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    // Porównanie przez znak różnicy.
    public int CompareTo(QuadraticSurd other) => (this - other).Sign;

    /// <inheritdoc/>
    // Równe, gdy równe są wszystkie trzy części (zapis jest jednoznaczny).
    public bool Equals(QuadraticSurd other) =>
        Rational.Equals(other.Rational) && Irrational.Equals(other.Irrational) && Radicand == other.Radicand;

    /// <inheritdoc/>
    // Równość z dowolnym obiektem.
    public override bool Equals(object? obj) => obj is QuadraticSurd other && Equals(other);

    /// <inheritdoc/>
    // Skrót zgodny z Equals.
    public override int GetHashCode() => HashCode.Combine(Rational, Irrational, Radicand);

    /// <summary>Plain text such as <c>1/2 + 3√5</c> (the formula forms are made by the display code).</summary>
    // Tekst liczby, np. "1/2 + 3√5".
    public override string ToString()
    {
        // Bez pierwiastka…
        if (IsRational)
        {
            // …sama część wymierna.
            return Rational.ToString();
        }

        // Tekst części z pierwiastkiem: współczynnik (bez „1”), znak √ i liczba d.
        string root = (Irrational == BigRational.One ? "" : Irrational == -BigRational.One ? "-" : Irrational.ToString()) + "√" + Radicand;
        // Bez części wymiernej zostaje sam pierwiastek; inaczej łączymy części znakiem + albo −.
        return Rational.IsZero ? root : $"{Rational} {(Irrational.Sign < 0 ? "-" : "+")} {root.TrimStart('-')}";
    }

    // Wspólna liczba pod pierwiastkiem dwóch liczb albo wyjątek, gdy są różne.
    private static BigInteger CommonRadicand(QuadraticSurd left, QuadraticSurd right)
    {
        // Lewa liczba bez pierwiastka…
        if (left.IsRational)
        {
            // …bierzemy pierwiastek prawej.
            return right.Radicand;
        }

        // Prawa bez pierwiastka albo oba pierwiastki równe…
        if (right.IsRational || left.Radicand == right.Radicand)
        {
            // …bierzemy pierwiastek lewej.
            return left.Radicand;
        }

        // Różnych pierwiastków (np. √2 i √3) nie da się połączyć: zgłaszamy błąd z ich nazwami.
        throw new InvalidOperationException(
            $"Numbers with √{left.Radicand} and √{right.Radicand} cannot be combined: the radicands must be equal.");
    }

    // Liczba jest bez kwadratów, gdy jej część „na zewnątrz” to 1.
    private static bool IsSquareFree(BigInteger n) => SplitSquare(n).Outside.IsOne;

    // n = outside² · inside with inside square-free (trial division).
    // Rozkład n = (na zewnątrz)²·(wewnątrz) przez próbne dzielenie.
    private static (BigInteger Outside, BigInteger Inside) SplitSquare(BigInteger n)
    {
        // Zbyt duża liczba…
        if (n > FactoringLimit)
        {
            // …zgłaszamy błąd.
            throw new ArgumentException($"The number {n} is too large to find its square factor.", nameof(n));
        }

        // Część wyciągana przed pierwiastek.
        BigInteger outside = BigInteger.One;
        // Część zostająca pod pierwiastkiem.
        BigInteger inside = BigInteger.One;
        // Część jeszcze nierozłożona.
        BigInteger rest = n;
        // Próbujemy dzielników p = 2, 3, 5, 7, … (po 2 tylko nieparzyste), dopóki p² ≤ reszta.
        for (BigInteger p = 2; p * p <= rest; p += p.IsEven ? 1 : 2)
        {
            // Ile razy p dzieli liczbę.
            int exponent = 0;
            // Dopóki p dzieli resztę…
            while ((rest % p).IsZero)
            {
                // …dzielimy…
                rest /= p;
                // …i liczymy krotność.
                exponent++;
            }

            // Parzysta część krotności wychodzi przed pierwiastek.
            outside *= BigInteger.Pow(p, exponent / 2);
            // Nieparzysta krotność…
            if (exponent % 2 == 1)
            {
                // …zostawia jedno p pod pierwiastkiem.
                inside *= p;
            }
        }

        // To, co zostało (liczba pierwsza albo 1), też idzie pod pierwiastek.
        return (outside, inside * rest);
    }
}
