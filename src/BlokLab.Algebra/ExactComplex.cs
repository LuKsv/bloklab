// Biblioteka z typem Complex (liczby zespolone przybliżone, na double).
using System.Numerics;

// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>
/// An exact complex number re + im·j whose parts are <see cref="QuadraticSurd"/> (LAL-002), e.g. the pole −1 + √2/2·j.
/// All operations are exact. Both parts must be combinable in <see cref="QuadraticSurd"/> terms: two irrational parts
/// with different radicands cannot be multiplied or added (an <see cref="InvalidOperationException"/> names them).
/// Only the argument is numeric, and it is named so (<see cref="ApproximateArgument"/>).
/// <c>default(ExactComplex)</c> is 0.
/// </summary>
// Dokładna liczba zespolona re + im·j; struktura porównywalna co do wartości (IEquatable).
public readonly struct ExactComplex : IEquatable<ExactComplex>
{
    /// <summary>Creates <paramref name="real"/> + <paramref name="imaginary"/>·j.</summary>
    // Konstruktor: część rzeczywista i urojona.
    public ExactComplex(QuadraticSurd real, QuadraticSurd imaginary)
    {
        // Zapisujemy część rzeczywistą.
        Real = real;
        // Zapisujemy część urojoną.
        Imaginary = imaginary;
    }

    /// <summary>The number 0.</summary>
    // Stała 0: wartość domyślna struktury.
    public static ExactComplex Zero => default;

    /// <summary>The number 1.</summary>
    // Stała 1 = 1 + 0j.
    public static ExactComplex One { get; } = new(QuadraticSurd.One, QuadraticSurd.Zero);

    /// <summary>The imaginary unit j.</summary>
    // Jednostka urojona j = 0 + 1j.
    public static ExactComplex J { get; } = new(QuadraticSurd.Zero, QuadraticSurd.One);

    /// <summary>The real part.</summary>
    // Część rzeczywista (tylko do odczytu).
    public QuadraticSurd Real { get; }

    /// <summary>The imaginary part (the coefficient of j).</summary>
    // Część urojona, czyli współczynnik przy j.
    public QuadraticSurd Imaginary { get; }

    /// <summary>True when the imaginary part is zero.</summary>
    // Liczba jest rzeczywista, gdy część urojona to zero.
    public bool IsReal => Imaginary.IsZero;

    /// <summary>True for 0.</summary>
    // Zero, gdy obie części są zerami.
    public bool IsZero => Real.IsZero && Imaginary.IsZero;

    /// <summary>The modulus squared re² + im², exact (the modulus itself is a square root of it).</summary>
    // Kwadrat modułu |z|² = re² + im², liczony dokładnie.
    public QuadraticSurd ModulusSquared => (Real * Real) + (Imaginary * Imaginary);

    /// <summary>The argument in radians, <b>approximate</b>: it is not an exact quantity. Zero has argument 0.</summary>
    // Argument (kąt) w radianach, tylko przybliżony, bo arctg zwykle nie jest liczbą dokładną; dla zera przyjmujemy 0.
    public double ApproximateArgument => IsZero ? 0 : Math.Atan2(Imaginary.ToDouble(), Real.ToDouble());

    /// <summary>The nearest numeric complex number (approximate), for plots and checks.</summary>
    // Zamiana na przybliżoną liczbę Complex (do wykresów i sprawdzeń numerycznych).
    public Complex ToApproximate() => new(Real.ToDouble(), Imaginary.ToDouble());

    /// <summary>The conjugate re − im·j.</summary>
    // Sprzężenie: zmieniamy znak części urojonej.
    public ExactComplex Conjugate() => new(Real, -Imaginary);

    /// <summary>The reciprocal 1/z = z̄/|z|².</summary>
    /// <exception cref="DivideByZeroException">The number is zero.</exception>
    // Odwrotność 1/z = z̄/|z|².
    public ExactComplex Inverse()
    {
        // Zero nie ma odwrotności.
        if (IsZero)
        {
            // Zgłaszamy dzielenie przez zero.
            throw new DivideByZeroException("The reciprocal of zero does not exist.");
        }

        // Mianownik |z|².
        QuadraticSurd norm = ModulusSquared;
        // Sprzężenie podzielone przez |z|².
        return new ExactComplex(Real / norm, -Imaginary / norm);
    }

    /// <summary>The integer power; a negative exponent gives the power of the reciprocal.</summary>
    /// <exception cref="DivideByZeroException">Zero to a negative power.</exception>
    // Potęga o wykładniku całkowitym.
    public ExactComplex Pow(int exponent)
    {
        // Wykładnik ujemny: z^(−n) = (1/z)^n.
        if (exponent < 0)
        {
            // Liczymy potęgę odwrotności; checked pilnuje przepełnienia przy zmianie znaku.
            return Inverse().Pow(checked(-exponent));
        }

        // Wynik zaczyna od 1.
        ExactComplex result = One;
        // Czynnik, który będziemy podnosić do kwadratu (szybkie potęgowanie).
        ExactComplex factor = this;
        // Przechodzimy po bitach wykładnika, za każdym razem dzieląc go przez 2.
        for (int n = exponent; n > 0; n >>= 1)
        {
            // Bit równy 1: ta potęga dwójki wchodzi do wyniku.
            if ((n & 1) == 1)
            {
                // Mnożymy wynik przez bieżący czynnik.
                result *= factor;
            }

            // Gdy zostały jeszcze bity, przygotowujemy następną potęgę.
            if (n > 1)
            {
                // Czynnik do kwadratu: z, z², z⁴, z⁸, …
                factor *= factor;
            }
        }

        // Zwracamy potęgę.
        return result;
    }

    /// <summary>A real number as a complex number.</summary>
    // Niejawna zamiana liczby rzeczywistej (z pierwiastkiem) na zespoloną.
    public static implicit operator ExactComplex(QuadraticSurd value) => new(value, QuadraticSurd.Zero);

    /// <summary>A rational number as a complex number.</summary>
    // Niejawna zamiana ułamka na liczbę zespoloną.
    public static implicit operator ExactComplex(BigRational value) => new(new QuadraticSurd(value), QuadraticSurd.Zero);

    /// <summary>An integer as a complex number.</summary>
    // Niejawna zamiana liczby całkowitej na zespoloną.
    public static implicit operator ExactComplex(int value) => new(value, QuadraticSurd.Zero);

    /// <summary>The sign-changed number.</summary>
    // Liczba przeciwna: obie części zmieniają znak.
    public static ExactComplex operator -(ExactComplex value) => new(-value.Real, -value.Imaginary);

    /// <summary>The sum.</summary>
    // Suma: dodajemy osobno części rzeczywiste i urojone.
    public static ExactComplex operator +(ExactComplex left, ExactComplex right) =>
        new(left.Real + right.Real, left.Imaginary + right.Imaginary);

    /// <summary>The difference.</summary>
    // Różnica: odejmujemy osobno części rzeczywiste i urojone.
    public static ExactComplex operator -(ExactComplex left, ExactComplex right) =>
        new(left.Real - right.Real, left.Imaginary - right.Imaginary);

    /// <summary>The product (a + bj)(c + dj) = (ac − bd) + (ad + bc)j.</summary>
    // Iloczyn (a + bj)(c + dj) = (ac − bd) + (ad + bc)j, bo j² = −1.
    public static ExactComplex operator *(ExactComplex left, ExactComplex right) =>
        new(
            (left.Real * right.Real) - (left.Imaginary * right.Imaginary),
            (left.Real * right.Imaginary) + (left.Imaginary * right.Real));

    /// <summary>The quotient, by multiplying with the conjugate of the divisor.</summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    // Iloraz: mnożymy przez odwrotność dzielnika.
    public static ExactComplex operator /(ExactComplex left, ExactComplex right) => left * right.Inverse();

    /// <summary>Structural (= mathematical) equality.</summary>
    // Operator == porównuje wartości.
    public static bool operator ==(ExactComplex left, ExactComplex right) => left.Equals(right);

    /// <summary>Structural (= mathematical) inequality.</summary>
    // Operator != to zaprzeczenie równości.
    public static bool operator !=(ExactComplex left, ExactComplex right) => !left.Equals(right);

    /// <inheritdoc/>
    // Równe, gdy równe są obie części.
    public bool Equals(ExactComplex other) => Real.Equals(other.Real) && Imaginary.Equals(other.Imaginary);

    /// <inheritdoc/>
    // Równość z dowolnym obiektem: musi to być ExactComplex o tej samej wartości.
    public override bool Equals(object? obj) => obj is ExactComplex other && Equals(other);

    /// <inheritdoc/>
    // Skrót do słowników, zgodny z Equals.
    public override int GetHashCode() => HashCode.Combine(Real, Imaginary);

    /// <summary>Plain text such as <c>-2 + 3j</c>.</summary>
    // Tekst liczby, np. "-2 + 3j".
    public override string ToString()
    {
        // Liczba rzeczywista: wystarczy część rzeczywista.
        if (IsReal)
        {
            // Zwracamy tekst części rzeczywistej.
            return Real.ToString();
        }

        // Tekst części urojonej: "j", "-j", "3j" albo w nawiasie, gdy jest pierwiastek, np. "(√2/2)j".
        string imaginary = Imaginary.IsRational
            ? (Imaginary.Rational == BigRational.One ? "j" : Imaginary.Rational == -BigRational.One ? "-j" : Imaginary + "j")
            : "(" + Imaginary + ")j";
        // Bez części rzeczywistej zostaje sama część urojona.
        if (Real.IsZero)
        {
            // Zwracamy np. "3j".
            return imaginary;
        }

        // Łączymy części: minus części urojonej zamieniamy na „ − ”, inaczej piszemy „ + ”.
        return imaginary.StartsWith('-') ? $"{Real} - {imaginary[1..]}" : $"{Real} + {imaginary}";
    }
}
