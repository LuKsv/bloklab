using System.Globalization;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// Approximate values written with 4 significant digits and the decimal comma (LTR-018): −0,6823, 0,3412 + 1,162j, 0,4172e^(−0,6823t).
/// Only the display is rounded; every calculation keeps full double precision.
/// </summary>
internal static class ApproximateDisplay
{
    /// <summary>The number of significant digits shown.</summary>
    internal const int Digits = 4;

    private static readonly MathNode T = new MathNode.Symbol("t");

    /// <summary>The value rounded to <see cref="Digits"/> significant digits, as an exact decimal.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not finite.</exception>
    internal static BigRational Round(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Only finite values are shown.");
        }

        if (value == 0)
        {
            return BigRational.Zero;
        }

        // "E3" rounds the exact binary value correctly to 4 significant digits: 6.823E-001.
        string text = Math.Abs(value).ToString("E" + (Digits - 1).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        int e = text.IndexOf('E', StringComparison.Ordinal);
        BigInteger digits = BigInteger.Parse(text[..e].Replace(".", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
        int power = int.Parse(text[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) - (Digits - 1);
        BigRational magnitude = power >= 0 ? new BigRational(digits * BigInteger.Pow(10, power)) : new BigRational(digits, BigInteger.Pow(10, -power));
        return value < 0 ? -magnitude : magnitude;
    }

    /// <summary>The number with 4 significant digits; a negative one as −|x|.</summary>
    internal static MathNode Number(double value) => MathNode.FromNumber(Round(value), NumberStyle.Decimal);

    /// <summary>The number as text: −0,6823.</summary>
    internal static string Text(double value) => UnicodeFormatter.Format(Number(value));

    /// <summary>The complex number a ± bj with 4 significant digits; zero parts are left out.</summary>
    internal static MathNode Complex(Complex value)
    {
        BigRational real = Round(value.Real);
        BigRational imaginary = Round(value.Imaginary);
        if (imaginary.IsZero)
        {
            return MathNode.FromNumber(real, NumberStyle.Decimal);
        }

        MathNode j = new MathNode.Symbol("j");
        MathNode part = imaginary.Abs() == BigRational.One ? j : MathNode.ProductOf(new MathNode.Number(imaginary.Abs(), NumberStyle.Decimal), j);
        List<MathNode.SumTerm> terms = [];
        if (!real.IsZero)
        {
            terms.Add(new MathNode.SumTerm(real.Sign < 0, new MathNode.Number(real.Abs(), NumberStyle.Decimal)));
        }

        terms.Add(new MathNode.SumTerm(imaginary.Sign < 0, part));
        return terms is [{ Negative: false } single] ? single.Node : MathNode.SumOf(terms);
    }

    /// <summary>The complex number as text: 0,3412 + 1,162j.</summary>
    internal static string Text(Complex value) => UnicodeFormatter.Format(Complex(value));

    /// <summary>The pole: exact when its factor factors exactly, otherwise with 4 significant digits.</summary>
    internal static MathNode Pole(ApproximatePole pole) => pole.Exact is { } exact
        ? exact.IsReal ? ExactDisplay.FromSurd(exact.Real) : ExactDisplay.FromComplex(exact)
        : Complex(pole.Value);

    /// <summary>c·(factors) as a signed sum term: the factors alone for c = ±1, the number alone without factors.</summary>
    internal static MathNode.SumTerm Term(double coefficient, IReadOnlyList<MathNode> factors)
    {
        BigRational c = Round(coefficient);
        List<MathNode> parts = [];
        if (c.Abs() != BigRational.One || factors.Count == 0)
        {
            parts.Add(new MathNode.Number(c.Abs(), NumberStyle.Decimal));
        }

        foreach (MathNode factor in factors)
        {
            if (factor is MathNode.Product product)
            {
                parts.AddRange(product.Factors);
            }
            else
            {
                parts.Add(factor);
            }
        }

        return new MathNode.SumTerm(c.Sign < 0, parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts));
    }

    /// <summary>A sum of signed terms: 0 when empty, the term itself when it is one positive term.</summary>
    internal static MathNode Sum(IReadOnlyList<MathNode.SumTerm> terms) => terms switch
    {
        [] => new MathNode.Number(BigRational.Zero),
        [{ Negative: false } single] => single.Node,
        _ => MathNode.SumOf(terms),
    };

    /// <summary>c·x: x for c = 1, −x for c = −1.</summary>
    internal static MathNode Times(double coefficient, MathNode factor) => Sum([Term(coefficient, [factor])]);

    /// <summary>tᵐ: nothing for m = 0, t for m = 1.</summary>
    internal static IEnumerable<MathNode> PowerOfT(int power) => power switch
    {
        0 => [],
        1 => [T],
        _ => [new MathNode.Power(T, new MathNode.Number(power))],
    };

    /// <summary>e^(rt) with the rate rounded; nothing for r = 0.</summary>
    internal static IEnumerable<MathNode> Exponential(double rate) => Round(rate).IsZero ? [] : [new MathNode.Power(new MathNode.Symbol("e"), Times(rate, T))];

    /// <summary>e^((σ + jω)t) of a complex pole, e^(σt) of a real one.</summary>
    internal static MathNode ComplexExponential(Complex pole) => pole.Imaginary == 0
        ? Exponential(pole.Real).DefaultIfEmpty(new MathNode.Number(BigRational.One)).First()
        : new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(new MathNode.Group(Complex(pole)), T));

    /// <summary>cos(ωt) or sin(ωt) with ω rounded.</summary>
    internal static MathNode Wave(string name, double frequency) => new MathNode.Function(name, Times(frequency, T));

    /// <summary>A small number for the text of a check: 2,1·10⁻⁹.</summary>
    internal static string Scientific(double value)
    {
        if (value == 0)
        {
            return "0";
        }

        string text = value.ToString("E1", CultureInfo.InvariantCulture);
        int e = text.IndexOf('E', StringComparison.Ordinal);
        string mantissa = text[..e].Replace('.', ',').Replace('-', '−');
        int exponent = int.Parse(text[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return exponent == 0 ? mantissa : $"{mantissa}·10{Superscript(exponent)}";
    }

    /// <summary>The integer in superscript digits: ⁻⁹, ¹².</summary>
    internal static string Superscript(int value) =>
        (value < 0 ? "⁻" : string.Empty) + string.Concat(Math.Abs(value).ToString(CultureInfo.InvariantCulture).Select(c => "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0']));

    /// <summary>The integer in subscript digits: ₁₂.</summary>
    internal static string Subscript(int value) => string.Concat(value.ToString(CultureInfo.InvariantCulture).Select(c => (char)('₀' + (c - '0'))));
}
