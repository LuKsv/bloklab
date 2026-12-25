// Biblioteki: niezmienne tablice i wielomiany.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>
/// The characteristic polynomial of a system: a polynomial in <c>s</c> whose coefficients are numbers or polynomials in parameters
/// (for example <c>s³ + 2s² + Ks + 1</c>). It is the input of the stability criteria.
/// </summary>
// Wielomian charakterystyczny: współczynniki przy potęgach s i parametry.
public sealed record CharacteristicPolynomial
{
    /// <summary>The highest degree the stability tools accept.</summary>
    // Największy stopień.
    public const int MaxDegree = 20;

    // Konstruktor prywatny.
    private CharacteristicPolynomial(Polynomial polynomial, ImmutableArray<Polynomial> coefficients, ImmutableArray<Symbol> parameters)
    {
        // Zapamiętujemy wielomian.
        Polynomial = polynomial;
        // Zapamiętujemy współczynniki.
        Coefficients = coefficients;
        // Zapamiętujemy parametry.
        Parameters = parameters;
    }

    /// <summary>The polynomial in <c>s</c> and the parameters.</summary>
    // Wielomian.
    public Polynomial Polynomial { get; }

    /// <summary>The coefficients from <c>sⁿ</c> down to <c>s⁰</c> (the first is not zero); each is a polynomial in the parameters.</summary>
    // Współczynniki od najwyższej potęgi.
    public ImmutableArray<Polynomial> Coefficients { get; }

    /// <summary>The symbols other than <c>s</c>, in the usual order.</summary>
    // Parametry (litery poza s).
    public ImmutableArray<Symbol> Parameters { get; }

    /// <summary>The degree in <c>s</c> (at least 1).</summary>
    // Stopień.
    public int Degree => Coefficients.Length - 1;

    /// <summary>Whether no parameter occurs (all coefficients are numbers).</summary>
    // Czy bez parametrów.
    public bool IsNumeric => Parameters.IsEmpty;

    /// <summary>Reads the text typed by the student; a mistake gives a Polish message saying what to change.</summary>
    // Odczyt wielomianu z tekstu.
    public static CharacteristicInput Parse(string text)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Pusty tekst.
        if (string.IsNullOrWhiteSpace(text))
        {
            // Komunikat z przykładem.
            return CharacteristicInput.Fail("Wpisz wielomian, na przykład s^3 + 2s^2 + K*s + 1.");
        }

        // Parsujemy wyrażenie.
        BlokLab.Algebra.Parsing.ParseResult parsed = BlokLab.Algebra.Parsing.ExprParser.Parse(text);
        // Błędny zapis.
        if (!parsed.IsSuccess)
        {
            // Komunikaty parsera.
            return CharacteristicInput.Fail(string.Join(" ", parsed.Errors.Select(error => error.Message)));
        }

        // Zamiana może się nie udać.
        try
        {
            // Z funkcji wymiernej.
            return FromTransfer(parsed.Value.ToRationalFunction());
        }
        // Dzielenie przez zero.
        catch (DivideByZeroException)
        {
            // Komunikat.
            return CharacteristicInput.Fail("Wielomian zawiera dzielenie przez zero.");
        }
    }

    /// <summary>
    /// Takes the denominator of a transfer function (the „weź mianownik z wyniku schematu” button); the numerator is ignored.
    /// A function whose denominator is only a number is a polynomial itself and is taken as it is.
    /// </summary>
    // Wielomian z funkcji wymiernej (mianownik tylko liczbowy).
    public static CharacteristicInput FromTransfer(RationalFunction function)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Mianownik stały.
        if (function.Denominator.IsConstant)
        {
            // A polynomial written with numeric divisions, e.g. s^2/2 + 1.
            BigRational divisor = function.Denominator.Terms[0].Coefficient;
            // Mnożymy przez odwrotność dzielnika.
            return FromPolynomial(function.Numerator * (BigRational.One / divisor));
        }

        // Inaczej wielomian charakterystyczny to mianownik.
        return FromPolynomial(function.Denominator);
    }

    /// <summary>Checks a polynomial: not zero, with the variable <c>s</c>, not too high.</summary>
    // Sprawdza wielomian i odczytuje współczynniki.
    public static CharacteristicInput FromPolynomial(Polynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Zerowy wielomian.
        if (polynomial.IsZero)
        {
            // Komunikat.
            return CharacteristicInput.Fail("Wielomian jest zerowy. Wpisz wielomian z zmienną s, na przykład s^2 + 3s + 2.");
        }

        // Stopień względem s.
        int degree = polynomial.Degree(Symbol.S);
        // Bez s.
        if (degree < 1)
        {
            // Komunikat.
            return CharacteristicInput.Fail("Wielomian nie zawiera zmiennej s. Wpisz wielomian stopnia co najmniej 1, na przykład s + 2.");
        }

        // Za wysoki stopień.
        if (degree > MaxDegree)
        {
            // Komunikat.
            return CharacteristicInput.Fail($"Wielomian ma za wysoki stopień (najwyżej {MaxDegree}).");
        }

        // Parametry posortowane.
        ImmutableArray<Symbol> parameters = [.. polynomial.Variables.Where(symbol => symbol != Symbol.S).Order(SymbolOrder.Comparer)];
        // Poprawny wielomian ze współczynnikami.
        return CharacteristicInput.Ok(new CharacteristicPolynomial(polynomial, [.. polynomial.CoefficientsIn(Symbol.S)], parameters));
    }
}
