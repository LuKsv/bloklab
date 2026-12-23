// Biblioteki: kultura niezależna od systemu i duże liczby całkowite.
using System.Globalization;
using System.Numerics;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>Digits of display numbers, shared by the formatters (culture-independent).</summary>
// Wspólne zamiany liczb na tekst dla wszystkich formaterów (klasa wewnętrzna).
internal static class NumberText
{
    /// <summary>The digits of a non-negative integer.</summary>
    // Cyfry liczby całkowitej, zawsze tak samo niezależnie od ustawień Windows.
    public static string Integer(BigInteger value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The finite decimal expansion of a non-negative value with <paramref name="separator"/> before the fraction digits,
    /// e.g. <c>0.5</c>, <c>2.75</c>; the value must have one (<see cref="MathNode.HasFiniteDecimal"/>).
    /// </summary>
    // Rozwinięcie dziesiętne liczby (musi być skończone), np. 2,75.
    public static string Decimal(BigRational value, char separator)
    {
        // Liczba całkowita…
        if (value.IsInteger)
        {
            // …to same cyfry.
            return Integer(value.Numerator);
        }

        // Scale by 10^k until the value is an integer; k is the number of fraction digits.
        // Mianownik liczby.
        BigInteger denominator = value.Denominator;
        // Liczba cyfr po przecinku.
        int digits = 0;
        // Mnożnik 10^k.
        BigInteger scale = BigInteger.One;
        // Mnożymy przez 10, aż mianownik będzie dzielił mnożnik (wtedy wynik jest całkowity).
        while (!(scale % denominator).IsZero)
        {
            // Kolejna potęga dziesiątki.
            scale *= 10;
            // Jedna cyfra po przecinku więcej.
            digits++;
        }

        // Cyfry liczby pomnożonej przez 10^k, z zerami z przodu (np. 05 dla 0,5).
        string scaled = Integer(value.Numerator * (scale / denominator)).PadLeft(digits + 1, '0');
        // Wstawiamy separator przed ostatnimi k cyframi.
        return string.Concat(scaled.AsSpan(0, scaled.Length - digits), separator.ToString(), scaled.AsSpan(scaled.Length - digits));
    }
}
