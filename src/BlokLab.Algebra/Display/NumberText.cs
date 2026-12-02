using System.Globalization;
using System.Numerics;

namespace BlokLab.Algebra.Display;

/// <summary>Digits of display numbers, shared by the formatters (culture-independent).</summary>
internal static class NumberText
{
    /// <summary>The digits of a non-negative integer.</summary>
    public static string Integer(BigInteger value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The finite decimal expansion of a non-negative value with <paramref name="separator"/> before the fraction digits,
    /// e.g. <c>0.5</c>, <c>2.75</c>; the value must have one (<see cref="MathNode.HasFiniteDecimal"/>).
    /// </summary>
    public static string Decimal(BigRational value, char separator)
    {
        if (value.IsInteger)
        {
            return Integer(value.Numerator);
        }

        // Scale by 10^k until the value is an integer; k is the number of fraction digits.
        BigInteger denominator = value.Denominator;
        int digits = 0;
        BigInteger scale = BigInteger.One;
        while (!(scale % denominator).IsZero)
        {
            scale *= 10;
            digits++;
        }

        string scaled = Integer(value.Numerator * (scale / denominator)).PadLeft(digits + 1, '0');
        return string.Concat(scaled.AsSpan(0, scaled.Length - digits), separator.ToString(), scaled.AsSpan(scaled.Length - digits));
    }
}
