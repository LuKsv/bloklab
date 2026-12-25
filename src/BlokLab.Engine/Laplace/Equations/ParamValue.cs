// BigInteger; potem przestrzenie nazw algebry i wzorów.
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A coefficient of a differential equation: a number or an expression of the parameters (constants such as A, R, L, ω),
/// kept as a <see cref="RationalFunction"/> without s and t. Helpers for the sign, the square root and the display.
/// </summary>
// Pomocnicze działania na wartościach z parametrami; klasa statyczna.
public static class ParamValue
{
    /// <summary>The number as a coefficient.</summary>
    // Liczba jako wartość.
    public static RationalFunction Of(BigRational value) => RationalFunction.Constant(value);

    /// <summary>The value when it has no parameters, otherwise null.</summary>
    // Wartość jako liczba albo null (gdy ma parametry).
    public static BigRational? AsNumber(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Bez zmiennych: liczymy.
        return value.Variables.Count == 0 ? value.Evaluate(new Dictionary<Symbol, BigRational>()) : null;
    }

    /// <summary>True when the value has no parameters.</summary>
    // Czy liczba.
    public static bool IsNumber(RationalFunction value) => AsNumber(value) is not null;

    /// <summary>True when the value is written with a minus in front: a negative number, or every term of the numerator negative (−A, −R/L).</summary>
    // Czy ujemna (wszystkie współczynniki licznika ujemne).
    public static bool IsNegative(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Judged on the form that is shown (a root defined for the task may move to the denominator).
        RationalFunction shown = Surds.ForDisplay(value);
        // Wynik.
        return !shown.IsZero && shown.Numerator.Terms.All(t => t.Coefficient.Sign < 0);
    }

    /// <summary>The value without the minus in front (see <see cref="IsNegative"/>).</summary>
    // Wartość bezwzględna.
    public static RationalFunction Abs(RationalFunction value) => IsNegative(value) ? -value : value;

    /// <summary>True for the constant 1.</summary>
    // Czy jeden.
    public static bool IsOne(RationalFunction value) => value == RationalFunction.One;

    /// <summary>The square root when the value is a square of a rational function made of single terms (4, ω², 9a²/4), otherwise null.</summary>
    // Pierwiastek kwadratowy albo null.
    public static RationalFunction? SquareRoot(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Zero…
        if (value.IsZero)
        {
            // …zero.
            return RationalFunction.Zero;
        }

        // Pierwiastek licznika.
        Polynomial? top = SquareRoot(value.Numerator);
        // Pierwiastek mianownika.
        Polynomial? bottom = SquareRoot(value.Denominator);
        // Wynik albo null.
        return top is null || bottom is null ? null : new RationalFunction(top, bottom);
    }

    /// <summary>The value for display; a number is shown as a fraction.</summary>
    // Wartość jako wzór.
    public static MathNode Node(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Liczba albo ułamek.
        return AsNumber(value) is { } number ? new MathNode.Number(number) : DisplayBuilder.FromRational(Surds.ForDisplay(value));
    }

    /// <summary>The value with its sign, standing alone: <c>−1/2</c>, <c>A</c>, <c>−E/R</c>.</summary>
    // Wartość ze znakiem jako wzór.
    public static MathNode Signed(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Liczba albo ułamek.
        return AsNumber(value) is { } number ? MathNode.FromNumber(number) : DisplayBuilder.FromRational(Surds.ForDisplay(value));
    }

    /// <summary>
    /// <paramref name="magnitude"/> · <paramref name="factor"/> as on paper: the factor alone for 1, a sum of parameters in
    /// parentheses (<c>(A + B)e^(−t)</c>), a fraction of parameters before the factor (<c>A/R · t</c>).
    /// </summary>
    // Moduł razy czynnik.
    public static MathNode Times(RationalFunction magnitude, MathNode factor)
    {
        // Moduł nie null.
        ArgumentNullException.ThrowIfNull(magnitude);
        // Czynnik nie null.
        ArgumentNullException.ThrowIfNull(factor);
        // Jeden…
        if (IsOne(magnitude))
        {
            // …sam czynnik.
            return factor;
        }

        // Iloczyn (suma w nawiasie).
        return MathNode.ProductOf(Factor(magnitude), factor is MathNode.Sum ? new MathNode.Group(factor) : factor);
    }

    /// <summary>The value as a factor of a product: a sum in parentheses.</summary>
    // Wartość jako czynnik (suma w nawiasie).
    public static MathNode Factor(RationalFunction value)
    {
        // Wzór.
        MathNode node = Node(value);
        // W nawiasie, gdy suma.
        return node is MathNode.Sum ? new MathNode.Group(node) : node;
    }

    /// <summary>The value as a part of a sum: the sign and the magnitude.</summary>
    // Składnik sumy ze znakiem.
    public static MathNode.SumTerm Term(RationalFunction value, MathNode factor) =>
        new(IsNegative(value), Times(Abs(value), factor));

    /// <summary>
    /// The denominator shared by every nonzero value when there are at least two of them and it is a sum of parameters
    /// (<c>a² + ω²</c>), as a value to take out before a parenthesis; otherwise null.
    /// </summary>
    // Wspólny mianownik kilku wartości albo null.
    public static RationalFunction? SharedDenominator(IEnumerable<RationalFunction> values)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(values);
        // Niezerowe.
        List<RationalFunction> nonzero = [.. values.Where(v => !v.IsZero)];
        // Mniej niż dwie…
        if (nonzero.Count < 2)
        {
            // …null.
            return null;
        }

        // Mianownik pierwszej.
        Polynomial bottom = nonzero[0].Denominator;
        // Prosty albo różne…
        if (bottom.Terms.Count < 2 || nonzero.Any(v => v.Denominator != bottom || Surds.ForDisplay(v) != v))
        {
            // …null.
            return null;
        }

        // Wspólny mianownik.
        return new RationalFunction(bottom, Polynomial.One);
    }

    /// <summary>The names of the parameters in the value.</summary>
    // Nazwy parametrów.
    public static IEnumerable<string> Names(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Nazwy.
        return value.Variables.Select(v => v.Name);
    }

    // √(c·x₁^(2k₁)…) for a single term with a square coefficient and even powers.
    private static Polynomial? SquareRoot(Polynomial polynomial)
    {
        // Nie jeden wyraz albo ujemny…
        if (polynomial.Terms is not [(Monomial monomial, BigRational coefficient)] || coefficient.Sign < 0)
        {
            // …null.
            return null;
        }

        // Współczynnik nie kwadrat albo potęgi nieparzyste…
        if (Sqrt(coefficient.Numerator) is not { } top || Sqrt(coefficient.Denominator) is not { } bottom || monomial.Factors.Any(f => f.Exponent % 2 != 0))
        {
            // …null.
            return null;
        }

        // Połowy potęg.
        Monomial root = Monomial.FromFactors(monomial.Factors.Select(f => (f.Symbol, f.Exponent / 2)));
        // Pierwiastek.
        return Polynomial.FromTerms([(root, new BigRational(top, bottom))]);
    }

    // Pierwiastek całkowity albo null.
    private static BigInteger? Sqrt(BigInteger value)
    {
        // Ujemna…
        if (value.Sign < 0)
        {
            // …null.
            return null;
        }

        // 0 albo 1…
        if (value < 2)
        {
            // …ona sama.
            return value;
        }

        // Newton's method on integers: from above down to ⌊√value⌋.
        BigInteger x = value;
        // Przybliżenie.
        BigInteger y = (x + 1) / 2;
        // Dopóki maleje…
        while (y < x)
        {
            // …dalej…
            x = y;
            // …krok.
            y = (x + (value / x)) / 2;
        }

        // Dokładny albo null.
        return x * x == value ? x : null;
    }
}
