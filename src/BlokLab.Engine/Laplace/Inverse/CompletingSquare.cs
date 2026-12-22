using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The inverse transform by partial fractions and the table (docs/MATH.md §12.5, LTR-014): a quadratic s² + ps + q with Δ &lt; 0 is
/// written as (s + σ)² + ω² (σ = p/2, ω² = q − p²/4), the numerator A·s + B as A(s + σ) + (B − Aσ), then T10 and T9 with W2
/// (the factor ω/ω): A·e^(−σt)cos ωt + (B − Aσ)/ω·e^(−σt)sin ωt, in the form of D28. A double factor ((s + σ)² + ω²)² goes through
/// T13 and T14. Linear factors go through T5 and T6. The coefficients come from <see cref="CoefficientComparison"/>.
/// </summary>
public static class CompletingSquare
{
    private static readonly MathNode S = new MathNode.Symbol("s");

    /// <summary>The original of one simple fraction; false for a quadratic factor with real roots or a power above 2.</summary>
    public static bool TryInvert(FractionPart part, [NotNullWhen(true)] out TimeExpr? original)
    {
        ArgumentNullException.ThrowIfNull(part);
        original = null;
        if (part.Factor.Degree == 1)
        {
            // A/(s − p)ʲ ↔ A·tʲ⁻¹e^(pt)/(j − 1)! (T6).
            BigRational p = -part.Factor.Coefficients[1];
            BigRational c = part.Numerator.IsZero ? BigRational.Zero : part.Numerator.Coefficients[^1];
            original = TimeExpr.Of(new TimeWave(ParamValue.Of(c / Factorial(part.Power - 1)), part.Power - 1, ParamValue.Of(p)));
            return true;
        }

        if (!TryShape(part.Factor, out BigRational sigma, out BigRational omegaSquared) || part.Power > 2)
        {
            return false;
        }

        (BigRational a, BigRational rest) = Split(part.Numerator, sigma);
        RationalFunction omega = Surds.Sqrt(omegaSquared);
        RationalFunction rate = ParamValue.Of(-sigma);
        RationalFunction aValue = ParamValue.Of(a);
        RationalFunction restValue = ParamValue.Of(rest);
        if (part.Power == 1)
        {
            original = TimeExpr.Of(
                new TimeWave(aValue, 0, rate, WaveShape.Cosine, omega),
                new TimeWave(Surds.Reduce(restValue / omega), 0, rate, WaveShape.Sine, omega));
            return true;
        }

        // u/(u² + ω²)² ↔ t·sin ωt/(2ω) (T13); 1/(u² + ω²)² ↔ (sin ωt/ω − t·cos ωt)/(2ω²) (T9, T14), all times e^(−σt) (W2).
        RationalFunction two = ParamValue.Of(new BigRational(2));
        RationalFunction w2 = ParamValue.Of(omegaSquared);
        original = TimeExpr.Of(
            new TimeWave(Surds.Reduce(aValue / (two * omega)), 1, rate, WaveShape.Sine, omega),
            new TimeWave(Surds.Reduce(restValue / (two * w2 * omega)), 0, rate, WaveShape.Sine, omega),
            new TimeWave(Surds.Reduce(-(restValue / (two * w2))), 1, rate, WaveShape.Cosine, omega));
        return true;
    }

    /// <summary>The solution „Ułamki proste i tablica” of F(s); false with a Polish message when it cannot be done or a check fails.</summary>
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(function);
        solution = null;
        if (!InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out message))
        {
            return false;
        }

        if (prepared.Numerator.IsZero || !CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out ImmutableArray<FractionPart>? found))
        {
            message = "Mianownik nie rozkłada się dokładnie, więc ułamków prostych nie da się wyznaczyć dokładnie.";
            return false;
        }

        ImmutableArray<FractionPart> parts = [.. found.Value.Where(part => !part.Numerator.IsZero)];
        var steps = new List<SolutionStep>(prepared.Steps);
        steps.Add(Step(steps.Count + 1, "Ułamki proste", "laplace.table.fractions", "Współczynniki rozkładu wyznaczamy porównaniem współczynników (albo residuami).",
            MathNode.EquationOf(new MathNode.Fraction(Poly(prepared.Numerator), prepared.Denominator.ToMathNode(Symbol.S)), Sum(parts.Select(Fraction)))));
        TimeExpr sum = TimeExpr.Zero;
        foreach (FractionPart part in parts)
        {
            if (!TryInvert(part, out TimeExpr? piece))
            {
                message = "Czynnik zespolony w potędze wyższej niż 2 nie jest w tablicy; użyj metody residuów albo splotu.";
                return false;
            }

            sum += piece;
            if (part.Factor.Degree == 2)
            {
                steps.AddRange(QuadraticSteps(steps.Count + 1, part, piece));
            }
            else
            {
                steps.Add(Step(steps.Count + 1, "Ułamek z czynnikiem liniowym", "laplace.table.linear",
                    part.Power == 1 ? "Z tablicy (T5): ℒ⁻¹[1/(s − a)] = e^(at)." : "Z tablicy (T6): ℒ⁻¹[n!/(s − a)ⁿ⁺¹] = tⁿe^(at).",
                    MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("ℒ⁻¹"), new MathNode.Group(Fraction(part))), piece.ToMathNode())));
            }
        }

        RationalFunction constant = ParamValue.Of(prepared.Constant);
        TimeExpr original = prepared.Impulses + sum.Times(constant);
        MathNode name = MathNode.RowOf(new MathNode.Symbol("f"), new MathNode.Group(new MathNode.Symbol("t")));
        steps.Add(Step(steps.Count + 1, "Suma", "laplace.table.sum", "Dodajemy oryginały ułamków i mnożymy przez stałą sprzed ℒ⁻¹.", MathNode.EquationOf(name, original.ToMathNode())));
        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(name, original.ToMathNode())));
        bool transform = PropertyTransform.TryTransform(original, out DelayedImage? image) && image.Delay.IsZero && Surds.Reduce(image.Function - function).IsZero;
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "transformata wyniku", SolutionBlocks.Transform, transform, "Liczymy ℒ[f(t)] z tablicy i porównujemy z F(s)."));
        bool residues = true;
        if (ResidueInverse.TrySolve(function, out _, out _, out TimeExpr? second, out _))
        {
            residues = second == original;
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "metoda residuów", "wynikiem metody residuów", residues, "Ten sam oryginał liczymy residuami.",
                MathNode.EquationOf(name, second.ToMathNode())));
        }

        if (!transform || !residues)
        {
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            return false;
        }

        solution = new Solution("Transformata odwrotna", "ułamki proste i tablica", steps, MathNode.EquationOf(name, original.ToMathNode()), verifiedBy: ["transformata wyniku", "metoda residuów"]);
        return true;
    }

    private static IEnumerable<SolutionStep> QuadraticSteps(int number, FractionPart part, TimeExpr original)
    {
        TryShape(part.Factor, out BigRational sigma, out BigRational omegaSquared);
        BigRational p = part.Factor.Coefficients[1];
        BigRational q = part.Factor.Coefficients[2];
        MathNode shifted = Poly(UnivariatePolynomial.FromCoefficients([BigRational.One, sigma]));
        MathNode omega = Surds.Rewrite(DisplayBuilder.FromRational(Surds.Sqrt(omegaSquared)));
        MathNode square = MathNode.SumOf(MathNode.Plus(new MathNode.Power(new MathNode.Group(shifted), new MathNode.Number(2))), MathNode.Plus(new MathNode.Power(Wrap(omega), new MathNode.Number(2))));
        yield return Step(number, "Dopełnienie do kwadratu", "laplace.table.square",
            $"Δ = p² − 4q < 0, więc trójmian nie ma pierwiastków rzeczywistych. Dopełniamy do kwadratu: s² + ps + q = (s + p/2)² + q − p²/4, tu σ = {Show(sigma)}, ω² = {Show(omegaSquared)}.",
            MathNode.EquationOf(Poly(part.Factor),
                MathNode.SumOf(MathNode.Plus(new MathNode.Power(new MathNode.Group(shifted), new MathNode.Number(2))), MathNode.Minus(MathNode.FromNumber((p / 2) * (p / 2))), MathNode.Plus(MathNode.FromNumber(q))),
                square));
        (BigRational a, BigRational rest) = Split(part.Numerator, sigma);
        MathNode denominator = part.Power == 1 ? square : new MathNode.Power(new MathNode.Group(square), new MathNode.Number(part.Power));
        var pieces = new List<MathNode.SumTerm>();
        if (!a.IsZero)
        {
            MathNode top = a.Abs() == BigRational.One ? shifted : MathNode.ProductOf(MathNode.FromNumber(a.Abs()), new MathNode.Group(shifted));
            pieces.Add(new MathNode.SumTerm(a.Sign < 0, new MathNode.Fraction(top, denominator)));
        }

        if (!rest.IsZero)
        {
            pieces.Add(new MathNode.SumTerm(rest.Sign < 0, new MathNode.Fraction(MathNode.FromNumber(rest.Abs()), denominator)));
        }

        MathNode split = pieces is [{ Negative: false } only] ? only.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(pieces));
        yield return Step(number + 1, "Rozdzielenie licznika", "laplace.table.numerator",
            $"Licznik A·s + B zapisujemy jako A(s + σ) + (B − Aσ): tu A = {Show(a)}, B − Aσ = {Show(rest)}.",
            MathNode.EquationOf(Fraction(part), split));
        string table = part.Power == 1
            ? "Pierwszy ułamek to T10, drugi T9 po pomnożeniu i podzieleniu przez ω (W2: przesunięcie w s o σ daje mnożnik e^(−σt))."
            : "Czynnik podwójny: T13 (t·sin ωt ↔ 2ωs/(s² + ω²)²) i T14 (t·cos ωt ↔ (s² − ω²)/(s² + ω²)²) z T9, oraz W2 (mnożnik e^(−σt)).";
        yield return Step(number + 2, "Dopasowanie do tablicy", "laplace.table.match", table,
            MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("ℒ⁻¹"), new MathNode.Group(Fraction(part))), original.ToMathNode()));
    }

    private static bool TryShape(UnivariatePolynomial factor, out BigRational sigma, out BigRational omegaSquared)
    {
        sigma = factor.Coefficients[1] / 2;
        omegaSquared = factor.Coefficients[2] - (sigma * sigma);
        return factor.Degree == 2 && factor.LeadingCoefficient == BigRational.One && omegaSquared.Sign > 0;
    }

    // A·s + B = A(s + σ) + (B − Aσ).
    private static (BigRational A, BigRational Remainder) Split(UnivariatePolynomial numerator, BigRational sigma)
    {
        BigRational a = numerator.Degree == 1 ? numerator.Coefficients[0] : BigRational.Zero;
        BigRational b = numerator.IsZero ? BigRational.Zero : numerator.Coefficients[^1];
        return (a, b - (a * sigma));
    }

    private static MathNode Fraction(FractionPart part)
    {
        MathNode inner = Poly(part.Factor);
        bool bare = part.Factor.Degree == 1 && part.Factor.Coefficients[1].IsZero;
        MathNode bottom = part.Power == 1 ? inner : new MathNode.Power(bare ? inner : new MathNode.Group(inner), new MathNode.Number(part.Power));
        return new MathNode.Fraction(Poly(part.Numerator), bottom);
    }

    private static MathNode Wrap(MathNode node) => node is MathNode.Number or MathNode.Symbol or MathNode.Root ? node : new MathNode.Group(node);

    private static MathNode Sum(IEnumerable<MathNode> nodes)
    {
        MathNode[] list = [.. nodes];
        return list.Length == 1 ? list[0] : MathNode.SumOf([.. list.Select(MathNode.Plus)]);
    }

    private static string Show(BigRational value) => UnicodeFormatter.Format(MathNode.FromNumber(value));

    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(System.Numerics.BigInteger.One, (acc, i) => acc * i));

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
