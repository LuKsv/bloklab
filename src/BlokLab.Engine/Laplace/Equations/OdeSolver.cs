using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Solves a linear differential equation with constant coefficients by the Laplace transform, step by step as in the
/// solutions of the classes (docs/STYL.md §2): the transform of every element written out, the equation in s, X(s) taken
/// out before the bracket, partial fractions, the table, the result in a frame and the check of the initial conditions
/// and of the equation itself (exact substitution). Coefficients, rates and initial values may hold parameters.
/// </summary>
public static class OdeSolver
{
    private const string LaplaceSign = "ℒ";
    private const string InverseLaplaceSign = "ℒ⁻¹";

    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>Solves <paramref name="ode"/> with the values <c>x(0⁺), x′(0⁺), …</c>, all given; on failure a Polish message says why.</summary>
    /// <exception cref="ArgumentException">The number of values is not the order of the equation.</exception>
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error) =>
        TrySolve(ode, conditions, [], out solution, out error);

    /// <summary>
    /// Solves <paramref name="ode"/> with the values <c>x(0⁺), x′(0⁺), …</c>; the orders in <paramref name="notGiven"/> were not typed
    /// (their value is 0) and the step „Dane” says that they are assumed. On failure a Polish message says why.
    /// </summary>
    /// <exception cref="ArgumentException">The number of values is not the order of the equation.</exception>
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IReadOnlyCollection<int> notGiven, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(ode);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(notGiven);
        if (conditions.Count != ode.Order)
        {
            throw new ArgumentException($"An equation of order {ode.Order} needs {ode.Order} initial values.", nameof(conditions));
        }

        solution = null;
        if (!ode.Shifted.IsEmpty)
        {
            // Delayed steps and impulses: linearity and the shift theorem (ShiftedOdeSolver).
            return ShiftedOdeSolver.TrySolve(ode, conditions, notGiven, out solution, out error);
        }

        var context = new Context(ode, conditions, [.. notGiven.Where(k => k >= 0 && k < ode.Order).Distinct().Order()]);
        RationalFunction transform = context.Transform();
        ParamPolynomial numerator = ParamPolynomial.FromPolynomial(transform.Numerator);
        ParamPolynomial denominator = ParamPolynomial.FromPolynomial(transform.Denominator);
        RationalFunction constant = denominator.Leading;
        List<(ParamFactor Factor, int Power)> factors = [];
        List<(Symbol Root, RationalFunction Square)> roots = [];
        if (!numerator.IsZero)
        {
            string[] taken = [.. ode.Parameters, .. conditions.SelectMany(ParamValue.Names)];
            if (!ParamFactorization.TryFactor(denominator, ode.Forcing.Select(t => t.Factor()), taken, out RationalFunction? found, out List<(ParamFactor Factor, int Power)>? split, out List<(Symbol Root, RationalFunction Square)>? named, out error))
            {
                return false;
            }

            // As with numbers: real poles first, then the pairs (the decaying parts before the oscillations).
            (constant, factors, roots) = (found, [.. split.OrderBy(f => f.Factor.IsQuadratic)], named);
        }

        // A frequency written by a new symbol (ω = √(k/m)) is reduced by its square in everything below.
        using IDisposable scope = Surds.Define(roots);

        List<ParamFraction> fractions = ParamPartialFractions.Of(numerator, constant, factors);
        var parts = new List<(ParamFraction Fraction, IReadOnlyList<ParamTimeTerm> Original)>();
        foreach (ParamFraction fraction in fractions)
        {
            parts.Add((fraction, Invert(fraction)));
        }

        ImmutableArray<ParamTimeTerm> result = TimeCalculus.Combine(parts.SelectMany(p => p.Original));
        IReadOnlyList<MathNode> assumptions = ParamAssumptions.Of(
            [ode.Coefficients[^1], constant, .. factors.Where(f => f.Factor.IsQuadratic).Select(f => f.Factor.Omega), .. Separations(factors)],
            [
                .. ode.Coefficients, .. conditions,
                .. factors.SelectMany(f => new[] { f.Factor.Pole, f.Factor.Omega }),
                .. fractions.SelectMany(f => f.Numerator.Ascending),
                .. parts.SelectMany(p => p.Original).SelectMany(t => new[] { t.Coefficient, t.Rate, t.Frequency }),
                .. result.SelectMany(t => new[] { t.Coefficient, t.Rate, t.Frequency }),
            ],
            [.. roots.Select(r => Context.RootParts(r.Square).Inside)]);
        var steps = new List<SolutionStep>
        {
            context.GivenStep(1, assumptions, roots),
            context.ElementsStep(2),
            context.EquationInSStep(3),
            context.TransformStep(4, transform, numerator, constant, factors),
        };
        if (fractions.Count > 0)
        {
            steps.Add(context.FractionsStep(steps.Count + 1, numerator, constant, factors, fractions));
            steps.Add(context.InverseStep(steps.Count + 1, parts));
        }

        steps.Add(context.ResultStep(steps.Count + 1, result));
        (SolutionStep check, List<string> verified, List<string> warnings) = context.CheckStep(steps.Count + 1, result, transform);
        steps.Add(check);
        MathNode final = Surds.Rewrite(MathNode.EquationOf(context.UnknownOfTime(), TimeDisplay.Folded(result) ?? TimeDisplay.Shared(result) ?? TimeDisplay.Sum(result)));
        solution = new OdeSolution(
            new Solution($"Równanie różniczkowe rzędu {ode.Order}", "Metoda transformaty Laplace’a: rozpisanie każdego elementu, ułamki proste, tablica.", [.. steps.Select(WithRoots)], final, warnings, verified),
            transform,
            result);
        error = null;
        return true;
    }

    // Root symbols (D26) shown as √d in the formulas and in the text of a step.
    private static SolutionStep WithRoots(SolutionStep step)
    {
        RichText body = new([.. step.Body.Segments.Select(segment => segment is RichText.MathSegment math ? math with { Node = Surds.Rewrite(math.Node) } : segment)]);
        return new SolutionStep(step.Number, step.Title, step.RuleId, body, [.. step.Formulas.Select(Surds.Rewrite)], step.Snapshot, step.Highlights, step.Legend);
    }

    // Different factors must stay different: two real poles must not meet (a ≠ b), two pairs with one σ must not have one ω.
    private static IEnumerable<RationalFunction> Separations(List<(ParamFactor Factor, int Power)> factors)
    {
        for (int i = 0; i < factors.Count; i++)
        {
            for (int j = i + 1; j < factors.Count; j++)
            {
                (ParamFactor a, ParamFactor b) = (factors[i].Factor, factors[j].Factor);
                if (!a.IsQuadratic && !b.IsQuadratic)
                {
                    yield return a.Pole - b.Pole;
                }
                else if (a.IsQuadratic && b.IsQuadratic && a.Pole == b.Pole)
                {
                    yield return a.Omega - b.Omega;
                }
            }
        }
    }

    // A/(s − p)ᵏ → A/(k − 1)! · tᵏ⁻¹e^(pt); (Bs + C)/((s − σ)² + ω²) → B e^(σt) cos ωt + (C + Bσ)/ω · e^(σt) sin ωt.
    private static List<ParamTimeTerm> Invert(ParamFraction fraction)
    {
        ParamFactor factor = fraction.Factor;
        if (!factor.IsQuadratic)
        {
            RationalFunction factorial = Enumerable.Range(2, Math.Max(0, fraction.Power - 2)).Aggregate(RationalFunction.One, (acc, i) => acc * i);
            return [new ParamTimeTerm(fraction.Numerator[0] / factorial, fraction.Power - 1, factor.Pole)];
        }

        if (fraction.Power > 1)
        {
            return InvertRepeatedPair(fraction);
        }

        (RationalFunction cosine, RationalFunction sine) = SquareParts(fraction);
        var terms = new List<ParamTimeTerm>();
        if (!cosine.IsZero)
        {
            terms.Add(new ParamTimeTerm(cosine, 0, factor.Pole, TimeShape.Cosine, factor.Omega));
        }

        if (!sine.IsZero)
        {
            terms.Add(new ParamTimeTerm(sine, 0, factor.Pole, TimeShape.Sine, factor.Omega));
        }

        return terms;
    }

    // (Bs + C)/((s − σ)² + ω²)ᵏ, k ≥ 2 (resonance): the original is a sum of tʲe^(σt) cos ωt and tʲe^(σt) sin ωt, j < k
    // (T13, T14, T17 shifted by W2). Their transforms over the common denominator must give the numerator: 2k linear
    // equations for 2k coefficients, solved exactly (the coefficients may hold parameters).
    private static List<ParamTimeTerm> InvertRepeatedPair(ParamFraction fraction)
    {
        ParamFactor factor = fraction.Factor;
        int size = 2 * fraction.Power;
        ParamPolynomial whole = factor.Base.Pow(fraction.Power);
        var basis = new List<ParamTimeTerm>();
        for (int j = 0; j < fraction.Power; j++)
        {
            basis.Add(new ParamTimeTerm(RationalFunction.One, j, factor.Pole, TimeShape.Cosine, factor.Omega));
            basis.Add(new ParamTimeTerm(RationalFunction.One, j, factor.Pole, TimeShape.Sine, factor.Omega));
        }

        var matrix = new RationalFunction[size, size + 1];
        for (int column = 0; column < size; column++)
        {
            ParamPolynomial cofactor = whole.DivideWithRemainder(basis[column].TransformDenominator(), out _);
            ParamPolynomial top = basis[column].TransformNumerator() * cofactor;
            for (int row = 0; row < size; row++)
            {
                matrix[row, column] = top[row];
            }
        }

        for (int row = 0; row < size; row++)
        {
            matrix[row, size] = fraction.Numerator[row];
        }

        RationalFunction[] solution = SolveExactly(matrix, size);
        return [.. basis.Select((term, i) => term.WithCoefficient(solution[i])).Where(term => !term.Coefficient.IsZero)];
    }

    // Gaussian elimination over rational functions of the parameters; the system has exactly one solution.
    private static RationalFunction[] SolveExactly(RationalFunction[,] matrix, int size)
    {
        for (int column = 0; column < size; column++)
        {
            int pivot = Enumerable.Range(column, size - column).First(row => !matrix[row, column].IsZero);
            for (int k = 0; k <= size; k++)
            {
                (matrix[column, k], matrix[pivot, k]) = (matrix[pivot, k], matrix[column, k]);
            }

            RationalFunction lead = matrix[column, column];
            for (int k = column; k <= size; k++)
            {
                matrix[column, k] = Surds.Reduce(matrix[column, k] / lead);
            }

            for (int row = 0; row < size; row++)
            {
                if (row != column && !matrix[row, column].IsZero)
                {
                    RationalFunction times = matrix[row, column];
                    for (int k = column; k <= size; k++)
                    {
                        matrix[row, k] = Surds.Reduce(matrix[row, k] - (times * matrix[column, k]));
                    }
                }
            }
        }

        return [.. Enumerable.Range(0, size).Select(row => matrix[row, size])];
    }

    // The coefficients of the cosine and sine parts of (Bs + C)/((s − σ)² + ω²).
    private static (RationalFunction Cosine, RationalFunction Sine) SquareParts(ParamFraction fraction)
    {
        RationalFunction b = fraction.Numerator[1];
        RationalFunction c = fraction.Numerator[0];
        return (b, Surds.Reduce((c + (b * fraction.Factor.Pole)) / fraction.Factor.Omega));
    }

    private sealed class Context(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IReadOnlyList<int> notGiven)
    {

        private MathNode X => new MathNode.Evaluated(ode.TransformSymbol, SDisplay.S);

        public MathNode UnknownOfTime() => new MathNode.Evaluated(ode.UnknownSymbol, Time);

        private MathNode Condition(int order) =>
            new MathNode.Evaluated(order == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, order), new MathNode.OneSided(new MathNode.Number(BigRational.Zero)));

        private MathNode OfTime(int order) =>
            order == 0 || ode.Notation == DerivativeNotation.Prime
                ? new MathNode.Evaluated(ode.DerivativeNode(order), Time)
                : ode.DerivativeNode(order);

        private static MathNode L(MathNode argument) => new MathNode.Function(LaplaceSign, argument, FunctionBrackets.Curly);

        private static MathNode LInverse(MathNode argument) => new MathNode.Function(InverseLaplaceSign, argument, FunctionBrackets.Curly);

        // P_k(s) = Σ_j x⁽ʲ⁾(0⁺)·s^(k−1−j): what ℒ[x⁽ᵏ⁾] subtracts from sᵏX(s).
        private ParamPolynomial InitialPart(int order) =>
            ParamPolynomial.FromAscending(Enumerable.Range(0, order).Select(power => conditions[order - 1 - power]));

        private ParamPolynomial Characteristic() => ParamPolynomial.FromAscending(ode.Coefficients);

        public RationalFunction Transform()
        {
            RationalFunction right = ode.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
            for (int k = 1; k <= ode.Order; k++)
            {
                right += (InitialPart(k) * ode.Coefficients[k]).ToRational();
            }

            return right / Characteristic().ToRational();
        }

        // q = outside² · inside, with every square factor of single terms taken out: ω²(1 − ζ²) → ω, 1 − ζ²; (4km − b²)/(4m²) → 1/(2m), 4km − b²; k/m → 1, k/m.
        public static (RationalFunction Outside, RationalFunction Inside) RootParts(RationalFunction square)
        {
            (Polynomial topOut, Polynomial topIn) = SquarePart(square.Numerator);
            (Polynomial bottomOut, Polynomial bottomIn) = SquarePart(square.Denominator);
            return (new RationalFunction(topOut, bottomOut), new RationalFunction(topIn, bottomIn));
        }

        private static (Polynomial Outside, Polynomial Inside) SquarePart(Polynomial polynomial)
        {
            Monomial content = polynomial.MonomialContent;
            Monomial outside = Monomial.FromFactors(content.Factors.Where(f => f.Exponent >= 2).Select(f => (f.Symbol, f.Exponent / 2)));
            Polynomial outsidePolynomial = Polynomial.FromTerms([(outside, BigRational.One)]);
            Polynomial square = outsidePolynomial * outsidePolynomial;
            BigRational numeric = polynomial.NumericContent;
            BigInteger whole = IntegerRoot(numeric.Numerator);
            BigInteger part = IntegerRoot(numeric.Denominator);
            BigRational scale = whole * whole == numeric.Numerator && part * part == numeric.Denominator ? new BigRational(whole, part) : BigRational.One;
            Polynomial inside = Polynomial.TryDivideExact(polynomial, square * (scale * scale), out Polynomial? quotient) ? quotient : polynomial;
            return (Polynomial.TryDivideExact(polynomial, square * (scale * scale), out _) ? outsidePolynomial * scale : Polynomial.One, inside);
        }

        private static BigInteger IntegerRoot(BigInteger n)
        {
            BigInteger x = BigInteger.Abs(n);
            BigInteger y = (x + 1) / 2;
            while (y < x)
            {
                x = y;
                y = (x + (BigInteger.Abs(n) / x)) / 2;
            }

            return x;
        }

        public SolutionStep GivenStep(int number, IReadOnlyList<MathNode> assumptions, IReadOnlyList<(Symbol Root, RationalFunction Square)> roots)
        {
            var formulas = new List<MathNode> { ode.ToMathNode() };
            for (int k = 0; k < ode.Order; k++)
            {
                formulas.Add(MathNode.EquationOf(Condition(k), ParamValue.Signed(conditions[k])));
            }

            formulas.Add(MathNode.EquationOf(UnknownOfTime(), new MathNode.Text("?")));
            RichTextBuilder body = new RichTextBuilder()
                .AddText($"Równanie liniowe rzędu {ode.Order} o stałych współczynnikach i warunki początkowe. Szukamy ")
                .AddMath(UnknownOfTime())
                .AddText(" dla t ≥ 0.");
            if (notGiven.Count > 0)
            {
                // The values nobody typed are an assumption, not data: say so.
                body.AddText(notGiven.Count == 1 ? " Warunku " : " Warunków ");
                for (int i = 0; i < notGiven.Count; i++)
                {
                    body.AddText(i == 0 ? "" : i == notGiven.Count - 1 ? " i " : ", ").AddMath(Condition(notGiven[i]));
                }

                body.AddText(" nie podano, więc przyjmujemy " + (notGiven.Count == 1 ? "go" : "je") + " równe 0.");
            }
            ImmutableArray<string> parameters = [.. ode.Parameters.Union(conditions.SelectMany(ParamValue.Names)).Distinct().Order(StringComparer.Ordinal)];
            if (!parameters.IsEmpty)
            {
                body.AddText((parameters.Length == 1 ? " Parametr " : " Parametry ") + string.Join(", ", parameters)
                    + (parameters.Length == 1 ? " jest stałą" : " są stałymi") + ".");
            }

            foreach ((Symbol root, RationalFunction square) in roots)
            {
                // ω² = k/m: the new symbol, its value with the root sign and the case it assumes.
                (RationalFunction outside, RationalFunction inside) = RootParts(square);
                MathNode rootNode = new MathNode.Root(ParamValue.Node(inside));
                MathNode value = ParamValue.IsOne(outside) ? rootNode
                    : outside.Numerator == Polynomial.One ? new MathNode.Fraction(rootNode, ParamValue.Node(RationalFunction.FromPolynomial(outside.Denominator)))
                    : MathNode.ProductOf(ParamValue.Factor(outside), rootNode);
                body.AddText(" Oznaczmy ")
                    .AddMath(MathNode.EquationOf(LinearOde.SymbolOf(root.Name), value))
                    .AddText(" (zakładamy ")
                    .AddMath(MathNode.RowOf(ParamValue.Node(inside), new MathNode.Text(">"), new MathNode.Number(BigRational.Zero)))
                    .AddText(", czyli drgania).");
            }

            if (assumptions.Count > 0)
            {
                // Each divisor of the solution, named: the result holds only where none of them is zero.
                body.AddText(" Zakładamy: ");
                for (int i = 0; i < assumptions.Count; i++)
                {
                    body.AddText(i == 0 ? "" : ", ").AddMath(assumptions[i]);
                }

                body.AddText(".");
            }

            return new SolutionStep(number, "Dane", "dane", body.Build(), formulas);
        }

        public SolutionStep ElementsStep(int number)
        {
            var formulas = new List<MathNode>(ode.Identities);
            var tables = new SortedSet<int>();
            foreach (int order in ode.Left.Concat(ode.Right).Where(t => t.IsUnknown).Select(t => t.Order).Distinct().OrderDescending())
            {
                formulas.Add(UnknownElement(order));
            }

            var seen = new HashSet<ParamTimeTerm>();
            foreach (OdeTerm term in ode.Left.Concat(ode.Right).Where(t => !t.IsUnknown))
            {
                ParamTimeTerm known = Magnitude(term.KnownWithCoefficient!);
                if (seen.Add(known))
                {
                    // tⁿ·sin, tⁿ·cos: the denominator stays a power of the square, ((s − σ)² + ω²)ⁿ⁺¹, as in the table (T13, T14).
                    MathNode transform = known.Shape != TimeShape.Plain && known.Power > 0
                        ? new MathNode.Fraction(SDisplay.Polynomial(known.TransformNumerator()), new MathNode.Power(new MathNode.Group(SquareDenominator(known.Rate, known.Frequency)), new MathNode.Number(known.Power + 1)))
                        : DisplayBuilder.FromRational(known.ToLaplace());
                    formulas.Add(MathNode.EquationOf(L(TimeDisplay.Magnitude(known)), transform));
                    tables.Add(TableNumber(known.Shape, known.Power, known.Rate.IsZero));
                }
            }

            RichTextBuilder body = new();
            if (!ode.Identities.IsEmpty)
            {
                body.AddText("Iloczyn funkcji trygonometrycznych zamieniamy na sumę wzorami na iloczyn: sin α·cos β = ½[sin(α + β) + sin(α − β)], sin α·sin β = ½[cos(α − β) − cos(α + β)], cos α·cos β = ½[cos(α − β) + cos(α + β)]. ");
            }

            body
                .AddText("Transformata pochodnej (W5): ")
                .AddMath(MathNode.EquationOf(L(new MathNode.Derivative(ode.UnknownSymbol, 1)), MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(SDisplay.S, X)), MathNode.Minus(Condition(0)))));
            if (ode.Order > 1)
            {
                body.AddText(", dla wyższych rzędów każdy warunek początkowy odejmujemy z kolejną niższą potęgą s");
            }

            if (tables.Count > 0)
            {
                body.AddText("; funkcje znane z tablicy: " + string.Join(", ", tables.Select(t => "T" + t.ToString(CultureInfo.InvariantCulture))));
            }

            body.AddText(".");
            return new SolutionStep(number, "Rozpiszemy każdy element po kolei", "W5", body.Build(), formulas);
        }

        // ℒ[x″(t)] = s²X(s) − s·x(0⁺) − x′(0⁺) = s²X(s) − 2s − 4.
        private MathNode UnknownElement(int order)
        {
            if (order == 0)
            {
                return MathNode.EquationOf(L(OfTime(0)), X);
            }

            MathNode lead = MathNode.ProductOf(SDisplay.PowerOfS(order), X);
            var general = new List<MathNode.SumTerm> { MathNode.Plus(lead) };
            for (int j = 0; j < order; j++)
            {
                int power = order - 1 - j;
                MathNode condition = Condition(j);
                general.Add(MathNode.Minus(power == 0 ? condition : MathNode.ProductOf(SDisplay.PowerOfS(power), condition)));
            }

            var substituted = new List<MathNode.SumTerm> { MathNode.Plus(lead) };
            substituted.AddRange(SDisplay.PolynomialTerms(InitialPart(order), negate: true));
            MathNode substitutedNode = substituted.Count == 1 ? lead : MathNode.SumOf(substituted);
            return MathNode.EquationOf(L(OfTime(order)), MathNode.SumOf(general), substitutedNode);
        }

        // The transform of one typed term, without its sign: s²X(s) − 2s − 4, 4/s, 3(sX(s) − 1).
        private MathNode TermInS(OdeTerm term, bool grouped)
        {
            if (term.Known is not null)
            {
                return DisplayBuilder.FromRational(Magnitude(term.KnownWithCoefficient!).ToLaplace());
            }

            MathNode lead = term.Order == 0 ? X : MathNode.ProductOf(SDisplay.PowerOfS(term.Order), X);
            var parts = new List<MathNode.SumTerm> { MathNode.Plus(lead) };
            if (term.Order > 0)
            {
                parts.AddRange(SDisplay.PolynomialTerms(InitialPart(term.Order), negate: true));
            }

            MathNode inner = parts.Count == 1 ? lead : MathNode.SumOf(parts);
            RationalFunction magnitude = ParamValue.Abs(term.Coefficient);
            if (ParamValue.IsOne(magnitude))
            {
                return grouped && parts.Count > 1 ? new MathNode.Group(inner) : inner;
            }

            if (parts.Count > 1)
            {
                return MathNode.ProductOf(ParamValue.Factor(magnitude), new MathNode.Group(inner));
            }

            // LsI(s), not L(sI(s)).
            return inner is MathNode.Product product
                ? MathNode.ProductOf([ParamValue.Factor(magnitude), .. product.Factors])
                : MathNode.ProductOf(ParamValue.Factor(magnitude), inner);
        }

        private MathNode SideInS(ImmutableArray<OdeTerm> terms)
        {
            if (terms.IsEmpty)
            {
                return new MathNode.Number(BigRational.Zero);
            }

            var parts = new List<MathNode.SumTerm>();
            foreach (OdeTerm term in terms)
            {
                bool negative = ParamValue.IsNegative(term.Coefficient);
                MathNode node = TermInS(term, grouped: negative);
                if (!negative && node is MathNode.Sum sum)
                {
                    parts.AddRange(sum.Terms);
                }
                else
                {
                    parts.Add(new MathNode.SumTerm(negative, node));
                }
            }

            return parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts);
        }

        public SolutionStep EquationInSStep(int number)
        {
            MathNode equation = MathNode.EquationOf(SideInS(ode.Left), SideInS(ode.Right));
            RichText body = new RichTextBuilder().AddText("Podstawiamy transformaty do równania (transformata jest liniowa, W1):").Build();
            return new SolutionStep(number, "Równanie w dziedzinie s", "W1", body, [equation]);
        }

        public SolutionStep TransformStep(int number, RationalFunction transform, ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors)
        {
            ParamPolynomial initial = ParamPolynomial.Zero;
            for (int k = 1; k <= ode.Order; k++)
            {
                initial += InitialPart(k) * ode.Coefficients[k];
            }

            ParamPolynomial characteristic = Characteristic();
            var formulas = new List<MathNode> { MathNode.EquationOf(XTimes(characteristic), RightSide(initial, RationalFunction.One)) };
            RationalFunction multiplier = Multiplier(characteristic);
            if (!ParamValue.IsOne(multiplier))
            {
                // As on paper: „mnożę obie strony przez 2”, so that the bracket has whole coefficients.
                formulas.Add(MathNode.EquationOf(XTimes(characteristic * multiplier), RightSide(initial, multiplier)));
            }

            MathNode single = DisplayBuilder.FromRational(transform);
            MathNode? factored = factors.Count == 0 ? null : SDisplay.Factored(numerator, constant, factors);
            formulas.Add(factored is null || TextFormatter.Format(single) == TextFormatter.Format(factored)
                ? MathNode.EquationOf(X, single)
                : MathNode.EquationOf(X, single, factored));
            RichText body = new RichTextBuilder()
                .AddText("Wyrazy z ").AddMath(X).AddText(" zostawiamy po lewej stronie i wyłączamy ").AddMath(X)
                .AddText(" przed nawias, resztę przenosimy na prawą stronę.")
                .AddText(ParamValue.IsOne(multiplier) ? "" : $" Mnożymy obie strony przez {ParamValue.AsNumber(multiplier)}, żeby pozbyć się ułamków w nawiasie.")
                .AddText(" Dzielimy przez nawias i sprowadzamy do jednego ułamka.")
                .Build();
            return new SolutionStep(number, $"Wyznaczamy {ode.TransformName}(s)", "algebra", body, formulas);
        }

        // The transforms of the right side and the initial values, all multiplied by the factor.
        private MathNode RightSide(ParamPolynomial initial, RationalFunction factor)
        {
            var right = new List<MathNode.SumTerm>();
            foreach (ParamTimeTerm term in ode.Forcing)
            {
                right.Add(new MathNode.SumTerm(ParamValue.IsNegative(term.Coefficient), DisplayBuilder.FromRational(Magnitude(term).ToLaplace() * factor)));
            }

            right.AddRange(SDisplay.PolynomialTerms(initial * factor, negate: false));
            return right.Count switch
            {
                0 => new MathNode.Number(BigRational.Zero),
                1 when !right[0].Negative => right[0].Node,
                _ => MathNode.SumOf(right),
            };
        }

        public SolutionStep FractionsStep(int number, ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors, List<ParamFraction> fractions)
        {
            var formulas = new List<MathNode>();
            var body = new RichTextBuilder();
            bool onePole = fractions.Count > 1 && factors.Count == 1 && !factors[0].Factor.IsQuadratic;
            if (onePole)
            {
                // The numerator rewritten in powers of (s − p): (2s + 12)/(s + 2)² = (2(s + 2) + 8)/(s + 2)².
                RationalFunction pole = factors[0].Factor.Pole;
                int highest = factors[0].Power;
                ParamPolynomial top = numerator * constant.Inverse();
                var rewritten = new List<MathNode.SumTerm>();
                for (int k = top.Degree; k >= 0; k--)
                {
                    RationalFunction coefficient = Taylor(top, pole, k);
                    if (!coefficient.IsZero)
                    {
                        RationalFunction magnitude = ParamValue.Abs(coefficient);
                        MathNode node = k == 0 ? ParamValue.Node(magnitude) : ParamValue.Times(magnitude, SDisplay.LinearPower(pole, k));
                        rewritten.Add(new MathNode.SumTerm(ParamValue.IsNegative(coefficient), node));
                    }
                }

                formulas.Add(MathNode.EquationOf(X, new MathNode.Fraction(MathNode.SumOf(rewritten), SDisplay.LinearPower(pole, highest)), FractionsNode(fractions)));
                body.AddText("Mianownik ma jeden biegun, więc licznik zapisujemy przez ")
                    .AddMath(SDisplay.Linear(pole))
                    .AddText(" i dzielimy wyraz po wyrazie.");
            }
            else if (fractions.Count == 1)
            {
                if (!fractions[0].Factor.IsQuadratic)
                {
                    formulas.Add(MathNode.EquationOf(X, FractionsNode(fractions)));
                    body.AddText("To jest już pozycja tablicy.");
                }
            }
            else
            {
                Residues(numerator * constant.Inverse(), factors, fractions, formulas, body);
            }

            if (fractions.Any(t => t.Factor.IsQuadratic))
            {
                RationalFunction scale = SharedOf(fractions) ?? RationalFunction.One;
                foreach (ParamFraction term in Scaled(fractions, scale).Where(t => t.Factor.IsQuadratic))
                {
                    formulas.Add(CompletedSquare(term));
                }

                body.AddText((body.Build().Segments.IsEmpty ? "" : " ") + "Trójmian bez pierwiastków rzeczywistych dopełniamy do kwadratu, a licznik dzielimy na część z (s − σ) i stałą, żeby pasowały pozycje tablicy.");
                if (fractions.Any(t => t.Factor.IsQuadratic && t.Power > 1))
                {
                    body.AddText(" Trójmian w kwadracie to rezonans: pasują pozycje T13 (t·sin ωt) i T17 (sin ωt − ωt·cos ωt).");
                }
            }

            return new SolutionStep(number, $"{ode.TransformName}(s) jako suma prostych części", "ulamki", body.Build(), formulas);
        }

        public SolutionStep InverseStep(int number, IReadOnlyList<(ParamFraction Fraction, IReadOnlyList<ParamTimeTerm> Original)> parts)
        {
            var formulas = new List<MathNode>();
            var tables = new SortedSet<int>();
            bool shifted = false;
            RationalFunction? common = SharedOf([.. parts.Select(p => p.Fraction)]);
            if (common is not null)
            {
                // The factor 1/(a² + ω²) stays before the parenthesis; the parts inside are inverted.
                parts = [.. parts.Select(p => (Scaled([p.Fraction], common)[0], (IReadOnlyList<ParamTimeTerm>)[.. p.Original.Select(t => t.WithCoefficient(t.Coefficient * common))]))];
            }

            foreach ((ParamFraction term, IReadOnlyList<ParamTimeTerm> original) in parts)
            {
                ParamFactor factor = term.Factor;
                if (!factor.IsQuadratic)
                {
                    formulas.Add(MathNode.EquationOf(LInverse(SingleFraction(term)), TimeDisplay.Sum(original)));
                    tables.Add(TableNumber(TimeShape.Plain, term.Power - 1, factor.Pole.IsZero));
                    continue;
                }

                if (term.Power > 1)
                {
                    shifted |= !factor.Pole.IsZero;
                    formulas.AddRange(RepeatedPairInverse(term, original, tables));
                    continue;
                }

                (RationalFunction cosine, RationalFunction sine) = SquareParts(term);
                MathNode square = SquareDenominator(factor.Pole, factor.Omega);
                if (!cosine.IsZero)
                {
                    MathNode fraction = new MathNode.Fraction(SDisplay.Linear(factor.Pole), square);
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(cosine, fraction)), TimeDisplay.Sum([new ParamTimeTerm(cosine, 0, factor.Pole, TimeShape.Cosine, factor.Omega)])));
                    tables.Add(factor.Pole.IsZero ? 8 : 10);
                }

                if (!sine.IsZero)
                {
                    MathNode fraction = new MathNode.Fraction(ParamValue.Node(factor.Omega), square);
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(sine, fraction)), TimeDisplay.Sum([new ParamTimeTerm(sine, 0, factor.Pole, TimeShape.Sine, factor.Omega)])));
                    tables.Add(factor.Pole.IsZero ? 7 : 9);
                }
            }

            string list = string.Join(", ", tables.Select(t => "T" + t.ToString(CultureInfo.InvariantCulture)));
            shifted |= tables.Any(t => t is 9 or 10);
            var text = new RichTextBuilder()
                .AddText("Każdą część odwracamy z tablicy (" + list + ")" + (shifted ? "; przy (s − σ) działa przesunięcie w s, W2: ℒ⁻¹[F(s − σ)] = e^(σt)·f(t)." : "."));
            if (common is not null)
            {
                text.AddText(" Wspólny czynnik ").AddMath(TimeDisplay.Reciprocal(common)).AddText(" zostaje przed nawiasem, odwracamy części w nawiasie (transformata jest liniowa, W1).");
            }

            RichText body = text.Build();
            return new SolutionStep(number, "Transformata odwrotna każdej części", "tablica", body, formulas);
        }

        public SolutionStep ResultStep(int number, ImmutableArray<ParamTimeTerm> result)
        {
            MathNode expanded = TimeDisplay.Sum(result);
            MathNode? folded = TimeDisplay.Folded(result);
            MathNode? shared = folded is null ? TimeDisplay.Shared(result) : null;
            MathNode formula = (folded, shared) switch
            {
                (not null, _) => MathNode.EquationOf(UnknownOfTime(), expanded, new MathNode.Boxed(folded)),
                (_, not null) => MathNode.EquationOf(UnknownOfTime(), new MathNode.Boxed(shared)),
                _ => MathNode.EquationOf(UnknownOfTime(), new MathNode.Boxed(expanded)),
            };
            string how = (folded, shared) switch
            {
                (not null, _) => " i wyłączamy wspólny czynnik",
                (_, not null) => "; wspólny czynnik zostaje przed nawiasem",
                _ => "",
            };
            RichText body = new RichTextBuilder()
                .AddText("Dodajemy części" + how + ". Wynik dla t ≥ 0:")
                .Build();
            return new SolutionStep(number, "Wynik", "wynik", body, [formula]);
        }

        public (SolutionStep Step, List<string> Verified, List<string> Warnings) CheckStep(int number, ImmutableArray<ParamTimeTerm> result, RationalFunction transform)
        {
            var formulas = new List<MathNode>();
            var warnings = new List<string>();
            var verified = new List<string>();
            bool conditionsAgree = true;
            for (int k = 0; k < ode.Order; k++)
            {
                ImmutableArray<ParamTimeTerm> derivative = TimeCalculus.Derivative(result, k);
                RationalFunction value = TimeCalculus.ValueAtZero(derivative);
                conditionsAgree &= value == conditions[k];
                if (k > 0)
                {
                    formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Derivative(ode.UnknownSymbol, k), Time), TimeDisplay.Sum(derivative)));
                }

                List<MathNode.SumTerm> atZero = [.. derivative.Where(t => t.Power == 0 && t.Shape != TimeShape.Sine)
                    .Select(t => new MathNode.SumTerm(ParamValue.IsNegative(t.Coefficient), ParamValue.Factor(ParamValue.Abs(t.Coefficient))))];
                var sides = new List<MathNode> { Condition(k) };
                if (atZero.Count > 1)
                {
                    sides.Add(MathNode.SumOf(atZero));
                }

                sides.Add(ParamValue.Signed(value));
                formulas.Add(MathNode.EquationOf(sides));
            }

            if (conditionsAgree)
            {
                verified.Add("warunki początkowe");
            }
            else
            {
                warnings.Add("Wynik nie spełnia warunków początkowych: to błąd programu, zgłoś go.");
            }

            var residual = new List<ParamTimeTerm>();
            for (int k = 0; k <= ode.Order; k++)
            {
                residual.AddRange(TimeCalculus.Derivative(result, k).Select(t => t.WithCoefficient(t.Coefficient * ode.Coefficients[k])));
            }

            // The substitution as in the classes: the highest derivative, then the left side simplified, equal to the right side.
            ImmutableArray<ParamTimeTerm> highest = TimeCalculus.Derivative(result, ode.Order);
            formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Derivative(ode.UnknownSymbol, ode.Order), Time), TimeDisplay.Sum(highest)));
            MathNode leftSide = TimeDisplay.Sum(TimeCalculus.Combine(residual));
            residual.AddRange(ode.Forcing.Select(t => t.WithCoefficient(-t.Coefficient)));
            bool equationHolds = TimeCalculus.Combine(residual).IsEmpty;
            List<MathNode.SumTerm> substituted = [.. Enumerable.Range(0, ode.Order + 1).Reverse()
                .Where(k => !ode.Coefficients[k].IsZero)
                .Select(k => ParamValue.Term(ode.Coefficients[k], new MathNode.Evaluated(k == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, k), Time)))];
            MathNode lhs = substituted is [{ Negative: false } one] ? one.Node : MathNode.SumOf(substituted);
            MathNode rightSide = TimeDisplay.Sum(ode.Forcing);
            formulas.Add(equationHolds && leftSide == rightSide
                ? MathNode.EquationOf(lhs, leftSide)
                : MathNode.EquationOf(lhs, leftSide, rightSide));
            if (equationHolds)
            {
                verified.Add("podstawienie do równania");
            }
            else
            {
                warnings.Add("Wynik po podstawieniu nie spełnia równania: to błąd programu, zgłoś go.");
            }

            RationalFunction back = result.Aggregate(RationalFunction.Zero, (sum, t) => sum + t.ToLaplace());
            bool transformAgrees = Surds.Reduce(back - transform).IsZero;
            if (transformAgrees)
            {
                verified.Add("transformata wyniku");
            }

            RichText body = new RichTextBuilder()
                .AddText(conditionsAgree
                    ? "Podstawiamy t = 0⁺ do wyniku i do jego pochodnych: zgodne z warunkami początkowymi. "
                    : "Warunki początkowe się nie zgadzają. ")
                .AddText(equationHolds
                    ? $"Po podstawieniu {ode.Unknown}(t) i pochodnych do równania lewa strona jest równa prawej dla każdego t ≥ 0. "
                    : "Podstawienie do równania się nie zgadza. ")
                .AddText(transformAgrees ? $"Transformata wyniku jest równa {ode.TransformName}(s)." : "")
                .Build();
            return (new SolutionStep(number, "Sprawdzenie", "sprawdzenie", body, formulas), verified, warnings);
        }

        private MathNode XTimes(ParamPolynomial polynomial)
        {
            MathNode node = SDisplay.Polynomial(polynomial);
            return MathNode.ProductOf(X, node is MathNode.Sum ? new MathNode.Group(node) : node);
        }

        // The least common multiple of the denominators of numeric coefficients (1 when they are whole or have parameters).
        private static RationalFunction Multiplier(ParamPolynomial polynomial)
        {
            if (!polynomial.IsNumeric)
            {
                return RationalFunction.One;
            }

            System.Numerics.BigInteger lcm = System.Numerics.BigInteger.One;
            foreach (BigRational c in polynomial.ToNumeric().Coefficients)
            {
                lcm = lcm / System.Numerics.BigInteger.GreatestCommonDivisor(lcm, c.Denominator) * c.Denominator;
            }

            return ParamValue.Of(new BigRational(lcm));
        }

        // As on the classes: the form with letters (A/s + B/s² + C/(s + 4/3)), every letter by the residue formula with the
        // substitution shown, then the sum with the values. Quadratic factors get (Ds + E) and are found by comparing numerators.
        private void Residues(ParamPolynomial top, IReadOnlyList<(ParamFactor Factor, int Power)> factors, List<ParamFraction> fractions, List<MathNode> formulas, RichTextBuilder body)
        {
            Queue<string> letters = new(Enumerable.Range('A', 26).Select(c => ((char)c).ToString()).Where(l => !ode.Parameters.Contains(l) && l != ode.TransformName && l != "X"));
            var form = new List<MathNode.SumTerm>();
            var computed = new List<MathNode>();
            var poles = new List<(MathNode Pole, string Multiplicity)>();
            var compared = new List<MathNode>();
            foreach ((ParamFactor factor, int power) in factors)
            {
                if (factor.IsQuadratic)
                {
                    for (int j = 1; j <= power; j++)
                    {
                        string d = letters.Dequeue();
                        string e = letters.Dequeue();
                        MathNode bottom = SDisplay.Polynomial(factor.Base);
                        MathNode denominator = j == 1 ? bottom : new MathNode.Power(new MathNode.Group(bottom), new MathNode.Number(j));
                        form.Add(MathNode.Plus(new MathNode.Fraction(MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol(d), SDisplay.S)), MathNode.Plus(new MathNode.Symbol(e))), denominator)));
                        ParamPolynomial found = fractions.FirstOrDefault(f => f.Factor == factor && f.Power == j)?.Numerator ?? ParamPolynomial.Zero;
                        compared.Add(MathNode.EquationOf(new MathNode.Symbol(d), ParamValue.Signed(found[1])));
                        compared.Add(MathNode.EquationOf(new MathNode.Symbol(e), ParamValue.Signed(found[0])));
                    }

                    continue;
                }

                RationalFunction pole = factor.Pole;
                ParamPolynomial others = factors.Where(f => f.Factor != factor).Aggregate(ParamPolynomial.One, (product, f) => product * f.Factor.Base.Pow(f.Power));
                ParamPolynomial derivativeOfOthers = others.Derivative();
                poles.Add((MathNode.EquationOf(SDisplay.S, ParamValue.Signed(pole)), power == 1 ? "pojedynczy" : power == 2 ? "podwójny" : $"{power}-krotny"));
                var lettersOfPole = new List<string>();
                for (int j = 1; j <= power; j++)
                {
                    lettersOfPole.Add(letters.Dequeue());
                    form.Add(MathNode.Plus(new MathNode.Fraction(new MathNode.Symbol(lettersOfPole[^1]), SDisplay.LinearPower(pole, j))));
                }

                // (s − p)ᵐ·X(s) = top/others; its n-th derivative is numₙ/othersⁿ⁺¹ with numₙ₊₁ = numₙ′·others − (n + 1)·numₙ·others′.
                MathNode covered = power == 1 && pole.IsZero ? MathNode.ProductOf(SDisplay.S, X) : MathNode.ProductOf(Grouped(SDisplay.LinearPower(pole, power)), X);
                MathNode reduced = Over(top, factors, factor, 1);
                ParamPolynomial current = top;
                RationalFunction factorial = RationalFunction.One;
                for (int n = 0; n < power; n++)
                {
                    if (n > 0)
                    {
                        current = (current.Derivative() * others) - (current * derivativeOfOthers * ParamValue.Of(new BigRational(n)));
                        factorial *= ParamValue.Of(new BigRational(n));
                    }

                    RationalFunction value = Surds.Reduce(current.Evaluate(pole) / (others.Pow(n + 1).Evaluate(pole) * factorial));
                    RationalFunction expected = fractions.FirstOrDefault(f => f.Factor == factor && f.Power == power - n)?.Numerator[0] ?? RationalFunction.Zero;
                    if (!Surds.Reduce(value - expected).IsZero)
                    {
                        throw new InvalidOperationException("The residue disagrees with the partial fractions.");
                    }

                    MathNode point = ParamValue.Signed(pole);
                    MathNode letter = new MathNode.Symbol(lettersOfPole[power - n - 1]);
                    var sides = new List<MathNode> { letter };
                    MathNode Scaled(MathNode node) => n < 2 ? node : MathNode.ProductOf(new MathNode.Fraction(new MathNode.Number(BigRational.One), new MathNode.Symbol($"{n}!")), node);
                    sides.Add(Scaled(new MathNode.Evaluated(OfDerivative(n, covered), point, SDisplay.S)));
                    if (!others.Equals(ParamPolynomial.One) || n > 0)
                    {
                        sides.Add(Scaled(new MathNode.Evaluated(OfDerivative(n, reduced), point, SDisplay.S)));
                    }

                    if (n > 0)
                    {
                        sides.Add(Scaled(new MathNode.Evaluated(Over(current, factors, factor, n + 1), point, SDisplay.S)));
                    }

                    sides.Add(ParamValue.Signed(value));
                    computed.Add(MathNode.EquationOf(sides));
                }
            }

            formulas.Add(MathNode.EquationOf(X, Over(top, factors, null, 1), MathNode.SumOf(form)));
            formulas.AddRange(computed);
            formulas.AddRange(compared);
            formulas.Add(MathNode.EquationOf(X, SharedOf(fractions) is { } shared
                ? MathNode.ProductOf(TimeDisplay.Reciprocal(shared), new MathNode.Group(FractionsNode(Scaled(fractions, shared))))
                : FractionsNode(fractions)));
            string x = ode.TransformName + "(s)";
            body.AddText("Rozkładamy na ułamki proste. Bieguny: ");
            for (int i = 0; i < poles.Count; i++)
            {
                body.AddMath(poles[i].Pole).AddText($" ({poles[i].Multiplicity})" + (i < poles.Count - 1 ? ", " : ""));
            }

            body.AddText("; biegun k-krotny daje k ułamków z kolejnymi potęgami. ")
                .AddText($"Stałe liczymy metodą residuów: mnożymy {x} przez czynnik bieguna (skraca się w mianowniku) i podstawiamy biegun. ")
                .AddText(HasMultiplePole(factors) ? "Przy biegunie wielokrotnym stałe przy niższych potęgach dają kolejne pochodne tego iloczynu (n-ta pochodna dzielona przez n!)." : "");
            if (compared.Count > 0)
            {
                body.AddText(" Stałe przy trójmianie (licznik Ds + E) wynikają z porównania współczynników liczników.");
            }
        }

        // top / Π factors (without the one taken out), every factor to its power times the multiplier: G/(s + 4/3), −G/(s + 4/3)².
        private static MathNode Over(ParamPolynomial top, IReadOnlyList<(ParamFactor Factor, int Power)> factors, ParamFactor? without, int multiplier)
        {
            List<(ParamFactor Factor, int Power)> rest = [.. factors.Where(f => f.Factor != without)];
            if (rest.Count == 0)
            {
                return SDisplay.Polynomial(top);
            }

            var nodes = new List<MathNode>();
            foreach ((ParamFactor factor, int power) in rest)
            {
                MathNode node = factor.IsQuadratic ? SDisplay.Polynomial(factor.Base) : SDisplay.Linear(factor.Pole);
                int exponent = power * multiplier;
                bool alone = rest.Count == 1;
                MathNode grouped = node is MathNode.Sum && (!alone || exponent > 1) ? new MathNode.Group(node) : node;
                nodes.Add(exponent == 1 ? grouped : new MathNode.Power(grouped, new MathNode.Number(exponent)));
            }

            bool negative = !top.IsZero && top.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
            ParamPolynomial shown = negative ? -top : top;
            if (shown.Degree == 0 && ParamValue.AsNumber(shown[0]) is { IsInteger: false } number)
            {
                // 1/2 over s(s + 1/3) is 1/(2s(s + 1/3)).
                nodes.Insert(0, new MathNode.Number(new BigRational(number.Denominator)));
                shown = ParamPolynomial.Constant(ParamValue.Of(new BigRational(number.Numerator)));
            }
            else if (shown.Degree == 0 && shown[0].Denominator != Polynomial.One && !Surds.IsNumberWithRoots(shown[0].Numerator))
            {
                // A constant numerator E/L moves its denominator down: E/(Ls(s + R/L)), not (E/L)/(s(s + R/L)).
                nodes.Insert(0, ParamValue.Factor(new RationalFunction(shown[0].Denominator, Polynomial.One)));
                shown = ParamPolynomial.Constant(new RationalFunction(shown[0].Numerator, Polynomial.One));
            }

            MathNode fraction = new MathNode.Fraction(SDisplay.Polynomial(shown), nodes.Count == 1 ? nodes[0] : MathNode.ProductOf(nodes));
            return negative ? MathNode.Negate(fraction) : fraction;
        }

        // dⁿ/dsⁿ [expression] (the expression alone for n = 0).
        private static MathNode OfDerivative(int n, MathNode expression)
        {
            if (n == 0)
            {
                return expression;
            }

            MathNode d = new MathNode.Symbol("d");
            MathNode top = n == 1 ? d : new MathNode.Power(d, new MathNode.Number(n));
            MathNode bottom = MathNode.ProductOf(d, n == 1 ? SDisplay.S : new MathNode.Power(SDisplay.S, new MathNode.Number(n)));
            return MathNode.ProductOf(new MathNode.Fraction(top, bottom), new MathNode.Group(expression));
        }

        private static bool HasMultiplePole(IReadOnlyList<(ParamFactor Factor, int Power)> factors) => factors.Any(f => !f.Factor.IsQuadratic && f.Power > 1);

        private static MathNode Scaled(RationalFunction coefficient, MathNode fraction)
        {
            MathNode product = ParamValue.Times(ParamValue.Abs(coefficient), fraction);
            return ParamValue.IsNegative(coefficient) ? MathNode.Negate(product) : product;
        }

        private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

        private static ParamTimeTerm Magnitude(ParamTimeTerm term) => term.WithCoefficient(ParamValue.Abs(term.Coefficient));

        // The k-th coefficient of the polynomial in powers of (s − p).
        private static RationalFunction Taylor(ParamPolynomial polynomial, RationalFunction pole, int k)
        {
            ParamPolynomial derivative = polynomial;
            RationalFunction factorial = RationalFunction.One;
            for (int i = 1; i <= k; i++)
            {
                derivative = derivative.Derivative();
                factorial *= i;
            }

            return derivative.Evaluate(pole) / factorial;
        }

        // A/(s − p)ᵏ as one fraction with the sign in front.
        private static MathNode SingleFraction(ParamFraction term)
        {
            RationalFunction a = term.Numerator[0];
            MathNode fraction = LinearFraction(ParamValue.Abs(a), term.Factor.Pole, term.Power);
            return ParamValue.IsNegative(a) ? MathNode.Negate(fraction) : fraction;
        }

        // A/(s − p)ᵏ for A > 0; a fractional A stands before the fraction: (7/2)·1/(s + 1/3), E/R · 1/s.
        private static MathNode LinearFraction(RationalFunction a, RationalFunction pole, int power)
        {
            MathNode bottom = SDisplay.LinearPower(pole, power);
            return a.Denominator == Polynomial.One
                ? new MathNode.Fraction(ParamValue.Node(a), bottom)
                : MathNode.ProductOf(ParamValue.Factor(a), new MathNode.Fraction(new MathNode.Number(BigRational.One), bottom));
        }

        // The shared denominator of all the constants of the fractions (ParamValue.SharedDenominator), or null.
        private static RationalFunction? SharedOf(IReadOnlyList<ParamFraction> fractions) =>
            ParamValue.SharedDenominator(fractions.SelectMany(f => f.Numerator.Ascending));

        private static List<ParamFraction> Scaled(IEnumerable<ParamFraction> fractions, RationalFunction factor) =>
            [.. fractions.Select(f => f with { Numerator = f.Numerator * factor })];

        private static MathNode FractionsNode(List<ParamFraction> fractions)
        {
            var parts = new List<MathNode.SumTerm>();
            foreach (ParamFraction term in fractions)
            {
                if (!term.Factor.IsQuadratic)
                {
                    // One fraction as on paper: 9G/(16(s + 4/3)), E/(Rs).
                    RationalFunction a = ParamValue.Abs(term.Numerator[0]);
                    MathNode bottom = SDisplay.LinearPower(term.Factor.Pole, term.Power);
                    MathNode node = a.Denominator == Polynomial.One || !ParamValue.IsNumber(a) && Surds.IsNumberWithRoots(a.Numerator)
                        ? LinearFraction(a, term.Factor.Pole, term.Power)
                        : new MathNode.Fraction(
                            ParamValue.Node(new RationalFunction(a.Numerator, Polynomial.One)),
                            MathNode.ProductOf(ParamValue.Factor(new RationalFunction(a.Denominator, Polynomial.One)), Grouped(bottom)));
                    parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(term.Numerator[0]), node));
                }
                else
                {
                    bool negative = term.Numerator.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
                    MathNode top = SDisplay.Polynomial(negative ? -term.Numerator : term.Numerator);
                    MathNode bottom = SDisplay.Polynomial(term.Factor.Base);
                    MathNode power = term.Power == 1 ? bottom : new MathNode.Power(new MathNode.Group(bottom), new MathNode.Number(term.Power));
                    parts.Add(new MathNode.SumTerm(negative, new MathNode.Fraction(top, power)));
                }
            }

            return parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts);
        }

        // (s − σ)² + ω².
        private static MathNode SquareDenominator(RationalFunction sigma, RationalFunction omega)
        {
            MathNode square = sigma.IsZero ? SDisplay.PowerOfS(2) : new MathNode.Power(new MathNode.Group(SDisplay.Linear(sigma)), new MathNode.Number(2));
            MathNode omegaNode = ParamValue.Node(omega);
            MathNode omegaBase = omegaNode is MathNode.Number or MathNode.Symbol ? omegaNode : new MathNode.Group(omegaNode);
            MathNode omegaSquared = new MathNode.Power(omegaBase, new MathNode.Number(2));
            return MathNode.SumOf(MathNode.Plus(square), MathNode.Plus(omegaSquared));
        }

        // ((s − σ)² + ω²)ᵏ.
        private static MathNode SquarePower(ParamFactor factor, int power)
        {
            MathNode square = SquareDenominator(factor.Pole, factor.Omega);
            return power == 1 ? square : new MathNode.Power(new MathNode.Group(square), new MathNode.Number(power));
        }

        // The parts of (B(s − σ) + C′)/((s − σ)² + ω²)² that are in the table: B/(2ω) · 2ω(s − σ)/(…)² (T13) and C′/(2ω³) · 2ω³/(…)² (T17).
        private static List<(RationalFunction Factor, MathNode Fraction, int Table)> RepeatedPairParts(ParamFraction term)
        {
            ParamFactor factor = term.Factor;
            RationalFunction b = term.Numerator[1];
            RationalFunction c = Surds.Reduce(term.Numerator[0] + (b * factor.Pole));
            RationalFunction omega = factor.Omega;
            MathNode bottom = SquarePower(factor, 2);
            var parts = new List<(RationalFunction, MathNode, int)>();
            if (!b.IsZero)
            {
                RationalFunction two = ParamValue.Of(new BigRational(2)) * omega;
                parts.Add((Surds.Reduce(b / two), new MathNode.Fraction(ParamValue.Times(two, Grouped(SDisplay.Linear(factor.Pole))), bottom), 13));
            }

            if (!c.IsZero)
            {
                RationalFunction cube = Surds.Reduce(ParamValue.Of(new BigRational(2)) * omega * omega * omega);
                parts.Add((Surds.Reduce(c / cube), new MathNode.Fraction(ParamValue.Node(cube), bottom), 17));
            }

            return parts;
        }

        // ℒ⁻¹ of a repeated pair: for the square by T13 and T17, for a higher power by comparing the numerators.
        private static List<MathNode> RepeatedPairInverse(ParamFraction term, IReadOnlyList<ParamTimeTerm> original, SortedSet<int> tables)
        {
            ParamFactor factor = term.Factor;
            if (term.Power > 2)
            {
                tables.Add(13);
                tables.Add(14);
                MathNode whole = new MathNode.Fraction(SDisplay.Polynomial(term.Numerator), SquarePower(factor, term.Power));
                return [MathNode.EquationOf(LInverse(whole), TimeDisplay.Sum(original))];
            }

            var formulas = new List<MathNode>();
            foreach ((RationalFunction scale, MathNode fraction, int table) in RepeatedPairParts(term))
            {
                tables.Add(table);
                if (table == 13)
                {
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(scale, fraction)), TimeDisplay.Sum([new ParamTimeTerm(scale, 1, factor.Pole, TimeShape.Sine, factor.Omega)])));
                    continue;
                }

                ImmutableArray<ParamTimeTerm> shape = [new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero, TimeShape.Sine, factor.Omega), new ParamTimeTerm(-factor.Omega, 1, RationalFunction.Zero, TimeShape.Cosine, factor.Omega)];
                var factors = new List<MathNode>();
                RationalFunction magnitude = ParamValue.Abs(scale);
                if (!ParamValue.IsOne(magnitude))
                {
                    factors.Add(ParamValue.Factor(magnitude));
                }

                if (!factor.Pole.IsZero)
                {
                    factors.Add(TimeDisplay.Exponential(factor.Pole));
                }

                MathNode inner = TimeDisplay.Sum(shape);
                factors.Add(factors.Count > 0 ? new MathNode.Group(inner) : inner);
                MathNode product = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
                formulas.Add(MathNode.EquationOf(LInverse(Scaled(scale, fraction)), ParamValue.IsNegative(scale) ? MathNode.Negate(product) : product));
            }

            return formulas;
        }

        // (s + 4)/(s² + 4s + 13) = (s + 2)/((s + 2)² + 3²) + ⅔ · 3/((s + 2)² + 3²).
        private static MathNode CompletedSquare(ParamFraction term)
        {
            ParamFactor factor = term.Factor;
            if (term.Power > 1)
            {
                // (Bs + C)/(s² + 2s + 5)² = (B(s + 1) + C′)/((s + 1)² + 2²)², split into the entries T13 and T17.
                bool minus = term.Numerator.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
                MathNode given = new MathNode.Fraction(SDisplay.Polynomial(minus ? -term.Numerator : term.Numerator), new MathNode.Power(new MathNode.Group(SDisplay.Polynomial(factor.Base)), new MathNode.Number(term.Power)));
                MathNode start = minus ? MathNode.Negate(given) : given;
                if (term.Power > 2)
                {
                    return MathNode.EquationOf(start, new MathNode.Fraction(SDisplay.Polynomial(term.Numerator), SquarePower(factor, term.Power)));
                }

                List<MathNode.SumTerm> pieces = [.. RepeatedPairParts(term).Select(p => new MathNode.SumTerm(ParamValue.IsNegative(p.Factor), ParamValue.Times(ParamValue.Abs(p.Factor), p.Fraction)))];
                return MathNode.EquationOf(start, pieces is [{ Negative: false } one] ? one.Node : MathNode.SumOf(pieces));
            }

            (RationalFunction cosine, RationalFunction sine) = SquareParts(term);
            MathNode square = SquareDenominator(factor.Pole, factor.Omega);
            bool negative = term.Numerator.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
            MathNode original = new MathNode.Fraction(SDisplay.Polynomial(negative ? -term.Numerator : term.Numerator), SDisplay.Polynomial(factor.Base));
            var parts = new List<MathNode.SumTerm>();
            if (!cosine.IsZero)
            {
                parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(cosine), ParamValue.Times(ParamValue.Abs(cosine), new MathNode.Fraction(SDisplay.Linear(factor.Pole), square))));
            }

            if (!sine.IsZero)
            {
                parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(sine), ParamValue.Times(ParamValue.Abs(sine), new MathNode.Fraction(ParamValue.Node(factor.Omega), square))));
            }

            MathNode left = negative ? MathNode.Negate(original) : original;
            return MathNode.EquationOf(left, parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts));
        }

        private static int TableNumber(TimeShape shape, int power, bool rateIsZero) => (shape, power, rateIsZero) switch
        {
            (TimeShape.Plain, 0, true) => 2,
            (TimeShape.Plain, 1, true) => 3,
            (TimeShape.Plain, _, true) => 4,
            (TimeShape.Plain, 0, false) => 5,
            (TimeShape.Plain, _, false) => 6,
            (TimeShape.Sine, 0, true) => 7,
            (TimeShape.Cosine, 0, true) => 8,
            (TimeShape.Sine, 0, false) => 9,
            (TimeShape.Cosine, 0, false) => 10,
            (TimeShape.Sine, _, _) => 13,
            _ => 14,
        };
    }
}
