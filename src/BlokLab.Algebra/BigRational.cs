// Biblioteki: formatowanie liczb niezależne od języka systemu i liczby całkowite dowolnej wielkości (BigInteger).
using System.Globalization;
using System.Numerics;

// Przestrzeń nazw silnika algebry: liczby, wielomiany i funkcje wymierne.
namespace BlokLab.Algebra;

/// <summary>
/// Exact rational number with <see cref="BigInteger"/> numerator and denominator.
/// Always reduced, the denominator is always positive and zero is 0/1.
/// <c>default(BigRational)</c> equals <see cref="Zero"/>.
/// </summary>
// Dokładny ułamek p/q; struktura (typ wartościowy), którą można porównywać (IEquatable) i sortować (IComparable).
public readonly struct BigRational : IEquatable<BigRational>, IComparable<BigRational>
{
    // Zero only in default(BigRational); always read through Denominator, which maps it to 1.
    // Pole mianownika; prywatne (enkapsulacja), bo zero w nim oznacza „wartość domyślna”, a na zewnątrz zawsze widać 1.
    private readonly BigInteger _denominator;

    /// <summary>Creates the integer <paramref name="value"/>.</summary>
    // Konstruktor liczby całkowitej: ułamek value/1.
    public BigRational(BigInteger value)
    {
        // Licznik to sama liczba.
        Numerator = value;
        // Mianownik liczby całkowitej to 1.
        _denominator = BigInteger.One;
    }

    /// <summary>Creates <paramref name="numerator"/>/<paramref name="denominator"/> in lowest terms.</summary>
    /// <exception cref="ArgumentException">The denominator is zero.</exception>
    // Konstruktor ułamka licznik/mianownik; od razu go skraca.
    public BigRational(BigInteger numerator, BigInteger denominator)
    {
        // Ułamek z zerem w mianowniku nie istnieje.
        if (denominator.IsZero)
        {
            // Zgłaszamy wyjątek z nazwą złego argumentu.
            throw new ArgumentException("The denominator must not be zero.", nameof(denominator));
        }

        // Zero zapisujemy zawsze jednakowo: 0/1.
        if (numerator.IsZero)
        {
            // Licznik zero.
            Numerator = BigInteger.Zero;
            // Mianownik 1.
            _denominator = BigInteger.One;
            // Nie ma czego skracać, kończymy konstruktor.
            return;
        }

        // Mianownik ma być dodatni, więc minus przenosimy do licznika.
        if (denominator.Sign < 0)
        {
            // Zmieniamy znak licznika…
            numerator = -numerator;
            // …i mianownika; wartość ułamka się nie zmienia.
            denominator = -denominator;
        }

        // Największy wspólny dzielnik licznika i mianownika.
        BigInteger gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        // Skracamy licznik przez NWD.
        Numerator = numerator / gcd;
        // Skracamy mianownik przez NWD.
        _denominator = denominator / gcd;
    }

    // Trusted path: the caller guarantees lowest terms and a positive denominator.
    // Szybki konstruktor prywatny dla ułamka już skróconego (pomija liczenie NWD).
    private BigRational(BigInteger numerator, BigInteger denominator, bool alreadyReduced)
    {
        // Parametr służy tylko do odróżnienia konstruktora; jego wartość pomijamy.
        _ = alreadyReduced;
        // Zapisujemy licznik bez zmian.
        Numerator = numerator;
        // Zapisujemy mianownik bez zmian.
        _denominator = denominator;
    }

    /// <summary>The number 0.</summary>
    // Stała 0: wartość domyślna struktury.
    public static BigRational Zero => default;

    /// <summary>The number 1.</summary>
    // Stała 1, tworzona raz i przechowywana we właściwości statycznej.
    public static BigRational One { get; } = new(BigInteger.One);

    /// <summary>Numerator in lowest terms; carries the sign.</summary>
    // Licznik po skróceniu; to on niesie znak liczby.
    public BigInteger Numerator { get; }

    /// <summary>Denominator in lowest terms; always positive.</summary>
    // Mianownik po skróceniu; dla wartości domyślnej (pole = 0) zwraca 1.
    public BigInteger Denominator => _denominator.IsZero ? BigInteger.One : _denominator;

    /// <summary>True for 0.</summary>
    // Czy liczba to zero (wystarczy sprawdzić licznik).
    public bool IsZero => Numerator.IsZero;

    /// <summary>True when the denominator is 1.</summary>
    // Czy liczba jest całkowita (mianownik 1).
    public bool IsInteger => Denominator.IsOne;

    /// <summary>-1, 0 or 1.</summary>
    // Znak liczby: −1, 0 albo 1 (znak licznika).
    public int Sign => Numerator.Sign;

    /// <summary>Absolute value.</summary>
    // Wartość bezwzględna: liczba ujemna zmienia znak, inna zostaje.
    public BigRational Abs() => Numerator.Sign < 0 ? -this : this;

    /// <summary>1 / this.</summary>
    /// <exception cref="DivideByZeroException">The value is zero.</exception>
    // Odwrotność 1/x.
    public BigRational Inverse()
    {
        // Zero nie ma odwrotności.
        if (IsZero)
        {
            // Zgłaszamy dzielenie przez zero.
            throw new DivideByZeroException("Zero has no inverse.");
        }

        // Zamieniamy licznik z mianownikiem; przy liczbie ujemnej przenosimy minus do nowego licznika.
        return Numerator.Sign > 0
            ? new BigRational(Denominator, Numerator, alreadyReduced: true)
            : new BigRational(-Denominator, -Numerator, alreadyReduced: true);
    }

    /// <summary>this^<paramref name="exponent"/>; a negative exponent inverts first. x^0 = 1 (also 0^0).</summary>
    /// <exception cref="DivideByZeroException">Zero raised to a negative exponent.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The exponent is <see cref="int.MinValue"/>.</exception>
    // Potęga o wykładniku całkowitym.
    public BigRational Pow(int exponent)
    {
        // Najmniejszej liczby int nie da się zanegować, więc ją odrzucamy.
        if (exponent == int.MinValue)
        {
            // Zgłaszamy wykładnik spoza zakresu.
            throw new ArgumentOutOfRangeException(nameof(exponent), "The exponent is out of range.");
        }

        // Wykładnik ujemny: x^(−n) = (1/x)^n.
        if (exponent < 0)
        {
            // Odwracamy i podnosimy do potęgi dodatniej.
            return Inverse().Pow(-exponent);
        }

        // Powers of coprime integers stay coprime, so the result is already reduced.
        // Podnosimy osobno licznik i mianownik; potęgi liczb względnie pierwszych są względnie pierwsze, więc nie skracamy.
        return new BigRational(BigInteger.Pow(Numerator, exponent), BigInteger.Pow(Denominator, exponent), alreadyReduced: true);
    }

    /// <summary>Negation.</summary>
    // Operator minus jednoargumentowy: zmienia znak licznika.
    public static BigRational operator -(BigRational value) =>
        new(-value.Numerator, value.Denominator, alreadyReduced: true);

    /// <summary>Exact sum.</summary>
    // Dodawanie: przy wspólnym mianowniku dodajemy liczniki, inaczej sprowadzamy do mianownika b·d (a/b + c/d = (ad + cb)/bd).
    public static BigRational operator +(BigRational left, BigRational right) =>
        left.Denominator == right.Denominator
            ? new BigRational(left.Numerator + right.Numerator, left.Denominator)
            : new BigRational(
                (left.Numerator * right.Denominator) + (right.Numerator * left.Denominator),
                left.Denominator * right.Denominator);

    /// <summary>Exact difference.</summary>
    // Odejmowanie to dodanie liczby przeciwnej.
    public static BigRational operator -(BigRational left, BigRational right) => left + -right;

    /// <summary>Exact product.</summary>
    // Mnożenie: licznik razy licznik i mianownik razy mianownik (konstruktor skraca wynik).
    public static BigRational operator *(BigRational left, BigRational right) =>
        new(left.Numerator * right.Numerator, left.Denominator * right.Denominator);

    /// <summary>Exact quotient.</summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    // Dzielenie ułamków.
    public static BigRational operator /(BigRational left, BigRational right)
    {
        // Przez zero dzielić nie wolno.
        if (right.IsZero)
        {
            // Zgłaszamy dzielenie przez zero.
            throw new DivideByZeroException("Division by zero.");
        }

        // a/b : c/d = (a·d)/(b·c), czyli mnożymy przez odwrotność.
        return new BigRational(left.Numerator * right.Denominator, left.Denominator * right.Numerator);
    }

    /// <summary>Less than.</summary>
    // Operator „mniejsze” korzysta z CompareTo.
    public static bool operator <(BigRational left, BigRational right) => left.CompareTo(right) < 0;

    /// <summary>Greater than.</summary>
    // Operator „większe”.
    public static bool operator >(BigRational left, BigRational right) => left.CompareTo(right) > 0;

    /// <summary>Less than or equal.</summary>
    // Operator „mniejsze lub równe”.
    public static bool operator <=(BigRational left, BigRational right) => left.CompareTo(right) <= 0;

    /// <summary>Greater than or equal.</summary>
    // Operator „większe lub równe”.
    public static bool operator >=(BigRational left, BigRational right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    // Porównanie dwóch ułamków (interfejs IComparable): przy równych mianownikach porównujemy liczniki, inaczej mnożymy na krzyż a·d ? c·b.
    public int CompareTo(BigRational other) =>
        Denominator == other.Denominator
            ? Numerator.CompareTo(other.Numerator)
            : (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator);

    /// <summary>
    /// Parses "3", "-2/5", "0.25", "0,5" (decimal comma), "−3/9" (Unicode minus), "+1.5/0.5".
    /// Grammar: optional sign (<c>+</c>, <c>-</c>, <c>−</c>), a decimal number, optionally <c>/</c> and a decimal number;
    /// a decimal number is ASCII digits with an optional <c>.</c> or <c>,</c> between digits.
    /// Whitespace is allowed around the whole text and around <c>/</c>.
    /// </summary>
    /// <exception cref="FormatException">The text is not a number in this form, or the denominator is zero.</exception>
    // Odczyt liczby z tekstu; przy złym tekście wyjątek FormatException.
    public static BigRational Parse(string text) =>
        TryParse(text, out BigRational value) ? value : throw new FormatException($"'{text}' is not a valid number.");

    /// <summary>Like <see cref="Parse"/>, but returns false instead of throwing.</summary>
    // Odczyt liczby z tekstu bez wyjątku: zwraca true/false, a wynik oddaje przez parametr out.
    public static bool TryParse(string? text, out BigRational value)
    {
        // Wartość na wypadek porażki.
        value = Zero;
        // Brak tekstu to nie liczba.
        if (text is null)
        {
            // Odczyt się nie udał.
            return false;
        }

        // Pracujemy na wycinku tekstu (bez kopiowania), bez spacji na brzegach.
        ReadOnlySpan<char> span = text.AsSpan().Trim();
        // Czy na początku stoi minus.
        bool negative = false;
        // Pierwszy znak może być znakiem liczby: +, - albo typograficzny minus −.
        if (!span.IsEmpty && span[0] is '+' or '-' or '−')
        {
            // Liczba jest ujemna, jeśli znak to nie plus.
            negative = span[0] != '+';
            // Odcinamy znak i czytamy dalej samą liczbę.
            span = span[1..];
        }

        // Szukamy kreski ułamkowej.
        int slash = span.IndexOf('/');
        // Licznik: cały tekst albo część przed kreską.
        ReadOnlySpan<char> numeratorText = slash < 0 ? span : span[..slash].TrimEnd();
        // Mianownik: "1", gdy nie ma kreski, albo część po kresce.
        ReadOnlySpan<char> denominatorText = slash < 0 ? "1" : span[(slash + 1)..].TrimStart();

        // Obie części muszą być liczbami dziesiętnymi, a mianownik nie może być zerem.
        if (!TryParseDecimal(numeratorText, out BigRational numerator)
            || !TryParseDecimal(denominatorText, out BigRational denominator)
            || denominator.IsZero)
        {
            // W przeciwnym razie tekst nie jest liczbą.
            return false;
        }

        // Wartość to iloraz licznika i mianownika.
        value = numerator / denominator;
        // Uwzględniamy minus z początku tekstu.
        if (negative)
        {
            // Zmieniamy znak wyniku.
            value = -value;
        }

        // Odczyt się udał.
        return true;
    }

    // Digits, optionally followed by '.' or ',' and more digits (ASCII only, no sign, no whitespace).
    // Odczyt liczby dziesiętnej typu "12", "0.25" albo "0,5" jako dokładnego ułamka.
    private static bool TryParseDecimal(ReadOnlySpan<char> text, out BigRational value)
    {
        // Wartość na wypadek porażki.
        value = Zero;
        // Pozycja kropki albo przecinka dziesiętnego (−1, gdy go nie ma).
        int separator = text.IndexOfAny('.', ',');
        // Część całkowita: przed separatorem.
        ReadOnlySpan<char> integerPart = separator < 0 ? text : text[..separator];
        // Część ułamkowa: po separatorze (pusta, gdy go nie ma).
        ReadOnlySpan<char> fractionPart = separator < 0 ? [] : text[(separator + 1)..];

        // Obie części muszą być samymi cyframi (część ułamkowa tylko wtedy, gdy jest separator).
        if (!IsAsciiDigits(integerPart) || (separator >= 0 && !IsAsciiDigits(fractionPart)))
        {
            // W przeciwnym razie to nie liczba.
            return false;
        }

        // Sklejamy cyfry obu części w jedną liczbę całkowitą, np. "0.25" → 25.
        BigInteger digits = BigInteger.Parse(string.Concat(integerPart, fractionPart), NumberStyles.None, CultureInfo.InvariantCulture);
        // Dzielimy przez 10 do potęgi liczby cyfr po przecinku, np. 25/100 = 1/4.
        value = new BigRational(digits, BigInteger.Pow(10, fractionPart.Length));
        // Odczyt się udał.
        return true;
    }

    // Czy tekst jest niepusty i składa się wyłącznie z cyfr 0–9.
    private static bool IsAsciiDigits(ReadOnlySpan<char> text) =>
        !text.IsEmpty && !text.ContainsAnyExceptInRange('0', '9');

    /// <summary>
    /// Nearest <see cref="double"/> (correctly rounded in the normal range), also when the numerator and
    /// denominator are far outside the <see cref="double"/> range; values beyond it give ±infinity or 0.
    /// For display and numerical work only (milestone M6); exact computations never use it.
    /// </summary>
    // Zamiana na najbliższą liczbę double, tylko do wykresów i obliczeń numerycznych.
    public double ToDouble()
    {
        // Zero to po prostu 0.0.
        if (IsZero)
        {
            // Zwracamy zero.
            return 0.0;
        }

        // Scale so that the integer quotient has about 64 significant bits, then undo the scaling exactly.
        // Licznik bez znaku (znak dodamy na końcu).
        BigInteger numerator = BigInteger.Abs(Numerator);
        // Mianownik (zawsze dodatni).
        BigInteger denominator = Denominator;
        // O ile bitów przesunąć, żeby iloraz miał około 64 bitów znaczących.
        long shift = 64 - (numerator.GetBitLength() - denominator.GetBitLength());
        // Przesunięcie dodatnie: mnożymy licznik przez 2^shift.
        if (shift > 0)
        {
            // Przesunięcie bitowe w lewo = mnożenie przez potęgę dwójki.
            numerator <<= (int)shift;
        }
        // Przesunięcie ujemne lub zero: mnożymy mianownik.
        else
        {
            // Mianownik razy 2^(−shift).
            denominator <<= (int)-shift;
        }

        // Sticky bit: a non-zero remainder sets the lowest bit, so an exact tie stays distinguishable below.
        // Dzielenie całkowite z resztą.
        BigInteger quotient = BigInteger.DivRem(numerator, denominator, out BigInteger remainder);
        // Niezerowa reszta oznacza, że wynik leży trochę wyżej.
        if (!remainder.IsZero)
        {
            // Ustawiamy najniższy bit, żeby zaokrąglenie „do parzystej” nie pomyliło się przy remisie.
            quotient |= BigInteger.One;
        }

        // Round to 53 significant bits (to nearest, ties to even) ourselves: the BigInteger to double
        // conversion truncates. A value below 2^54 converts to double exactly.
        // Ile bitów jest ponad 53 bity mantysy liczby double.
        int excess = (int)quotient.GetBitLength() - 53;
        // Mantysa: górne 53 bity ilorazu.
        BigInteger mantissa = quotient >> excess;
        // Odcięte dolne bity.
        BigInteger dropped = quotient - (mantissa << excess);
        // Połowa jednostki ostatniego miejsca: próg zaokrąglenia.
        BigInteger half = BigInteger.One << (excess - 1);
        // Zaokrąglamy w górę ponad połowę albo przy remisie, gdy mantysa jest nieparzysta (do parzystej).
        if (dropped > half || (dropped == half && !mantissa.IsEven))
        {
            // Zwiększamy mantysę o 1.
            mantissa += BigInteger.One;
        }

        // Wykładnik dwójki, który cofa wszystkie przesunięcia.
        long exponent = excess - shift;
        // Wartość = mantysa · 2^wykładnik (ScaleB mnoży przez potęgę dwójki dokładnie).
        double magnitude = Math.ScaleB((double)mantissa, (int)Math.Clamp(exponent, int.MinValue, int.MaxValue));
        // Przywracamy znak liczby.
        return Numerator.Sign < 0 ? -magnitude : magnitude;
    }

    /// <summary>Converts an <see cref="int"/> exactly.</summary>
    // Niejawna zamiana int → BigRational, żeby można było pisać np. x + 1.
    public static implicit operator BigRational(int value) => new(value);

    /// <summary>Converts a <see cref="long"/> exactly.</summary>
    // Niejawna zamiana long → BigRational.
    public static implicit operator BigRational(long value) => new(value);

    /// <summary>Converts a <see cref="BigInteger"/> exactly.</summary>
    // Niejawna zamiana BigInteger → BigRational.
    public static implicit operator BigRational(BigInteger value) => new(value);

    /// <summary>Value equality (both values are always in lowest terms).</summary>
    // Operator == porównuje wartości (przez Equals).
    public static bool operator ==(BigRational left, BigRational right) => left.Equals(right);

    /// <summary>Value inequality.</summary>
    // Operator != to zaprzeczenie równości.
    public static bool operator !=(BigRational left, BigRational right) => !left.Equals(right);

    /// <inheritdoc />
    // Równość: oba ułamki są skrócone, więc wystarczy porównać liczniki i mianowniki.
    public bool Equals(BigRational other) => Numerator == other.Numerator && Denominator == other.Denominator;

    /// <inheritdoc />
    // Równość z dowolnym obiektem: musi to być BigRational o tej samej wartości (nadpisanie metody z object).
    public override bool Equals(object? obj) => obj is BigRational other && Equals(other);

    /// <inheritdoc />
    // Skrót do słowników i zbiorów, zgodny z Equals.
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    /// <summary>Culture-independent text: "3", "-2/5".</summary>
    // Tekst liczby niezależny od ustawień regionalnych, np. "3" albo "-2/5".
    public override string ToString()
    {
        // Licznik jako tekst.
        string numerator = Numerator.ToString(CultureInfo.InvariantCulture);
        // Liczba całkowita to sam licznik, inaczej dopisujemy "/mianownik".
        return IsInteger ? numerator : numerator + "/" + Denominator.ToString(CultureInfo.InvariantCulture);
    }
}
