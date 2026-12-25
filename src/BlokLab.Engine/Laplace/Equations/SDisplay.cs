// Przestrzenie nazw algebry i wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Pieces of formulas in s written as in the solutions of the classes: <c>s − p</c>, <c>sᵏ</c>, polynomials, factored denominators.</summary>
// Wzory w zmiennej s; klasa statyczna.
public static class SDisplay
{
    /// <summary>The variable s.</summary>
    // Symbol s.
    public static MathNode S { get; } = new MathNode.Symbol("s");

    /// <summary>sᵏ (1 for k = 0).</summary>
    // sᵏ…
    public static MathNode PowerOfS(int k) => k switch
    {
        // …1…
        0 => new MathNode.Number(BigRational.One),
        // …s…
        1 => S,
        // …potęga.
        _ => new MathNode.Power(S, new MathNode.Number(k)),
    };

    /// <summary><c>s − p</c> (just <c>s</c> for p = 0): <c>s + 2</c>, <c>s + R/L</c>.</summary>
    // s − p.
    public static MathNode Linear(RationalFunction pole)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(pole);
        // Wzór.
        return pole.IsZero ? S : MathNode.SumOf(MathNode.Plus(S), new MathNode.SumTerm(!ParamValue.IsNegative(pole), ParamValue.Factor(ParamValue.Abs(pole))));
    }

    /// <summary><c>(s − p)ᵏ</c> with parentheses where needed.</summary>
    // (s − p)ᵏ.
    public static MathNode LinearPower(RationalFunction pole, int power)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(pole);
        // s − p.
        MathNode linear = Linear(pole);
        // Potęga 1…
        if (power == 1)
        {
            // …bez potęgi.
            return linear;
        }

        // Z potęgą.
        return new MathNode.Power(pole.IsZero ? linear : new MathNode.Group(linear), new MathNode.Number(power));
    }

    /// <summary>A polynomial in s, decreasing powers: <c>s² + 4s + 13</c>, <c>Ls + R</c>.</summary>
    // Wielomian w s.
    public static MathNode Polynomial(ParamPolynomial polynomial)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Same liczby…
        if (polynomial.IsNumeric)
        {
            // …zwykły wzór.
            return DisplayBuilder.FromPolynomial(polynomial.ToNumeric().ToPolynomial(Symbol.S));
        }

        // Składniki.
        List<MathNode.SumTerm> terms = [.. PolynomialTerms(polynomial, negate: false)];
        // Postać…
        return terms switch
        {
            // …pusta: 0…
            [] => new MathNode.Number(BigRational.Zero),
            // …jeden dodatni…
            [{ Negative: false } single] => single.Node,
            // …suma.
            _ => MathNode.SumOf(terms),
        };
    }

    /// <summary>The terms of a polynomial in s for a longer sum (each with its sign; <paramref name="negate"/> flips them).</summary>
    // Składniki wielomianu od najwyższej potęgi.
    public static IEnumerable<MathNode.SumTerm> PolynomialTerms(ParamPolynomial polynomial, bool negate)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Od najwyższej…
        for (int power = polynomial.Degree; power >= 0; power--)
        {
            // …współczynnik…
            RationalFunction c = polynomial[power];
            // …zero…
            if (c.IsZero)
            {
                // …pomijamy.
                continue;
            }

            // …moduł…
            RationalFunction magnitude = ParamValue.Abs(c);
            // …znak…
            bool negative = ParamValue.IsNegative(c) != negate;
            // …wzór…
            MathNode node = power == 0 ? ParamValue.Node(magnitude) : ParamValue.Times(magnitude, PowerOfS(power));
            // …suma z parametrami…
            if (node is MathNode.Sum sum)
            {
                // A free term with parameters joins the sum: x₀s + A + bx₀.
                // …każdy jej składnik…
                foreach (MathNode.SumTerm part in sum.Terms)
                {
                    // …osobno.
                    yield return new MathNode.SumTerm(part.Negative != negative, part.Node);
                }

                // …dalej.
                continue;
            }

            // …składnik.
            yield return new MathNode.SumTerm(negative, node);
        }
    }

    /// <summary>A rational function as one fraction with a factored denominator: <c>2/(s²(3s + 1))</c>, <c>(s + 4)/(s² + 4s + 13)</c>.</summary>
    // X(s) w postaci z czynnikami w mianowniku.
    public static MathNode Factored(ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors)
    {
        // Licznik nie null.
        ArgumentNullException.ThrowIfNull(numerator);
        // Stała nie null.
        ArgumentNullException.ThrowIfNull(constant);
        // Czynniki nie null.
        ArgumentNullException.ThrowIfNull(factors);
        // Czynniki mianownika.
        var nodes = new List<MathNode>();
        // Skala.
        RationalFunction scale = constant;
        // Stała z parametrami…
        if (!ParamValue.IsNumber(constant))
        {
            // A constant with parameters stays in the denominator: E/(Ls(s + R/L)).
            nodes.Add(ParamValue.Factor(constant));
            // …skala 1.
            scale = RationalFunction.One;
        }

        // Dla każdego czynnika…
        foreach ((ParamFactor factor, int power) in factors)
        {
            // …wzór…
            MathNode node;
            // …biegun ułamkowy…
            if (!factor.IsQuadratic && ParamValue.AsNumber(factor.Pole) is { } root && !root.IsInteger)
            {
                // s + 1/3 = (3s + 1)/3: whole coefficients as on paper.
                BigRational q = new(root.Denominator);
                // …skala…
                scale /= ParamValue.Of(q.Pow(power));
                // …całkowite współczynniki.
                node = IntegerLinear(q, root * q);
            }
            // …inaczej…
            else
            {
                // …trójmian albo s − p.
                node = factor.IsQuadratic ? Polynomial(factor.Base) : Linear(factor.Pole);
            }

            // …jedyny…
            bool alone = factors.Count == 1 && nodes.Count == 0;
            // …w nawiasie…
            MathNode grouped = node is MathNode.Sum && (!alone || power > 1) ? new MathNode.Group(node) : node;
            // …z potęgą.
            nodes.Add(power == 1 ? grouped : new MathNode.Power(grouped, new MathNode.Number(power)));
        }

        // Licznik.
        ParamPolynomial top = numerator * scale.Inverse();
        // Licznik ułamkowy…
        if (top.Degree == 0 && ParamValue.AsNumber(top[0]) is { IsInteger: false } number)
        {
            // 3/2 over s(3s + 1) is 3/(2s(3s + 1)).
            nodes.Insert(0, new MathNode.Number(new BigRational(number.Denominator)));
            // …licznik całkowity.
            top = ParamPolynomial.Constant(ParamValue.Of(new BigRational(number.Numerator)));
        }

        // Ujemny.
        bool negative = top.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
        // Mianownik…
        MathNode bottom = nodes.Count switch
        {
            // …1…
            0 => new MathNode.Number(BigRational.One),
            // …jeden…
            1 => nodes[0],
            // …iloczyn.
            _ => MathNode.ProductOf(nodes),
        };
        // Ułamek.
        MathNode fraction = new MathNode.Fraction(Polynomial(negative ? -top : top), bottom);
        // Ze znakiem.
        return negative ? MathNode.Negate(fraction) : fraction;
    }

    // q·s − p with integers, e.g. 3s + 1.
    private static MathNode IntegerLinear(BigRational q, BigRational p)
    {
        // q·s.
        MathNode leading = q == BigRational.One ? S : MathNode.ProductOf(new MathNode.Number(q), S);
        // Suma.
        return MathNode.SumOf(MathNode.Plus(leading), new MathNode.SumTerm(p.Sign > 0, new MathNode.Number(p.Abs())));
    }

    /// <summary>A numeric polynomial in s (for the parts that stay numeric).</summary>
    // Wielomian liczbowy w s.
    public static MathNode Polynomial(UnivariatePolynomial polynomial)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wzór.
        return DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));
    }
}
