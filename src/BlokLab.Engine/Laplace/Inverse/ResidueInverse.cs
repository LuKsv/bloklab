using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Residues;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The inverse transform by residues with e^(st) (docs/MATH.md §12.4, docs/STYL.md §1, LTR-011), the main method of the program:
/// the constant in front of ℒ⁻¹, the list of poles with multiplicities, f(t) = Σ Res[F(s)e^(st)], for a simple pole
/// lim (s − sₖ)F(s)e^(st) with the cancelled factor crossed out, the substitution and the result. Poles p ± q√d are computed in
/// Q(√d), a complex pair σ ± jω gives 2·Re of the residue at σ + jω. A multiple rational pole uses the derivative formula (shown in
/// detail from LTR-012); a multiple irrational or complex pole is not done here.
/// </summary>
public static class ResidueInverse
{
    private static readonly MathNode S = new MathNode.Symbol("s");

    /// <summary>The poles with their residues and f(t) = W-impulses + K·Σ residues; false with a Polish message when the method cannot be used.</summary>
    public static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out PreparedInverse? prepared, out ImmutableArray<ResiduePole> poles,
        [NotNullWhen(true)] out TimeExpr? original, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(function);
        poles = [];
        original = null;
        if (!InversePreparation.TryPrepare(function, out prepared, out message))
        {
            return false;
        }

        if (prepared.Numerator.IsZero)
        {
            original = prepared.Impulses;
            return true;
        }

        ExactFactorization denominator = prepared.Denominator;
        if (!denominator.IsExact)
        {
            message = "Mianownik nie rozkłada się dokładnie na czynniki stopnia co najwyżej 2, więc bieguny są tylko przybliżone; dokładna metoda residuów nie działa.";
            prepared = null;
            return false;
        }

        var list = new List<ResiduePole>();
        int index = 1;
        foreach (ExactFactor factor in denominator.Factors)
        {
            if (factor.Power > 1 && factor.Polynomial.Degree > 1)
            {
                message = "Biegun wielokrotny niewymierny lub zespolony: ta postać jest liczona przez tablicę (t·sin, t·cos), nie wzorem residuów.";
                prepared = null;
                return false;
            }

            UnivariatePolynomial others = denominator.Factors.Where(other => !ReferenceEquals(other, factor))
                .Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, other) => acc * other.Polynomial.Pow(other.Power));
            var rest = new UnivariateRational(prepared.Numerator, others);
            for (int r = 0; r < factor.Roots.Length; r++)
            {
                ExactComplex pole = factor.Roots[r];
                ImmutableArray<ExactComplex> coefficients;
                if (factor.Polynomial.Degree == 1)
                {
                    BigRational order = Factorial(factor.Power - 1);
                    coefficients = [.. ResidueExpression.Of(rest).Derivative(factor.Power - 1).Limit(pole).Select(c => c * (BigRational.One / order))];
                }
                else
                {
                    // (s − p)·N/(Q·(s − p)(s − q)) = N/(Q·(s − q)) at s = p.
                    ExactComplex other = factor.Roots[1 - r];
                    coefficients = [rest.Evaluate(pole) / (pole - other)];
                }

                list.Add(new ResiduePole(index++, pole, factor.Power, coefficients, TimeOf(pole, coefficients)));
            }
        }

        poles = [.. list];
        RationalFunction constant = ParamValue.Of(prepared.Constant);
        original = prepared.Impulses + list.Aggregate(TimeExpr.Zero, (sum, pole) => sum + pole.Original).Times(constant);
        return true;
    }

    /// <summary>
    /// The solution in the style of the classes; false with a Polish message when the method cannot be used or a check fails.
    /// A denominator that does not factor exactly (s³ + s + 1) gets the same method with numeric poles (<see cref="ApproximateInverse"/>).
    /// </summary>
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(function);
        solution = null;
        if (InversePreparation.TryPrepare(function, out PreparedInverse? first, out _) && !first.Numerator.IsZero && !first.Denominator.IsExact)
        {
            return ApproximateInverse.TryExplain(function, out solution, out message);
        }

        if (!TrySolve(function, out PreparedInverse? prepared, out ImmutableArray<ResiduePole> poles, out TimeExpr? original, out message))
        {
            return false;
        }

        var steps = new List<SolutionStep> { SolutionBlocks.Data(1, "Szukamy oryginału: f(t) = ?", MathNode.EquationOf(Name("F", S), DisplayBuilder.FromRational(function))) };
        steps.AddRange(prepared.Steps.Skip(1).Select(step => Renumber(step, steps.Count + 1)));
        MathNode fraction = Fraction(prepared.Numerator, prepared.Denominator.Factors);
        MathNode constant = MathNode.FromNumber(prepared.Constant);
        if (!poles.IsEmpty)
        {
            steps.Add(Step(steps.Count + 1, "Metoda residuów: bieguny", "laplace.residues.poles",
                "Zastosujemy metodę residuów: " + string.Join("; ", poles.Select(p => $"s{Sub(p.Index)} = {UnicodeFormatter.Format(Value(p.Value))}, n{Sub(p.Index)} = {p.Multiplicity}"))
                + ". Oryginał to suma residuów funkcji F(s)·e^(st) we wszystkich biegunach; stała " + UnicodeFormatter.Format(constant) + " stoi przed ℒ⁻¹.",
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), MathNode.ProductOf(constant, new MathNode.Text("ℒ⁻¹"), new MathNode.Group(fraction))),
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), MathNode.RowOf(new MathNode.Text("Σₖ Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))), new MathNode.Text(" dla s = sₖ")))));
            foreach (ResiduePole pole in poles)
            {
                steps.Add(PoleStep(steps.Count + 1, pole, prepared));
            }

            steps.Add(Step(steps.Count + 1, "Suma residuów", "laplace.residues.sum",
                "Dodajemy residua i mnożymy przez stałą sprzed ℒ⁻¹" + (prepared.Impulses.IsZero ? "." : "; dopisujemy impulsy z części całkowitej."),
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), original.ToMathNode())));
        }

        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), original.ToMathNode())));
        bool hyperbolicAgrees = true;
        if (HyperbolicForm.HasIrrationalPair(original))
        {
            TimeExpr hyperbolic = HyperbolicForm.Of(original);
            hyperbolicAgrees = PropertyTransform.TryTransform(hyperbolic, out DelayedImage? hyperbolicImage) && hyperbolicImage.Delay.IsZero
                && Surds.Reduce(hyperbolicImage.Function - function).IsZero;
            steps.Add(Step(steps.Count + 1, "Postać z funkcjami hiperbolicznymi", "laplace.residues.hyperbolic",
                "Bieguny a ± b√d są niewymierne: wynik zostawiamy jako sumę wykładniczych (D28), a równoważnie c₁e^((a+b√d)t) + c₂e^((a−b√d)t) = e^(at)((c₁ + c₂)cosh(b√d·t) + (c₁ − c₂)sinh(b√d·t)).",
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), hyperbolic.ToMathNode())));
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "postać z cosh i sinh", SolutionBlocks.Transform, hyperbolicAgrees,
                "Transformata postaci z cosh i sinh (T12, T11, T19, T18) jest równa F(s), więc obie postaci to ta sama funkcja."));
        }

        if (!poles.IsEmpty)
        {
            steps.Add(SolutionBlocks.Notes(steps.Count + 1, Notes(poles)));
        }

        if (TableInverse.TryOf(function, out TimeExpr? second))
        {
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "druga droga: ułamki proste i tablica", "wynikiem metody residuów", second == original,
                "Rozkładamy F(s) na ułamki proste, każdy z tablicy (T5, T6, T9, T10), i porównujemy z wynikiem residuów.",
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), second.ToMathNode())));
        }
        if (!prepared.Numerator.IsZero && CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out ImmutableArray<FractionPart>? parts))
        {
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "współczynniki metodą porównania", "residuami", CoefficientComparison.AgreesWithResidues(prepared, parts.Value),
                "Współczynniki rozkładu na ułamki proste liczymy drugi raz, porównując współczynniki przy potęgach s, i porównujemy z residuami."));
        }

        bool transformAgrees = PropertyTransform.TryTransform(original, out DelayedImage? image) && image.Delay.IsZero && Surds.Reduce(image.Function - function).IsZero;
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "transformata wyniku", SolutionBlocks.Transform, transformAgrees,
            "Liczymy ℒ[f(t)] z tablicy i porównujemy z F(s).", MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("ℒ"), new MathNode.Group(Name("f", new MathNode.Symbol("t")))), DisplayBuilder.FromRational(function))));
        ValueCheck values = LimitValues.Check(function, original);
        if (values.Initial.Applicable == true)
        {
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "wartość początkowa", SolutionBlocks.InitialValueTheorem, values.Initial.Value == values.AtZero,
                $"Z wyniku f(0⁺) = {Text(values.AtZero)}; lim sF(s) dla s → ∞ = {Text(values.Initial.Value!)}."));
        }

        if (!transformAgrees || !hyperbolicAgrees || !values.Agrees || steps.Any(step => step.Verdict?.StartsWith("niezgodne", StringComparison.Ordinal) == true))
        {
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            return false;
        }

        solution = new Solution("Transformata odwrotna", "metoda residuów", steps, MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), original.ToMathNode()),
            verifiedBy: ["transformata wyniku", "twierdzenie o wartości początkowej"]);
        return true;
    }

    private static IEnumerable<string> Notes(ImmutableArray<ResiduePole> poles)
    {
        if (poles.Any(pole => pole.Multiplicity == 1))
        {
            yield return "Dla bieguna pojedynczego (n = 1) czynnik 1/(n−1)! = 1/0! = 1, więc wzór to sama granica bez pochodnej.";
        }

        if (poles.Any(pole => pole.Multiplicity == 2))
        {
            yield return "Dla bieguna podwójnego (n = 2) 1/(n−1)! = 1/1! = 1: wystarczy jedna pochodna.";
        }

        if (poles.Any(pole => pole.Multiplicity > 2))
        {
            yield return "Dla bieguna n-krotnego z n ≥ 3 pochodną rzędu n − 1 dzielimy przez (n − 1)!.";
        }

        yield return "Stałą sprzed ℒ⁻¹ mnożymy dopiero sumę residuów.";
    }

    private static SolutionStep PoleStep(int number, ResiduePole pole, PreparedInverse prepared)
    {
        string name = $"s{Sub(pole.Index)}";
        MathNode value = Value(pole.Value);
        MathNode residue = MathNode.RowOf(new MathNode.Text("Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))));
        MathNode linear = Linear(pole.Value);
        bool conjugate = pole.Value.Imaginary.Sign < 0;
        MathNode limit;
        string text;
        if (pole.Multiplicity == 1)
        {
            MathNode crossed = MathNode.ProductOf(new MathNode.Cancel(new MathNode.Group(linear)), new MathNode.Group(Fraction(prepared.Numerator, prepared.Denominator.Factors, pole.Value)));
            limit = new MathNode.Limit(MathNode.ProductOf(crossed, Exponential(S)), S, value);
            text = $"Biegun pojedynczy {name} = {UnicodeFormatter.Format(value)}: mnożymy F(s)·e^(st) przez (s − {name}), skracamy ten czynnik (przekreślony) i podstawiamy s = {name}.";
        }
        else
        {
            return MultipleStep(number, pole, prepared, residue, linear);
        }

        MathNode head = MathNode.RowOf(residue, new MathNode.Text($" dla s = {name}"));
        if (pole.Value.IsReal)
        {
            return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.pole", text,
                MathNode.EquationOf(head, limit, pole.Original.ToMathNode()));
        }

        // K·e^(s₁t) with a complex K; the pair gives K·e^(s₁t) + K̄·e^(s̄₁t) = 2·Re[K·e^(s₁t)].
        ExactComplex k = pole.Coefficients[0];
        MathNode exponential = new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(new MathNode.Group(value), new MathNode.Symbol("t")));
        MathNode residueValue = MathNode.ProductOf(new MathNode.Group(ExactDisplay.FromComplex(k)), exponential);
        if (conjugate)
        {
            text += " Residuum w biegunie sprzężonym jest liczbą sprzężoną do poprzedniego, więc razem dają 2·Re[K·e^(s₁t)] (policzone wyżej).";
            return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.conjugate", text, MathNode.EquationOf(head, limit, residueValue));
        }

        text += $" Residuum jest liczbą zespoloną K = {UnicodeFormatter.Format(ExactDisplay.FromComplex(k))}. Para sprzężona daje K·e^({name}t) + K̄·e^({name}̄t) = 2·Re[K·e^({name}t)]"
            + " = e^(σt)(2·Re K·cos ωt − 2·Im K·sin ωt), czyli postać rzeczywistą (D28).";
        MathNode twice = MathNode.RowOf(new MathNode.Text("2·Re"), new MathNode.Group(residueValue));
        return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.complex", text,
            MathNode.EquationOf(head, limit, residueValue),
            MathNode.EquationOf(twice, pole.Original.ToMathNode()));
    }

    // 1/(n−1)!·lim dⁿ⁻¹/dsⁿ⁻¹[(s − p)ⁿF(s)e^(st)]: the crossed-out factor, every derivative by the quotient rule and the product
    // rule with d/ds e^(st) = t·e^(st), the terms that vanish at s = p and the substitution.
    private static SolutionStep MultipleStep(int number, ResiduePole pole, PreparedInverse prepared, MathNode residue, MathNode linear)
    {
        string name = $"s{Sub(pole.Index)}";
        MathNode value = Value(pole.Value);
        int order = pole.Multiplicity - 1;
        ExactFactor factor = prepared.Denominator.Factors.First(f => f.Roots.Contains(pole.Value));
        UnivariatePolynomial others = prepared.Denominator.Factors.Where(other => !ReferenceEquals(other, factor))
            .Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, other) => acc * other.Polynomial.Pow(other.Power));
        var rest = new UnivariateRational(prepared.Numerator, others);
        MathNode power = new MathNode.Power(new MathNode.Group(linear), new MathNode.Number(pole.Multiplicity));
        MathNode crossed = MathNode.ProductOf(new MathNode.Cancel(power), new MathNode.Group(Fraction(prepared.Numerator, prepared.Denominator.Factors, pole.Value)), Exponential(S));
        MathNode before = new MathNode.Fraction(new MathNode.Number(BigRational.One), new MathNode.Text($"{order}!"));
        var formulas = new List<MathNode>
        {
            MathNode.EquationOf(MathNode.RowOf(residue, new MathNode.Text($" dla s = {name}")),
                MathNode.ProductOf(before, new MathNode.Limit(MathNode.RowOf(Derivative(order), new MathNode.Group(crossed)), S, value)),
                MathNode.ProductOf(before, new MathNode.Limit(MathNode.RowOf(Derivative(order), new MathNode.Group(ResidueExpression.Of(rest).ToMathNode())), S, value))),
        };
        ResidueExpression current = ResidueExpression.Of(rest);
        for (int k = 1; k <= order; k++)
        {
            ResidueDerivativeStep step = current.DerivativeStep();
            formulas.Add(MathNode.EquationOf(
                MathNode.RowOf(Derivative(1), new MathNode.Group(current.ToMathNode())),
                Written(step),
                step.Result.ToMathNode()));
            current = step.Result;
        }

        ImmutableArray<ExactComplex> limits = current.Limit(pole.Value);
        int[] vanishing = [.. Enumerable.Range(0, limits.Length).Where(m => limits[m].IsZero)];
        formulas.Add(MathNode.EquationOf(MathNode.RowOf(residue, new MathNode.Text($" dla s = {name}")), pole.Original.ToMathNode()));
        string text = $"Biegun {pole.Multiplicity}-krotny {name} = {UnicodeFormatter.Format(value)}: Res = 1/(n−1)!·lim dⁿ⁻¹/dsⁿ⁻¹[(s − {name})ⁿF(s)e^(st)] z n = {pole.Multiplicity}. "
            + $"Czynnik (s − {name}){Sup(pole.Multiplicity)} skracamy (przekreślony), potem różniczkujemy {(order == 1 ? "jeden raz" : $"{order} razy")} względem s: "
            + "wzór na pochodną ilorazu (f/g)′ = (f′g − fg′)/g² i iloczynu, d/ds e^(st) = t·e^(st) (t jest tu stałą)."
            + (vanishing.Length == 0 ? string.Empty : " W granicy s → " + name + " znikają składniki z " + string.Join(", ", vanishing.Select(m => m == 0 ? "t⁰" : m == 1 ? "t" : "t" + Sup(m))) + " (ich licznik jest równy 0).")
            + (order == 1 ? " Tu 1/(n−1)! = 1/1! = 1." : $" Na końcu dzielimy przez {order}! = {Factorial(order)}.");
        return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.multiple", text, [.. formulas]);
    }

    // [(f′g − fg′)/g² + (f/g)·t]e^(st) for every coefficient, with the parts of the quotient rule unexpanded.
    private static MathNode Written(ResidueDerivativeStep step)
    {
        var terms = new List<MathNode.SumTerm>();
        for (int k = 0; k < step.QuotientRules.Length; k++)
        {
            DerivativeStep rule = step.QuotientRules[k];
            if (rule.Numerator.IsZero)
            {
                continue;
            }

            MathNode subtracted = MathNode.ProductOf(Grouped(rule.Numerator), Grouped(rule.DenominatorDerivative));
            MathNode top = rule.DenominatorDerivative.IsZero
                ? Poly(rule.NumeratorDerivative)
                : rule.NumeratorDerivative.IsZero
                    ? MathNode.SumOf(MathNode.Minus(subtracted))
                    : MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(Grouped(rule.NumeratorDerivative), Grouped(rule.Denominator))), MathNode.Minus(subtracted));
            MathNode quotient = rule.DenominatorDerivative.IsZero
                ? new MathNode.Fraction(top, Poly(rule.Denominator))
                : new MathNode.Fraction(top, new MathNode.Power(Grouped(rule.Denominator), new MathNode.Number(2)));
            terms.Add(MathNode.Plus(Times(quotient, k)));
            terms.Add(MathNode.Plus(Times(new MathNode.Fraction(Poly(rule.Numerator), Poly(rule.Denominator)), k + 1)));
        }

        return MathNode.ProductOf(new MathNode.Group(new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms))), Exponential(S));
    }

    private static MathNode Times(MathNode node, int power) => power == 0 ? node
        : MathNode.ProductOf(node, power == 1 ? new MathNode.Symbol("t") : new MathNode.Power(new MathNode.Symbol("t"), new MathNode.Number(power)));

    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    private static MathNode Grouped(UnivariatePolynomial polynomial) => polynomial.Degree >= 1 && polynomial.Coefficients.Skip(1).Any(c => !c.IsZero)
        ? new MathNode.Group(Poly(polynomial))
        : Poly(polynomial);

    private static MathNode Derivative(int order) => new MathNode.Text(order == 1 ? "d/ds" : $"d{Sup(order)}/ds{Sup(order)}");

    // Σ cₘtᵐe^(pt) for a real pole; 2·Re[Σ cₘtᵐe^((σ+jω)t)] for σ + jω with ω > 0; nothing for σ − jω.
    private static TimeExpr TimeOf(ExactComplex pole, ImmutableArray<ExactComplex> coefficients)
    {
        var terms = new List<TimeExprTerm>();
        for (int m = 0; m < coefficients.Length; m++)
        {
            ExactComplex c = coefficients[m];
            if (pole.IsReal)
            {
                terms.Add(new TimeWave(Number(c.Real), m, Number(pole.Real)));
            }
            else if (pole.Imaginary.Sign > 0)
            {
                RationalFunction two = ParamValue.Of(new BigRational(2));
                terms.Add(new TimeWave(two * Number(c.Real), m, Number(pole.Real), WaveShape.Cosine, Number(pole.Imaginary)));
                terms.Add(new TimeWave(-(two * Number(c.Imaginary)), m, Number(pole.Real), WaveShape.Sine, Number(pole.Imaginary)));
            }
        }

        return TimeExpr.Of(terms);
    }

    private static RationalFunction Number(QuadraticSurd value) => Surds.Reduce(value.IsRational
        ? ParamValue.Of(value.Rational)
        : ParamValue.Of(value.Rational) + (ParamValue.Of(value.Irrational) * Surds.Sqrt(new BigRational(value.Radicand))));

    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));

    private static MathNode Value(ExactComplex value) => value.IsReal ? ExactDisplay.FromSurd(value.Real) : ExactDisplay.FromComplex(value);

    // s − p: a polynomial for a rational p, s − (p) otherwise.
    private static MathNode Linear(ExactComplex pole) => pole.IsReal && pole.Real.IsRational
        ? DisplayBuilder.FromPolynomial(UnivariatePolynomial.FromCoefficients([BigRational.One, -pole.Real.Rational]).ToPolynomial(Symbol.S))
        : MathNode.SumOf(MathNode.Plus(S), MathNode.Minus(new MathNode.Group(Value(pole))));

    // N(s)/(factors); the factor of the pole (for a quadratic its part s − p) crossed out.
    private static MathNode Fraction(UnivariatePolynomial numerator, ImmutableArray<ExactFactor> factors, ExactComplex? crossed = null)
    {
        var parts = new List<MathNode>();
        foreach (ExactFactor factor in factors)
        {
            bool hasPole = crossed is { } p && factor.Roots.Contains(p);
            MathNode node;
            if (hasPole && factor.Polynomial.Degree == 2)
            {
                ExactComplex other = factor.Roots.First(root => root != crossed!.Value);
                node = MathNode.ProductOf(new MathNode.Cancel(new MathNode.Group(Linear(crossed!.Value))), new MathNode.Group(Linear(other)));
            }
            else
            {
                MathNode inner = DisplayBuilder.FromPolynomial(factor.Polynomial.ToPolynomial(Symbol.S));
                bool bare = factor.Polynomial.Degree == 1 && factor.Polynomial.Coefficients[1].IsZero;
                node = bare ? inner : new MathNode.Group(inner);
                node = factor.Power == 1 ? node : new MathNode.Power(node, new MathNode.Number(factor.Power));
                if (hasPole)
                {
                    node = new MathNode.Cancel(node);
                }
            }

            parts.Add(node);
        }

        MathNode bottom = parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts);
        return new MathNode.Fraction(DisplayBuilder.FromPolynomial(numerator.ToPolynomial(Symbol.S)), bottom);
    }

    private static MathNode Exponential(MathNode s) => new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(s, new MathNode.Symbol("t")));

    private static MathNode Name(string name, MathNode argument) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument));

    private static string Text(RationalFunction value) => TextFormatter.Format(Surds.Rewrite(DisplayBuilder.FromRational(value)));

    private static string Sub(int n) => string.Concat(n.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => (char)('₀' + (c - '0'))));

    private static string Sup(int n) => string.Concat(n.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0']));

    private static SolutionStep Renumber(SolutionStep step, int number) =>
        new(number, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict);

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
