using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Criteria;

/// <summary>
/// The characteristic polynomial of a system: a polynomial in <c>s</c> whose coefficients are numbers or polynomials in parameters
/// (for example <c>s³ + 2s² + Ks + 1</c>). It is the input of the stability criteria.
/// </summary>
public sealed record CharacteristicPolynomial
{
    /// <summary>The highest degree the stability tools accept.</summary>
    public const int MaxDegree = 20;

    private CharacteristicPolynomial(Polynomial polynomial, ImmutableArray<Polynomial> coefficients, ImmutableArray<Symbol> parameters)
    {
        Polynomial = polynomial;
        Coefficients = coefficients;
        Parameters = parameters;
    }

    /// <summary>The polynomial in <c>s</c> and the parameters.</summary>
    public Polynomial Polynomial { get; }

    /// <summary>The coefficients from <c>sⁿ</c> down to <c>s⁰</c> (the first is not zero); each is a polynomial in the parameters.</summary>
    public ImmutableArray<Polynomial> Coefficients { get; }

    /// <summary>The symbols other than <c>s</c>, in the usual order.</summary>
    public ImmutableArray<Symbol> Parameters { get; }

    /// <summary>The degree in <c>s</c> (at least 1).</summary>
    public int Degree => Coefficients.Length - 1;

    /// <summary>Whether no parameter occurs (all coefficients are numbers).</summary>
    public bool IsNumeric => Parameters.IsEmpty;

    /// <summary>Reads the text typed by the student; a mistake gives a Polish message saying what to change.</summary>
    public static CharacteristicInput Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return CharacteristicInput.Fail("Wpisz wielomian, na przykład s^3 + 2s^2 + K*s + 1.");
        }

        BlokLab.Algebra.Parsing.ParseResult parsed = BlokLab.Algebra.Parsing.ExprParser.Parse(text);
        if (!parsed.IsSuccess)
        {
            return CharacteristicInput.Fail(string.Join(" ", parsed.Errors.Select(error => error.Message)));
        }

        try
        {
            return FromTransfer(parsed.Value.ToRationalFunction());
        }
        catch (DivideByZeroException)
        {
            return CharacteristicInput.Fail("Wielomian zawiera dzielenie przez zero.");
        }
    }

    /// <summary>
    /// Takes the denominator of a transfer function (the „weź mianownik z wyniku schematu” button); the numerator is ignored.
    /// A function whose denominator is only a number is a polynomial itself and is taken as it is.
    /// </summary>
    public static CharacteristicInput FromTransfer(RationalFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        if (function.Denominator.IsConstant)
        {
            // A polynomial written with numeric divisions, e.g. s^2/2 + 1.
            BigRational divisor = function.Denominator.Terms[0].Coefficient;
            return FromPolynomial(function.Numerator * (BigRational.One / divisor));
        }

        return FromPolynomial(function.Denominator);
    }

    /// <summary>Checks a polynomial: not zero, with the variable <c>s</c>, not too high.</summary>
    public static CharacteristicInput FromPolynomial(Polynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.IsZero)
        {
            return CharacteristicInput.Fail("Wielomian jest zerowy. Wpisz wielomian z zmienną s, na przykład s^2 + 3s + 2.");
        }

        int degree = polynomial.Degree(Symbol.S);
        if (degree < 1)
        {
            return CharacteristicInput.Fail("Wielomian nie zawiera zmiennej s. Wpisz wielomian stopnia co najmniej 1, na przykład s + 2.");
        }

        if (degree > MaxDegree)
        {
            return CharacteristicInput.Fail($"Wielomian ma za wysoki stopień (najwyżej {MaxDegree}).");
        }

        ImmutableArray<Symbol> parameters = [.. polynomial.Variables.Where(symbol => symbol != Symbol.S).Order(SymbolOrder.Comparer)];
        return CharacteristicInput.Ok(new CharacteristicPolynomial(polynomial, [.. polynomial.CoefficientsIn(Symbol.S)], parameters));
    }
}
