// Biblioteki: formatowanie liczb, BigInteger i Complex, ułamki dokładne i wzory.
using System.Globalization;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// Approximate values written with 4 significant digits and the decimal comma (LTR-018): −0,6823, 0,3412 + 1,162j, 0,4172e^(−0,6823t).
/// Only the display is rounded; every calculation keeps full double precision.
/// </summary>
// Zapis wartości przybliżonych: zaokrąglenie do 4 cyfr znaczących i wzory z liczbami dziesiętnymi.
internal static class ApproximateDisplay
{
    /// <summary>The number of significant digits shown.</summary>
    // Liczba cyfr znaczących w wynikach przybliżonych.
    internal const int Digits = 4;

    // Symbol t do wzorów.
    private static readonly MathNode T = new MathNode.Symbol("t");

    /// <summary>The value rounded to <see cref="Digits"/> significant digits, as an exact decimal.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not finite.</exception>
    // Zaokrągla liczbę zmiennoprzecinkową do 4 cyfr znaczących i zwraca ją jako ułamek dokładny.
    internal static BigRational Round(double value)
    {
        // Nieskończoność i NaN nie mają zapisu.
        if (!double.IsFinite(value))
        {
            // Błąd programu: pokazujemy tylko liczby skończone.
            throw new ArgumentOutOfRangeException(nameof(value), "Only finite values are shown.");
        }

        // Zero zostaje zerem.
        if (value == 0)
        {
            // Zwracamy zero.
            return BigRational.Zero;
        }

        // "E3" rounds the exact binary value correctly to 4 significant digits: 6.823E-001.
        string text = Math.Abs(value).ToString("E" + (Digits - 1).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        // Pozycja litery E w zapisie wykładniczym.
        int e = text.IndexOf('E', StringComparison.Ordinal);
        // Cyfry mantysy bez kropki jako liczba całkowita.
        BigInteger digits = BigInteger.Parse(text[..e].Replace(".", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
        // Wykładnik dziesiątki (przesunięty o cyfry po kropce).
        int power = int.Parse(text[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) - (Digits - 1);
        // Moduł: cyfry razy 10 do potęgi (albo przez 10 do potęgi ujemnej).
        BigRational magnitude = power >= 0 ? new BigRational(digits * BigInteger.Pow(10, power)) : new BigRational(digits, BigInteger.Pow(10, -power));
        // Przywracamy znak.
        return value < 0 ? -magnitude : magnitude;
    }

    /// <summary>The number with 4 significant digits; a negative one as −|x|.</summary>
    // Liczba jako wzór w zapisie dziesiętnym.
    internal static MathNode Number(double value) => MathNode.FromNumber(Round(value), NumberStyle.Decimal);

    /// <summary>The number as text: −0,6823.</summary>
    // Liczba jako tekst.
    internal static string Text(double value) => UnicodeFormatter.Format(Number(value));

    /// <summary>The complex number a ± bj with 4 significant digits; zero parts are left out.</summary>
    // Liczba zespolona jako wzór a + bj.
    internal static MathNode Complex(Complex value)
    {
        // Część rzeczywista po zaokrągleniu.
        BigRational real = Round(value.Real);
        // Część urojona po zaokrągleniu.
        BigRational imaginary = Round(value.Imaginary);
        // Bez części urojonej to liczba rzeczywista.
        if (imaginary.IsZero)
        {
            // Sama część rzeczywista.
            return MathNode.FromNumber(real, NumberStyle.Decimal);
        }

        // Jednostka urojona j.
        MathNode j = new MathNode.Symbol("j");
        // Część urojona: j albo |b|·j.
        MathNode part = imaginary.Abs() == BigRational.One ? j : MathNode.ProductOf(new MathNode.Number(imaginary.Abs(), NumberStyle.Decimal), j);
        // Składniki sumy.
        List<MathNode.SumTerm> terms = [];
        // Część rzeczywista, gdy nie jest zerem.
        if (!real.IsZero)
        {
            // Składnik rzeczywisty ze znakiem.
            terms.Add(new MathNode.SumTerm(real.Sign < 0, new MathNode.Number(real.Abs(), NumberStyle.Decimal)));
        }

        // Składnik urojony ze znakiem.
        terms.Add(new MathNode.SumTerm(imaginary.Sign < 0, part));
        // Jeden dodatni składnik bez sumy, inaczej suma.
        return terms is [{ Negative: false } single] ? single.Node : MathNode.SumOf(terms);
    }

    /// <summary>The complex number as text: 0,3412 + 1,162j.</summary>
    // Liczba zespolona jako tekst.
    internal static string Text(Complex value) => UnicodeFormatter.Format(Complex(value));

    /// <summary>The pole: exact when its factor factors exactly, otherwise with 4 significant digits.</summary>
    // Biegun: dokładny zapis, gdy znamy biegun dokładnie, inaczej przybliżony.
    internal static MathNode Pole(ApproximatePole pole) => pole.Exact is { } exact
        ? exact.IsReal ? ExactDisplay.FromSurd(exact.Real) : ExactDisplay.FromComplex(exact)
        : Complex(pole.Value);

    /// <summary>c·(factors) as a signed sum term: the factors alone for c = ±1, the number alone without factors.</summary>
    // Składnik sumy: zaokrąglony współczynnik razy czynniki (jedynkę pomijamy).
    internal static MathNode.SumTerm Term(double coefficient, IReadOnlyList<MathNode> factors)
    {
        // Współczynnik po zaokrągleniu.
        BigRational c = Round(coefficient);
        // Czynniki iloczynu.
        List<MathNode> parts = [];
        // Liczbę piszemy, gdy nie jest jedynką albo nie ma innych czynników.
        if (c.Abs() != BigRational.One || factors.Count == 0)
        {
            // Moduł współczynnika.
            parts.Add(new MathNode.Number(c.Abs(), NumberStyle.Decimal));
        }

        // Dla każdego czynnika.
        foreach (MathNode factor in factors)
        {
            // Iloczyn rozwijamy, żeby nie było iloczynu w iloczynie.
            if (factor is MathNode.Product product)
            {
                // Dodajemy jego czynniki.
                parts.AddRange(product.Factors);
            }
            // Inny wzór.
            else
            {
                // Dodajemy go w całości.
                parts.Add(factor);
            }
        }

        // Składnik ze znakiem: jeden czynnik albo iloczyn.
        return new MathNode.SumTerm(c.Sign < 0, parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts));
    }

    /// <summary>A sum of signed terms: 0 when empty, the term itself when it is one positive term.</summary>
    // Suma składników: zero, jeden składnik albo suma.
    internal static MathNode Sum(IReadOnlyList<MathNode.SumTerm> terms) => terms switch
    {
        // Brak składników to zero.
        [] => new MathNode.Number(BigRational.Zero),
        // Jeden dodatni składnik bez sumy.
        [{ Negative: false } single] => single.Node,
        // Inaczej suma.
        _ => MathNode.SumOf(terms),
    };

    /// <summary>c·x: x for c = 1, −x for c = −1.</summary>
    // Współczynnik razy wzór.
    internal static MathNode Times(double coefficient, MathNode factor) => Sum([Term(coefficient, [factor])]);

    /// <summary>tᵐ: nothing for m = 0, t for m = 1.</summary>
    // Potęga t jako lista czynników.
    internal static IEnumerable<MathNode> PowerOfT(int power) => power switch
    {
        // t⁰ = 1: brak czynnika.
        0 => [],
        // t¹ = t.
        1 => [T],
        // tⁿ.
        _ => [new MathNode.Power(T, new MathNode.Number(power))],
    };

    /// <summary>e^(rt) with the rate rounded; nothing for r = 0.</summary>
    // e^(at) jako czynnik (brak, gdy a = 0).
    internal static IEnumerable<MathNode> Exponential(double rate) => Round(rate).IsZero ? [] : [new MathNode.Power(new MathNode.Symbol("e"), Times(rate, T))];

    /// <summary>e^((σ + jω)t) of a complex pole, e^(σt) of a real one.</summary>
    // e^(pt) z biegunem zespolonym (albo rzeczywistym).
    internal static MathNode ComplexExponential(Complex pole) => pole.Imaginary == 0
        ? Exponential(pole.Real).DefaultIfEmpty(new MathNode.Number(BigRational.One)).First()
        : new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(new MathNode.Group(Complex(pole)), T));

    /// <summary>cos(ωt) or sin(ωt) with ω rounded.</summary>
    // Funkcja sin/cos z argumentem ωt.
    internal static MathNode Wave(string name, double frequency) => new MathNode.Function(name, Times(frequency, T));

    /// <summary>A small number for the text of a check: 2,1·10⁻⁹.</summary>
    // Liczba w zapisie naukowym z jedną cyfrą po przecinku, np. 1,2·10⁻⁹.
    internal static string Scientific(double value)
    {
        // Zero bez wykładnika.
        if (value == 0)
        {
            // Zwracamy 0.
            return "0";
        }

        // Zapis wykładniczy .NET z jedną cyfrą po kropce.
        string text = value.ToString("E1", CultureInfo.InvariantCulture);
        // Pozycja litery E.
        int e = text.IndexOf('E', StringComparison.Ordinal);
        // Mantysa z polskim przecinkiem i znakiem minus.
        string mantissa = text[..e].Replace('.', ',').Replace('-', '−');
        // Wykładnik.
        int exponent = int.Parse(text[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        // Wykładnik 0 pomijamy, inaczej mantysa·10 do potęgi.
        return exponent == 0 ? mantissa : $"{mantissa}·10{Superscript(exponent)}";
    }

    /// <summary>The integer in superscript digits: ⁻⁹, ¹².</summary>
    // Liczba całkowita jako wykładnik (cyfry górne).
    internal static string Superscript(int value) =>
        (value < 0 ? "⁻" : string.Empty) + string.Concat(Math.Abs(value).ToString(CultureInfo.InvariantCulture).Select(c => "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0']));

    /// <summary>The integer in subscript digits: ₁₂.</summary>
    // Liczba całkowita jako indeks (cyfry dolne).
    internal static string Subscript(int value) => string.Concat(value.ToString(CultureInfo.InvariantCulture).Select(c => (char)('₀' + (c - '0'))));
}
