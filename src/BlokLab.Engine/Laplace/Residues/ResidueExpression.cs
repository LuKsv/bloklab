// Kolekcje niezmienne; potem przestrzenie nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw residuów.
namespace BlokLab.Engine.Laplace.Residues;

/// <summary>
/// The expression <c>(R₀(s) + R₁(s)·t + R₂(s)·t² + …)·e^(st)</c> with rational functions <c>Rₖ</c> of <c>s</c>: what appears when the
/// residue method differentiates <c>(s − s₁)ⁿ·F(s)·e^(st)</c> with respect to <c>s</c> (LTR-026). Differentiation uses the product,
/// quotient and chain rules (<c>d/ds e^(st) = t·e^(st)</c>); the limit at a pole is an exact substitution.
/// </summary>
// Wyrażenie Σ cₖ(s)·tᵏ·e^(st) do pochodnych przy residuach (niezmienne).
public sealed class ResidueExpression
{
    // Konstruktor prywatny.
    private ResidueExpression(ImmutableArray<UnivariateRational> coefficients) => Coefficients = coefficients;

    /// <summary>The functions <c>Rₖ(s)</c>: index k is the power of t; no trailing zero function (the list is never empty).</summary>
    // Współczynniki przy tᵏ.
    public ImmutableArray<UnivariateRational> Coefficients { get; }

    /// <summary>The highest power of t.</summary>
    // Najwyższa potęga t.
    public int TimeDegree => Coefficients.Length - 1;

    /// <summary>The expression <c>R(s)·e^(st)</c> for a rational function <c>R</c> (reduced).</summary>
    // Z funkcji.
    public static ResidueExpression Of(UnivariateRational function)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Wyrażenie.
        return Create([function]);
    }

    /// <summary>The derivative with respect to s: <c>(R′ₖ + Rₖ₋₁)</c> is the new coefficient of <c>tᵏ</c>.</summary>
    // Pochodna po s.
    public ResidueExpression Derivative() => DerivativeStep().Result;

    /// <summary>The derivative of the given order (0 gives the expression itself).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The order is negative.</exception>
    // Pochodna danego rzędu.
    public ResidueExpression Derivative(int order)
    {
        // Rząd nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        // Start.
        ResidueExpression result = this;
        // Tyle razy…
        for (int i = 0; i < order; i++)
        {
            // …pochodna.
            result = result.Derivative();
        }

        // Wynik.
        return result;
    }

    /// <summary>The derivative with the quotient rule of every <c>Rₖ</c> written out, for showing the work.</summary>
    // Krok pochodnej (z regułą ilorazu).
    public ResidueDerivativeStep DerivativeStep()
    {
        // Pochodne współczynników.
        var rules = Coefficients.Select(c => c.DerivativeStep()).ToImmutableArray();
        // Nowe współczynniki.
        var next = new List<UnivariateRational>();
        // Dla każdej potęgi t…
        for (int k = 0; k <= Coefficients.Length; k++)
        {
            // …pochodna współczynnika…
            UnivariateRational derivative = k < Coefficients.Length ? new UnivariateRational(rules[k].ResultNumerator, rules[k].ResultDenominator) : Zero;
            // …poprzedni współczynnik (z e^(st))…
            UnivariateRational shifted = k > 0 ? Coefficients[k - 1] : Zero;
            // …suma.
            next.Add(Add(derivative, shifted));
        }

        // Krok.
        return new ResidueDerivativeStep(this, rules, Create(next));
    }

    /// <summary>The coefficients of <c>tᵏ</c> in the limit at <c>s → s₀</c> (the factor <c>e^(s₀t)</c> stays separate); exact.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="point"/> is a pole of some <c>Rₖ</c>.</exception>
    // Wartość w punkcie (liczby z pierwiastkiem).
    public ImmutableArray<QuadraticSurd> Limit(QuadraticSurd point) => [.. Coefficients.Select(c => c.Evaluate(point))];

    /// <summary>The coefficients of <c>tᵏ</c> in the limit at a complex point; exact.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="point"/> is a pole of some <c>Rₖ</c>.</exception>
    // Wartość w punkcie (zespolonym).
    public ImmutableArray<ExactComplex> Limit(ExactComplex point) => [.. Coefficients.Select(c => c.Evaluate(point))];

    /// <summary>
    /// The expression in display form: <c>(R₀ + R₁·t + …)e^(st)</c> with each nonzero <c>Rₖ</c> as a fraction in s
    /// (a single term is shown without the outer parentheses).
    /// </summary>
    // Wyrażenie jako wzór.
    public MathNode ToMathNode()
    {
        // Składniki.
        var terms = new List<MathNode.SumTerm>();
        // Dla każdej potęgi…
        for (int k = 0; k < Coefficients.Length; k++)
        {
            // …zero…
            if (Coefficients[k].Numerator.IsZero)
            {
                // …pomijamy.
                continue;
            }

            // …składnik.
            terms.Add(TermOf(Coefficients[k], k));
        }

        // Brak…
        if (terms.Count == 0)
        {
            // …zero.
            return new MathNode.Number(BigRational.Zero);
        }

        // e^(st).
        MathNode exponential = new MathNode.Power(
            new MathNode.Symbol("e"),
            new MathNode.Product(new ValueList<MathNode>([new MathNode.Symbol("s"), new MathNode.Symbol("t")])));
        // Suma.
        MathNode sum = terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
        // Iloczyn.
        return new MathNode.Product(new ValueList<MathNode>([sum, exponential]));
    }

    // Składnik cₖ·tᵏ.
    private static MathNode.SumTerm TermOf(UnivariateRational coefficient, int power)
    {
        // Współczynnik jako wzór.
        MathNode rational = DisplayBuilder.FromRational(ToRationalFunction(coefficient));
        // Bez t…
        if (power == 0)
        {
            // …sam współczynnik.
            return rational is MathNode.Sum { Terms: [{ Negative: true } only] } ? new MathNode.SumTerm(true, only.Node) : new MathNode.SumTerm(false, rational);
        }

        // tᵏ.
        MathNode time = power == 1 ? new MathNode.Symbol("t") : new MathNode.Power(new MathNode.Symbol("t"), new MathNode.Number(power));
        // Czy ±1.
        bool isOne = coefficient.Numerator.Degree == 0 && coefficient.Denominator.Degree == 0
            && coefficient.Numerator.LeadingCoefficient.Abs() == coefficient.Denominator.LeadingCoefficient.Abs();
        // Znak.
        bool negative = isOne && coefficient.Numerator.LeadingCoefficient.Sign != coefficient.Denominator.LeadingCoefficient.Sign;
        // ±1…
        if (isOne)
        {
            // …samo t.
            return new MathNode.SumTerm(negative, time);
        }

        // Ujemny ułamek.
        bool negativeFraction = rational is MathNode.Sum { Terms: [{ Negative: true }] };
        // Moduł.
        MathNode magnitude = rational is MathNode.Sum { Terms: [{ Negative: true } inner] } ? inner.Node : rational;
        // Składnik.
        return new MathNode.SumTerm(negativeFraction, new MathNode.Product(new ValueList<MathNode>([magnitude, time])));
    }

    // Na funkcję wymierną.
    private static RationalFunction ToRationalFunction(UnivariateRational function) =>
        new(function.Numerator.ToPolynomial(Symbol.S), function.Denominator.ToPolynomial(Symbol.S));

    // Zero.
    private static UnivariateRational Zero { get; } =
        new(UnivariatePolynomial.Zero, UnivariatePolynomial.FromCoefficients([BigRational.One]));

    // Suma dwóch funkcji.
    private static UnivariateRational Add(UnivariateRational a, UnivariateRational b)
    {
        // a zero…
        if (a.Numerator.IsZero)
        {
            // …b.
            return b.Reduced();
        }

        // b zero…
        if (b.Numerator.IsZero)
        {
            // …a.
            return a.Reduced();
        }

        // Licznik.
        UnivariatePolynomial numerator = (a.Numerator * b.Denominator) - (UnivariatePolynomial.Zero - (b.Numerator * a.Denominator));
        // Suma.
        return new UnivariateRational(numerator, a.Denominator * b.Denominator).Reduced();
    }

    // Wyrażenie bez zer na końcu.
    private static ResidueExpression Create(IEnumerable<UnivariateRational> coefficients)
    {
        // Uproszczone.
        List<UnivariateRational> list = [.. coefficients.Select(c => c.Reduced())];
        // Zera na końcu…
        while (list.Count > 1 && list[^1].Numerator.IsZero)
        {
            // …usuwamy.
            list.RemoveAt(list.Count - 1);
        }

        // Wyrażenie.
        return new ResidueExpression([.. list]);
    }
}
