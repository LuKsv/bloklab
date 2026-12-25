// Biblioteki: niezmienne tablice, formatowanie, Complex, ułamki, wzory i pierwiastki.
using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>Writes poles and zeros the way they are written in class: <c>−2</c>, <c>−1/2</c>, <c>−1 ± 2j</c>, <c>−3 (×2)</c>.</summary>
// Zapis pierwiastków wielomianu jako tekst (pary sprzężone z ±, krotność ×n).
public static class RootText
{
    // Tolerancja porównań liczb przybliżonych.
    private const double Tolerance = 1e-9;

    /// <summary>
    /// One text per root (a conjugate pair is written once with ±), in the order of the roots. Exact fractions follow
    /// <paramref name="numbers"/> (<c>−1/2</c> or <c>−0,5</c>).
    /// </summary>
    // Zamienia pierwiastki na teksty.
    public static ImmutableArray<string> Format(IEnumerable<PolynomialRoot> roots, NumberFormat? numbers = null)
    {
        // Pierwiastki muszą być podane.
        ArgumentNullException.ThrowIfNull(roots);
        // Lista pierwiastków.
        List<PolynomialRoot> list = [.. roots];
        // Teksty wynikowe.
        List<string> texts = [];
        // Pierwiastki już zapisane w parze.
        bool[] used = new bool[list.Count];
        // Dla każdego pierwiastka.
        for (int i = 0; i < list.Count; i++)
        {
            // Zapisany w parze: pomijamy.
            if (used[i])
            {
                // Dalej.
                continue;
            }

            // Pierwiastek.
            PolynomialRoot root = list[i];
            // Jego tekst.
            string text;
            // Pierwiastek dokładny.
            if (root.Exact is { } exact)
            {
                // Zapis ułamka.
                text = Exact(exact, numbers);
            }
            // Rzeczywisty przybliżony.
            else if (Math.Abs(root.Value.Imaginary) <= Tolerance)
            {
                // Zapis liczby.
                text = Number(root.Value.Real);
            }
            // Zespolony przybliżony.
            else
            {
                // Szukamy sprzężonego.
                int partner = IndexOfConjugate(list, used, i);
                // Jest para.
                if (partner >= 0)
                {
                    // Sprzężony już zapisany.
                    used[partner] = true;
                }

                // The pair is written from its member with the positive imaginary part.
                text = Complex(root.Value.Real, Math.Abs(root.Value.Imaginary), pair: partner >= 0);
            }

            // Tekst z krotnością, gdy większa od 1.
            texts.Add(root.Multiplicity > 1 ? $"{text} (×{root.Multiplicity.ToString(CultureInfo.InvariantCulture)})" : text);
        }

        // Zwracamy teksty.
        return [.. texts];
    }

    // Indeks pierwiastka sprzężonego z tym samym krotnością (−1, gdy go nie ma).
    private static int IndexOfConjugate(List<PolynomialRoot> list, bool[] used, int index)
    {
        // Szukamy dalej na liście.
        for (int j = index + 1; j < list.Count; j++)
        {
            // Niezapisany, ta sama krotność, ta sama część rzeczywista i przeciwna urojona.
            if (!used[j]
                && list[j].Multiplicity == list[index].Multiplicity
                && Math.Abs(list[j].Value.Real - list[index].Value.Real) <= Tolerance * Math.Max(1, Math.Abs(list[index].Value.Real))
                && Math.Abs(list[j].Value.Imaginary + list[index].Value.Imaginary) <= Tolerance * Math.Max(1, Math.Abs(list[index].Value.Imaginary)))
            {
                // Znaleziony.
                return j;
            }
        }

        // Brak pary.
        return -1;
    }

    // Pierwiastek dokładny: liczba całkowita, ułamek albo zapis dziesiętny.
    private static string Exact(BigRational value, NumberFormat? numbers)
    {
        // Moduł w wybranym zapisie.
        string magnitude = !value.IsInteger && numbers is { Style: NumberStyle.Decimal }
            ? UnicodeFormatter.Format(numbers.Apply(new MathNode.Number(value.Abs())))
            : value.IsInteger
            ? value.Abs().Numerator.ToString(CultureInfo.InvariantCulture)
            : $"{value.Abs().Numerator.ToString(CultureInfo.InvariantCulture)}/{value.Denominator.ToString(CultureInfo.InvariantCulture)}";
        // Znak minus z przodu.
        return value.Sign < 0 ? "−" + magnitude : magnitude;
    }

    // Liczba z 4 miejscami po przecinku.
    private static string Number(double value)
    {
        // Zaokrąglenie.
        double rounded = Math.Round(value, 4);
        // Zapis z przecinkiem.
        string text = Math.Abs(rounded).ToString("0.####", CultureInfo.InvariantCulture).Replace('.', ',');
        // Znak minus z przodu.
        return rounded < 0 ? "−" + text : text;
    }

    // Liczba zespolona a ± bj.
    private static string Complex(double real, double imaginary, bool pair)
    {
        // Para: ±, pojedyncza: +.
        string sign = pair ? "±" : "+";
        // Część urojona: j albo b·j.
        string imag = Math.Abs(Math.Round(imaginary, 4) - 1) < Tolerance ? "j" : Number(imaginary) + "j";
        // Bez części rzeczywistej tylko ±bj.
        return Math.Abs(real) <= Tolerance ? $"{sign} {imag}".TrimStart() : $"{Number(real)} {sign} {imag}";
    }
}
