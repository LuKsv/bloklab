using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>Writes poles and zeros the way they are written in class: <c>−2</c>, <c>−1/2</c>, <c>−1 ± 2j</c>, <c>−3 (×2)</c>.</summary>
public static class RootText
{
    private const double Tolerance = 1e-9;

    /// <summary>
    /// One text per root (a conjugate pair is written once with ±), in the order of the roots. Exact fractions follow
    /// <paramref name="numbers"/> (<c>−1/2</c> or <c>−0,5</c>).
    /// </summary>
    public static ImmutableArray<string> Format(IEnumerable<PolynomialRoot> roots, NumberFormat? numbers = null)
    {
        ArgumentNullException.ThrowIfNull(roots);
        List<PolynomialRoot> list = [.. roots];
        List<string> texts = [];
        bool[] used = new bool[list.Count];
        for (int i = 0; i < list.Count; i++)
        {
            if (used[i])
            {
                continue;
            }

            PolynomialRoot root = list[i];
            string text;
            if (root.Exact is { } exact)
            {
                text = Exact(exact, numbers);
            }
            else if (Math.Abs(root.Value.Imaginary) <= Tolerance)
            {
                text = Number(root.Value.Real);
            }
            else
            {
                int partner = IndexOfConjugate(list, used, i);
                if (partner >= 0)
                {
                    used[partner] = true;
                }

                // The pair is written from its member with the positive imaginary part.
                text = Complex(root.Value.Real, Math.Abs(root.Value.Imaginary), pair: partner >= 0);
            }

            texts.Add(root.Multiplicity > 1 ? $"{text} (×{root.Multiplicity.ToString(CultureInfo.InvariantCulture)})" : text);
        }

        return [.. texts];
    }

    private static int IndexOfConjugate(List<PolynomialRoot> list, bool[] used, int index)
    {
        for (int j = index + 1; j < list.Count; j++)
        {
            if (!used[j]
                && list[j].Multiplicity == list[index].Multiplicity
                && Math.Abs(list[j].Value.Real - list[index].Value.Real) <= Tolerance * Math.Max(1, Math.Abs(list[index].Value.Real))
                && Math.Abs(list[j].Value.Imaginary + list[index].Value.Imaginary) <= Tolerance * Math.Max(1, Math.Abs(list[index].Value.Imaginary)))
            {
                return j;
            }
        }

        return -1;
    }

    private static string Exact(BigRational value, NumberFormat? numbers)
    {
        string magnitude = !value.IsInteger && numbers is { Style: NumberStyle.Decimal }
            ? UnicodeFormatter.Format(numbers.Apply(new MathNode.Number(value.Abs())))
            : value.IsInteger
            ? value.Abs().Numerator.ToString(CultureInfo.InvariantCulture)
            : $"{value.Abs().Numerator.ToString(CultureInfo.InvariantCulture)}/{value.Denominator.ToString(CultureInfo.InvariantCulture)}";
        return value.Sign < 0 ? "−" + magnitude : magnitude;
    }

    private static string Number(double value)
    {
        double rounded = Math.Round(value, 4);
        string text = Math.Abs(rounded).ToString("0.####", CultureInfo.InvariantCulture).Replace('.', ',');
        return rounded < 0 ? "−" + text : text;
    }

    private static string Complex(double real, double imaginary, bool pair)
    {
        string sign = pair ? "±" : "+";
        string imag = Math.Abs(Math.Round(imaginary, 4) - 1) < Tolerance ? "j" : Number(imaginary) + "j";
        return Math.Abs(real) <= Tolerance ? $"{sign} {imag}".TrimStart() : $"{Number(real)} {sign} {imag}";
    }
}
