// Biblioteka z dużymi liczbami całkowitymi.
using System.Numerics;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// Display trees of exact numbers and of the usual functions of time in the school form (LAL-009): √2/2 instead of 1/√2,
/// (4 + 3√2)/2 over one bar, the minus before the fraction bar, and no coefficients 1 and −1 (e^(−t), not 1·e^(−1·t)).
/// </summary>
// Zamienia dokładne liczby i funkcje czasu na drzewa wzorów w postaci „szkolnej” (√2/2, e^(−t)).
public static class ExactDisplay
{
    /// <summary>
    /// The number a + b√d as a display tree: a common denominator under one bar (<c>(4 + 3√2)/2</c>), the coefficient 1 of the root
    /// left out (<c>√2/2</c>), a minus in front of the bar when every part is negative (<c>−(1 + √3)/2</c>).
    /// </summary>
    // Liczba a + b√d jako wzór: wspólny mianownik pod jedną kreską, bez współczynnika 1, minus przed kreską.
    public static MathNode FromSurd(QuadraticSurd value)
    {
        // Liczba wymierna…
        if (value.IsRational)
        {
            // …zwykły wzór liczby.
            return MathNode.FromNumber(value.Rational);
        }

        // Część wymierna a.
        BigRational a = value.Rational;
        // Współczynnik b przy pierwiastku.
        BigRational b = value.Irrational;
        // Wspólny mianownik obu części (NWW).
        BigInteger common = Lcm(a.Denominator, b.Denominator);
        // Licznik części wymiernej po sprowadzeniu do wspólnego mianownika.
        BigInteger rational = a.Numerator * (common / a.Denominator);
        // Licznik współczynnika po sprowadzeniu.
        BigInteger coefficient = b.Numerator * (common / b.Denominator);
        // Cała liczba ujemna (obie części ≤ 0) – minus wyciągamy przed ułamek.
        bool negative = rational.Sign <= 0 && coefficient.Sign < 0;
        // Jeśli tak…
        if (negative)
        {
            // …zmieniamy znak części wymiernej…
            rational = -rational;
            // …i współczynnika.
            coefficient = -coefficient;
        }

        // Węzeł pierwiastka √d.
        MathNode root = new MathNode.Root(new MathNode.Number(new BigRational(value.Radicand)));
        // Współczynnik 1 pomijamy (√2), inaczej iloczyn liczby i pierwiastka (3√2).
        MathNode irrational = BigInteger.Abs(coefficient).IsOne ? root : MathNode.ProductOf(new MathNode.Number(new BigRational(BigInteger.Abs(coefficient))), root);
        // Lista składników licznika.
        List<MathNode.SumTerm> terms = [];
        // Część wymierna różna od zera…
        if (!rational.IsZero)
        {
            // …trafia jako pierwszy składnik (ze znakiem).
            terms.Add(new MathNode.SumTerm(rational.Sign < 0, new MathNode.Number(new BigRational(BigInteger.Abs(rational)))));
        }

        // Dopisujemy składnik z pierwiastkiem (ze znakiem).
        terms.Add(new MathNode.SumTerm(coefficient.Sign < 0, irrational));
        // Jeden dodatni składnik to sam węzeł, inaczej suma.
        MathNode top = terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
        // Mianownik 1 pomijamy, inaczej ułamek.
        MathNode result = common.IsOne ? top : new MathNode.Fraction(top, new MathNode.Number(new BigRational(common)));
        // Na końcu minus przed całością, jeśli trzeba.
        return negative ? MathNode.Negate(result) : result;
    }

    /// <summary>The complex number re + im·j: <c>−2 + 3j</c>, <c>−1 + j√2</c>, <c>j/2</c>; zero parts are left out.</summary>
    // Liczba zespolona re + im·j jako wzór, np. −1 + j√2; zerowe części pomijamy.
    public static MathNode FromComplex(ExactComplex value)
    {
        // Węzeł jednostki urojonej j.
        MathNode j = new MathNode.Symbol("j");
        // Lista składników.
        List<MathNode.SumTerm> terms = [];
        // Część rzeczywista jest niezerowa (albo cała liczba to zero)…
        if (!value.Real.IsZero || value.Imaginary.IsZero)
        {
            // …zamieniamy ją na wzór.
            MathNode real = FromSurd(value.Real);
            // Jeśli to suma…
            if (real is MathNode.Sum parts)
            {
                // …dokładamy jej składniki osobno.
                terms.AddRange(parts.Terms);
            }
            // Inaczej…
            else
            {
                // …dodajemy ją jako jeden składnik.
                terms.Add(new MathNode.SumTerm(false, real));
            }
        }

        // Część urojona niezerowa…
        if (!value.Imaginary.IsZero)
        {
            // …czy jest ujemna…
            bool negative = value.Imaginary.Sign < 0;
            // …jej wartość bezwzględna…
            QuadraticSurd magnitude = negative ? -value.Imaginary : value.Imaginary;
            // Wymierna: współczynnik razy j (np. 3j, j/2); z pierwiastkiem: j razy liczba (w nawiasie, gdy to suma).
            MathNode imaginary = magnitude.IsRational
                ? CoefficientTimes(magnitude.Rational, j)
                : MathNode.ProductOf(j, magnitude.Rational.IsZero && magnitude.Irrational.Denominator.IsOne && magnitude.Irrational.Numerator.IsOne
                    ? FromSurd(magnitude)
                    : Grouped(FromSurd(magnitude)));
            // Dopisujemy część urojoną ze znakiem.
            terms.Add(new MathNode.SumTerm(negative, imaginary));
        }

        // Jeden dodatni składnik to sam węzeł, inaczej suma.
        return terms is [{ Negative: false } only] ? only.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    /// <summary>
    /// <paramref name="coefficient"/> times <paramref name="factor"/> without the coefficients 1 and −1: <c>t</c>, <c>−t</c>, <c>2t</c>, <c>−t/3</c>, <c>2t/3</c>.
    /// </summary>
    // Współczynnik razy czynnik bez pisania 1 i −1: t, −t, 2t, −t/3.
    public static MathNode CoefficientTimes(BigRational coefficient, MathNode factor)
    {
        // Czynnik nie może być null.
        ArgumentNullException.ThrowIfNull(factor);
        // Współczynnik zero…
        if (coefficient.IsZero)
        {
            // …daje liczbę 0.
            return new MathNode.Number(BigRational.Zero);
        }

        // Wartość bezwzględna współczynnika.
        BigRational magnitude = coefficient.Abs();
        // Jego licznik.
        BigInteger numerator = magnitude.Numerator;
        // Licznik 1 pomijamy, inaczej licznik razy czynnik.
        MathNode top = numerator.IsOne ? factor : MathNode.ProductOf(new MathNode.Number(new BigRational(numerator)), factor);
        // Mianownik 1 pomijamy, inaczej ułamek.
        MathNode result = magnitude.Denominator.IsOne ? top : new MathNode.Fraction(top, new MathNode.Number(new BigRational(magnitude.Denominator)));
        // Minus przed całością dla ujemnego współczynnika.
        return coefficient.Sign < 0 ? MathNode.Negate(result) : result;
    }

    /// <summary>The exponential e^(rate·variable) as written by hand: <c>e^(−t)</c>, <c>e^(−t/3)</c>, <c>e^(−2t)</c>, <c>e^(3t)</c>.</summary>
    // Funkcja wykładnicza e^(a·t) tak jak na kartce: e^(−t), e^(−2t).
    public static MathNode Exponential(BigRational rate, MathNode variable) =>
        new MathNode.Power(new MathNode.Symbol("e"), CoefficientTimes(rate, variable));

    /// <summary>A function of a multiple of the variable: <c>sin(3t)</c>, <c>cos(t)</c>, <c>sin(2t/3)</c>.</summary>
    // Funkcja wielokrotności zmiennej: sin(3t), cos(t).
    public static MathNode FunctionOf(string name, BigRational frequency, MathNode variable) =>
        new MathNode.Function(name, CoefficientTimes(frequency, variable));

    // Sumę bierzemy w nawias, inne węzły zostają.
    private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

    // NWW dwóch liczb: x/NWD·y.
    private static BigInteger Lcm(BigInteger x, BigInteger y) => x / BigInteger.GreatestCommonDivisor(x, y) * y;
}
