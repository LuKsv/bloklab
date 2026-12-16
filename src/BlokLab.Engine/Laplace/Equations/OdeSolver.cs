using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Solves a linear differential equation with constant coefficients by the Laplace transform, step by step as in the
/// solutions of the classes (docs/STYL.md §2): the transform of every element written out, the equation in s, X(s) taken
/// out before the bracket, partial fractions, the table, the result in a frame and the check of the initial conditions
/// and of the equation itself (exact substitution).
/// </summary>
public static class OdeSolver
{
    private const string LaplaceSign = "ℒ";
    private const string InverseLaplaceSign = "ℒ⁻¹";

    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>Solves <paramref name="ode"/> with the values <c>x(0⁺), x′(0⁺), …</c>; on failure a Polish message says why.</summary>
    /// <exception cref="ArgumentException">The number of values is not the order of the equation.</exception>
    public static bool TrySolve(LinearOde ode, IReadOnlyList<BigRational> conditions, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(ode);
        ArgumentNullException.ThrowIfNull(conditions);
        if (conditions.Count != ode.Order)
        {
            throw new ArgumentException($"An equation of order {ode.Order} needs {ode.Order} initial values.", nameof(conditions));
        }

        var context = new Context(ode, conditions);
        RationalFunction transform = context.Transform();
        ImmutableArray<PartialFractionTerm>? exact = ExactPartialFractions.Of(transform);
        var parts = new List<(PartialFractionTerm Term, IReadOnlyList<TimeTerm> Original)>();
        foreach (PartialFractionTerm term in exact ?? [])
        {
            try
            {
                parts.Add((term, InverseLaplace.Invert(term)));
            }
            catch (ArgumentException)
            {
                exact = null;
                break;
            }
        }

        if (exact is not { } fractions)
        {
            solution = null;
            error = $"Mianownik {ode.TransformName}(s) ma pierwiastki niewymierne albo wielokrotne zespolone (rezonans), a program rozpisuje na razie bieguny wymierne i pojedyncze pary zespolone z wymierną częstością. Spróbuj innych współczynników.";
            return false;
        }

        ImmutableArray<TimeTerm> result = TimeCalculus.Combine(parts.SelectMany(p => p.Original));
        var steps = new List<SolutionStep>
        {
            context.GivenStep(1),
            context.ElementsStep(2),
            context.EquationInSStep(3),
            context.TransformStep(4, transform),
        };
        if (!fractions.IsEmpty)
        {
            steps.Add(context.FractionsStep(steps.Count + 1, transform, fractions));
            steps.Add(context.InverseStep(steps.Count + 1, parts));
        }

        steps.Add(context.ResultStep(steps.Count + 1, result));
        (SolutionStep check, List<string> verified, List<string> warnings) = context.CheckStep(steps.Count + 1, result, transform);
        steps.Add(check);
        MathNode final = MathNode.EquationOf(context.UnknownOfTime(), TimeDisplay.Folded(result) ?? TimeDisplay.Sum(result));
        solution = new OdeSolution(
            new Solution($"Równanie różniczkowe rzędu {ode.Order}", "Metoda transformaty Laplace’a: rozpisanie każdego elementu, ułamki proste, tablica.", steps, final, warnings, verified),
            transform,
            result);
        error = null;
        return true;
    }

    private sealed class Context(LinearOde ode, IReadOnlyList<BigRational> conditions)
    {
        private readonly Dictionary<UnivariatePolynomial, int> _poleIndexes = [];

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
        private UnivariatePolynomial InitialPart(int order) =>
            UnivariatePolynomial.FromCoefficients(Enumerable.Range(0, order).Select(j => conditions[j]));

        private UnivariatePolynomial Characteristic() => UnivariatePolynomial.FromCoefficients(ode.Coefficients.Reverse());

        public RationalFunction Transform()
        {
            RationalFunction right = ode.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
            for (int k = 1; k <= ode.Order; k++)
            {
                right += RationalFunction.FromPolynomial(InitialPart(k).ToPolynomial(Symbol.S)) * ode.Coefficients[k];
            }

            return right / RationalFunction.FromPolynomial(Characteristic().ToPolynomial(Symbol.S));
        }

        public SolutionStep GivenStep(int number)
        {
            var formulas = new List<MathNode> { ode.ToMathNode() };
            for (int k = 0; k < ode.Order; k++)
            {
                formulas.Add(MathNode.EquationOf(Condition(k), MathNode.FromNumber(conditions[k])));
            }

            formulas.Add(MathNode.EquationOf(UnknownOfTime(), new MathNode.Text("?")));
            RichText body = new RichTextBuilder()
                .AddText($"Równanie liniowe rzędu {ode.Order} o stałych współczynnikach i warunki początkowe. Szukamy ")
                .AddMath(UnknownOfTime())
                .AddText(" dla t ≥ 0.")
                .Build();
            return new SolutionStep(number, "Dane", "dane", body, formulas);
        }

        public SolutionStep ElementsStep(int number)
        {
            var formulas = new List<MathNode>();
            var tables = new SortedSet<int>();
            foreach (int order in ode.Left.Concat(ode.Right).Where(t => t.IsUnknown).Select(t => t.Order).Distinct().OrderDescending())
            {
                formulas.Add(UnknownElement(order));
            }

            var seen = new HashSet<(BigRational, int, BigRational, TimeShape, BigRational)>();
            foreach (OdeTerm term in ode.Left.Concat(ode.Right).Where(t => !t.IsUnknown))
            {
                TimeTerm known = Magnitude(term.KnownWithCoefficient!);
                if (seen.Add((known.Coefficient, known.Power, known.Rate, known.Shape, known.Frequency)))
                {
                    formulas.Add(MathNode.EquationOf(L(TimeDisplay.Magnitude(known)), DisplayBuilder.FromRational(known.ToLaplace())));
                    tables.Add(TableNumber(known));
                }
            }

            RichTextBuilder body = new RichTextBuilder()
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
            BigRational magnitude = term.Coefficient.Abs();
            if (magnitude == BigRational.One)
            {
                return grouped && parts.Count > 1 ? new MathNode.Group(inner) : inner;
            }

            return MathNode.ProductOf(new MathNode.Number(magnitude), parts.Count > 1 ? new MathNode.Group(inner) : inner);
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
                bool negative = term.Coefficient.Sign < 0;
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

        public SolutionStep TransformStep(int number, RationalFunction transform)
        {
            var right = new List<MathNode.SumTerm>();
            foreach (TimeTerm term in ode.Forcing)
            {
                right.Add(new MathNode.SumTerm(term.Coefficient.Sign < 0, DisplayBuilder.FromRational(Magnitude(term).ToLaplace())));
            }

            UnivariatePolynomial initial = UnivariatePolynomial.Zero;
            for (int k = 1; k <= ode.Order; k++)
            {
                initial -= UnivariatePolynomial.Zero - (InitialPart(k) * ode.Coefficients[k]);
            }

            right.AddRange(SDisplay.PolynomialTerms(initial, negate: false));
            MathNode rightNode = right.Count switch
            {
                0 => new MathNode.Number(BigRational.Zero),
                1 when !right[0].Negative => right[0].Node,
                _ => MathNode.SumOf(right),
            };
            var formulas = new List<MathNode> { MathNode.EquationOf(XTimes(Characteristic()), rightNode) };
            BigRational multiplier = Multiplier(Characteristic());
            if (multiplier != BigRational.One)
            {
                // As on paper: „mnożę obie strony przez 2”, so that the bracket has whole coefficients.
                var scaled = new List<MathNode.SumTerm>();
                foreach (TimeTerm term in ode.Forcing)
                {
                    scaled.Add(new MathNode.SumTerm(term.Coefficient.Sign < 0, DisplayBuilder.FromRational(Magnitude(term).ToLaplace() * multiplier)));
                }

                scaled.AddRange(SDisplay.PolynomialTerms(initial * multiplier, negate: false));
                MathNode scaledRight = scaled.Count switch
                {
                    0 => new MathNode.Number(BigRational.Zero),
                    1 when !scaled[0].Negative => scaled[0].Node,
                    _ => MathNode.SumOf(scaled),
                };
                formulas.Add(MathNode.EquationOf(XTimes(Characteristic() * multiplier), scaledRight));
            }

            MathNode single = DisplayBuilder.FromRational(transform);
            MathNode factored = SDisplay.Factored(transform);
            formulas.Add(TextFormatter.Format(single) == TextFormatter.Format(factored)
                ? MathNode.EquationOf(X, single)
                : MathNode.EquationOf(X, single, factored));
            RichText body = new RichTextBuilder()
                .AddText("Wyrazy z ").AddMath(X).AddText(" zostawiamy po lewej stronie i wyłączamy ").AddMath(X)
                .AddText(" przed nawias, resztę przenosimy na prawą stronę.")
                .AddText(multiplier == BigRational.One ? "" : $" Mnożymy obie strony przez {multiplier}, żeby pozbyć się ułamków w nawiasie.")
                .AddText(" Dzielimy przez nawias i sprowadzamy do jednego ułamka.")
                .Build();
            return new SolutionStep(number, $"Wyznaczamy {ode.TransformName}(s)", "algebra", body, formulas);
        }

        public SolutionStep FractionsStep(int number, RationalFunction transform, ImmutableArray<PartialFractionTerm> fractions)
        {
            var formulas = new List<MathNode>();
            var body = new RichTextBuilder();
            bool onePole = fractions.Length > 1 && fractions.All(t => t.Base.Degree == 1 && t.Base == fractions[0].Base);
            if (onePole)
            {
                // The numerator rewritten in powers of (s − p): (2s + 12)/(s + 2)² = (2(s + 2) + 8)/(s + 2)².
                BigRational pole = Pole(fractions[0].Base);
                int highest = fractions.Max(t => t.Power);
                UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transform.Denominator, Symbol.S);
                UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transform.Numerator, Symbol.S) * denominator.LeadingCoefficient.Inverse();
                var rewritten = new List<MathNode.SumTerm>();
                for (int k = numerator.Degree; k >= 0; k--)
                {
                    BigRational coefficient = Taylor(numerator, pole, k);
                    if (!coefficient.IsZero)
                    {
                        MathNode node = k == 0 ? new MathNode.Number(coefficient.Abs()) : CoefficientTimes(coefficient.Abs(), SDisplay.LinearPower(pole, k));
                        rewritten.Add(new MathNode.SumTerm(coefficient.Sign < 0, node));
                    }
                }

                formulas.Add(MathNode.EquationOf(X, new MathNode.Fraction(MathNode.SumOf(rewritten), SDisplay.LinearPower(pole, highest)), FractionsNode(fractions)));
                body.AddText("Mianownik ma jeden biegun, więc licznik zapisujemy przez ")
                    .AddMath(SDisplay.Linear(pole))
                    .AddText(" i dzielimy wyraz po wyrazie.");
            }
            else if (fractions.Length == 1)
            {
                if (fractions[0].Base.Degree == 1)
                {
                    formulas.Add(MathNode.EquationOf(X, FractionsNode(fractions)));
                    body.AddText("To jest już pozycja tablicy.");
                }
            }
            else
            {
                formulas.Add(MathNode.EquationOf(X, FractionsNode(fractions)));
                body.AddText("Rozkładamy na ułamki proste.");
                bool simple = false;
                bool multiple = false;
                foreach (PartialFractionTerm term in fractions.Where(t => t.Base.Degree == 1))
                {
                    int multiplicity = Multiplicity(fractions, term.Base);
                    multiple |= multiplicity > 1;
                    if (multiplicity == 1)
                    {
                        simple = true;
                        BigRational pole = Pole(term.Base);
                        MathNode covered = new MathNode.Evaluated(
                            MathNode.ProductOf(Grouped(SDisplay.Linear(pole)), X),
                            MathNode.FromNumber(pole),
                            SDisplay.S);
                        formulas.Add(MathNode.EquationOf(Coefficient(term), covered, MathNode.FromNumber(LinearCoefficient(term))));
                    }
                }

                if (simple)
                {
                    body.AddText(" Współczynnik przy biegunie pojedynczym: mnożymy przez jego czynnik (skraca się w mianowniku) i podstawiamy biegun.");
                }

                if (multiple)
                {
                    body.AddText(" Przy biegunie wielokrotnym współczynniki wynikają z porównania liczników.");
                }
            }

            if (fractions.Any(t => t.Base.Degree == 2))
            {
                foreach (PartialFractionTerm term in fractions.Where(t => t.Base.Degree == 2))
                {
                    formulas.Add(CompletedSquare(term));
                }

                body.AddText((body.Build().Segments.IsEmpty ? "" : " ") + "Trójmian bez pierwiastków rzeczywistych dopełniamy do kwadratu, a licznik dzielimy na część z (s − σ) i stałą, żeby pasowały pozycje tablicy.");
            }

            return new SolutionStep(number, $"{ode.TransformName}(s) jako suma prostych części", "ulamki", body.Build(), formulas);
        }

        public SolutionStep InverseStep(int number, IReadOnlyList<(PartialFractionTerm Term, IReadOnlyList<TimeTerm> Original)> parts)
        {
            var formulas = new List<MathNode>();
            var tables = new SortedSet<int>();
            foreach ((PartialFractionTerm term, IReadOnlyList<TimeTerm> original) in parts)
            {
                if (term.Base.Degree == 1)
                {
                    formulas.Add(MathNode.EquationOf(LInverse(SingleFraction(term)), TimeDisplay.Sum(original)));
                    tables.Add(TableNumber(new TimeTerm(BigRational.One, term.Power - 1, Pole(term.Base))));
                    continue;
                }

                (BigRational sigma, BigRational omega, BigRational cosine, BigRational sine) = Square(term);
                MathNode square = SquareDenominator(sigma, omega);
                if (!cosine.IsZero)
                {
                    MathNode fraction = new MathNode.Fraction(SDisplay.Linear(sigma), square);
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(cosine, fraction)), TimeDisplay.Sum([new TimeTerm(cosine, 0, sigma, TimeShape.Cosine, omega)])));
                    tables.Add(sigma.IsZero ? 8 : 10);
                }

                if (!sine.IsZero)
                {
                    MathNode fraction = new MathNode.Fraction(MathNode.FromNumber(omega), square);
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(sine, fraction)), TimeDisplay.Sum([new TimeTerm(sine, 0, sigma, TimeShape.Sine, omega)])));
                    tables.Add(sigma.IsZero ? 7 : 9);
                }
            }

            string list = string.Join(", ", tables.Select(t => "T" + t.ToString(CultureInfo.InvariantCulture)));
            bool shifted = tables.Any(t => t is 9 or 10);
            RichText body = new RichTextBuilder()
                .AddText("Każdą część odwracamy z tablicy (" + list + ")" + (shifted ? "; przy (s − σ) działa przesunięcie w s, W2: ℒ⁻¹[F(s − σ)] = e^(σt)·f(t)." : "."))
                .Build();
            return new SolutionStep(number, "Transformata odwrotna każdej części", "tablica", body, formulas);
        }

        public SolutionStep ResultStep(int number, ImmutableArray<TimeTerm> result)
        {
            MathNode expanded = TimeDisplay.Sum(result);
            MathNode? folded = TimeDisplay.Folded(result);
            MathNode formula = folded is null
                ? MathNode.EquationOf(UnknownOfTime(), new MathNode.Boxed(expanded))
                : MathNode.EquationOf(UnknownOfTime(), expanded, new MathNode.Boxed(folded));
            RichText body = new RichTextBuilder()
                .AddText("Dodajemy części" + (folded is null ? "" : " i wyłączamy wspólny czynnik") + ". Wynik dla t ≥ 0:")
                .Build();
            return new SolutionStep(number, "Wynik", "wynik", body, [formula]);
        }

        public (SolutionStep Step, List<string> Verified, List<string> Warnings) CheckStep(int number, ImmutableArray<TimeTerm> result, RationalFunction transform)
        {
            var formulas = new List<MathNode>();
            var warnings = new List<string>();
            var verified = new List<string>();
            bool conditionsAgree = true;
            for (int k = 0; k < ode.Order; k++)
            {
                ImmutableArray<TimeTerm> derivative = TimeCalculus.Derivative(result, k);
                BigRational value = TimeCalculus.ValueAtZero(derivative);
                conditionsAgree &= value == conditions[k];
                if (k > 0)
                {
                    formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Derivative(ode.UnknownSymbol, k), Time), TimeDisplay.Sum(derivative)));
                }

                List<MathNode.SumTerm> atZero = [.. derivative.Where(t => t.Power == 0 && t.Shape != TimeShape.Sine)
                    .Select(t => new MathNode.SumTerm(t.Coefficient.Sign < 0, new MathNode.Number(t.Coefficient.Abs())))];
                var sides = new List<MathNode> { Condition(k) };
                if (atZero.Count > 1)
                {
                    sides.Add(MathNode.SumOf(atZero));
                }

                sides.Add(MathNode.FromNumber(value));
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

            var residual = new List<TimeTerm>();
            for (int k = 0; k <= ode.Order; k++)
            {
                residual.AddRange(TimeCalculus.Derivative(result, k).Select(t => new TimeTerm(t.Coefficient * ode.Coefficients[k], t.Power, t.Rate, t.Shape, t.Frequency)));
            }

            residual.AddRange(ode.Forcing.Select(t => new TimeTerm(-t.Coefficient, t.Power, t.Rate, t.Shape, t.Frequency)));
            bool equationHolds = TimeCalculus.Combine(residual).IsEmpty;
            if (equationHolds)
            {
                verified.Add("podstawienie do równania");
            }
            else
            {
                warnings.Add("Wynik po podstawieniu nie spełnia równania: to błąd programu, zgłoś go.");
            }

            bool transformAgrees = RationalFunction.IsEquivalent(new TimeFunction(result).ToLaplace(), transform);
            if (transformAgrees)
            {
                verified.Add($"ℒ{{{ode.Unknown}(t)}} = {ode.TransformName}(s)");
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

        private MathNode XTimes(UnivariatePolynomial polynomial)
        {
            MathNode node = SDisplay.Polynomial(polynomial);
            return MathNode.ProductOf(X, node is MathNode.Sum ? new MathNode.Group(node) : node);
        }

        // The least common multiple of the denominators of the coefficients (1 when they are whole).
        private static BigRational Multiplier(UnivariatePolynomial polynomial)
        {
            System.Numerics.BigInteger lcm = System.Numerics.BigInteger.One;
            foreach (BigRational c in polynomial.Coefficients)
            {
                lcm = lcm / System.Numerics.BigInteger.GreatestCommonDivisor(lcm, c.Denominator) * c.Denominator;
            }

            return new BigRational(lcm);
        }

        private MathNode Coefficient(PartialFractionTerm term)
        {
            if (!_poleIndexes.TryGetValue(term.Base, out int index))
            {
                index = _poleIndexes.Count + 1;
                _poleIndexes[term.Base] = index;
            }

            return new MathNode.Symbol("A", index.ToString(CultureInfo.InvariantCulture));
        }

        private static MathNode Scaled(BigRational coefficient, MathNode fraction)
        {
            if (coefficient.Abs() == BigRational.One)
            {
                return coefficient.Sign < 0 ? MathNode.Negate(fraction) : fraction;
            }

            MathNode product = MathNode.ProductOf(new MathNode.Number(coefficient.Abs()), fraction);
            return coefficient.Sign < 0 ? MathNode.Negate(product) : product;
        }

        private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

        private static MathNode CoefficientTimes(BigRational magnitude, MathNode node) =>
            magnitude == BigRational.One ? node : MathNode.ProductOf(new MathNode.Number(magnitude), Grouped(node));

        private static TimeTerm Magnitude(TimeTerm term) => new(term.Coefficient.Abs(), term.Power, term.Rate, term.Shape, term.Frequency);

        private static BigRational Pole(UnivariatePolynomial linear) => -linear.Coefficients[1] / linear.Coefficients[0];

        private static int Multiplicity(ImmutableArray<PartialFractionTerm> fractions, UnivariatePolynomial factor) =>
            fractions.Where(t => t.Base == factor).Max(t => t.Power);

        // The k-th coefficient of the polynomial in powers of (s − p).
        private static BigRational Taylor(UnivariatePolynomial polynomial, BigRational pole, int k)
        {
            UnivariatePolynomial derivative = polynomial;
            BigRational factorial = BigRational.One;
            for (int i = 1; i <= k; i++)
            {
                derivative = derivative.Derivative();
                factorial *= i;
            }

            return derivative.Evaluate(pole) / factorial;
        }

        private static BigRational LinearCoefficient(PartialFractionTerm term) =>
            term.Numerator.LeadingCoefficient / term.Base.Coefficients[0].Pow(term.Power);

        // A/(s − p)ᵏ as one fraction with the sign in front.
        private static MathNode SingleFraction(PartialFractionTerm term)
        {
            BigRational a = LinearCoefficient(term);
            MathNode fraction = LinearFraction(a.Abs(), Pole(term.Base), term.Power);
            return a.Sign < 0 ? MathNode.Negate(fraction) : fraction;
        }

        // A/(s − p)ᵏ for A > 0; a fractional A stands before the fraction: (7/2)·1/(s + 1/3).
        private static MathNode LinearFraction(BigRational a, BigRational pole, int power)
        {
            MathNode bottom = SDisplay.LinearPower(pole, power);
            return a.IsInteger
                ? new MathNode.Fraction(new MathNode.Number(a), bottom)
                : MathNode.ProductOf(new MathNode.Number(a), new MathNode.Fraction(new MathNode.Number(BigRational.One), bottom));
        }

        private static MathNode FractionsNode(ImmutableArray<PartialFractionTerm> fractions)
        {
            var parts = new List<MathNode.SumTerm>();
            foreach (PartialFractionTerm term in fractions)
            {
                if (term.Base.Degree == 1)
                {
                    BigRational a = LinearCoefficient(term);
                    parts.Add(new MathNode.SumTerm(a.Sign < 0, LinearFraction(a.Abs(), Pole(term.Base), term.Power)));
                }
                else
                {
                    BigRational lead = term.Base.Coefficients[0];
                    UnivariatePolynomial numerator = term.Numerator * lead.Inverse();
                    UnivariatePolynomial denominator = term.Base * lead.Inverse();
                    bool negative = numerator.Coefficients.All(c => c.Sign <= 0);
                    MathNode top = SDisplay.Polynomial(negative ? numerator * new BigRational(-1) : numerator);
                    MathNode bottom = SDisplay.Polynomial(denominator);
                    MathNode power = term.Power == 1 ? bottom : new MathNode.Power(new MathNode.Group(bottom), new MathNode.Number(term.Power));
                    parts.Add(new MathNode.SumTerm(negative, new MathNode.Fraction(top, power)));
                }
            }

            return parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts);
        }

        // (n₁s + n₀)/(s² + bs + c): σ, ω and the coefficients of the cosine and sine parts (from the table inversion).
        private static (BigRational Sigma, BigRational Omega, BigRational Cosine, BigRational Sine) Square(PartialFractionTerm term)
        {
            IReadOnlyList<TimeTerm> original = InverseLaplace.Invert(term);
            BigRational lead = term.Base.Coefficients[0];
            BigRational sigma = -(term.Base.Coefficients[1] / lead / 2);
            BigRational omega = original[0].Frequency;
            BigRational cosine = original.Where(t => t.Shape == TimeShape.Cosine).Select(t => t.Coefficient).FirstOrDefault();
            BigRational sine = original.Where(t => t.Shape == TimeShape.Sine).Select(t => t.Coefficient).FirstOrDefault();
            return (sigma, omega, cosine, sine);
        }

        private static MathNode SquareDenominator(BigRational sigma, BigRational omega)
        {
            MathNode square = sigma.IsZero ? SDisplay.PowerOfS(2) : new MathNode.Power(new MathNode.Group(SDisplay.Linear(sigma)), new MathNode.Number(2));
            MathNode omegaSquared = new MathNode.Power(new MathNode.Number(omega), new MathNode.Number(2));
            return MathNode.SumOf(MathNode.Plus(square), MathNode.Plus(omegaSquared));
        }

        // (s + 4)/(s² + 4s + 13) = (s + 2)/((s + 2)² + 3²) + ⅔ · 3/((s + 2)² + 3²).
        private static MathNode CompletedSquare(PartialFractionTerm term)
        {
            BigRational lead = term.Base.Coefficients[0];
            (BigRational sigma, BigRational omega, BigRational cosine, BigRational sine) = Square(term);
            MathNode square = SquareDenominator(sigma, omega);
            UnivariatePolynomial numerator = term.Numerator * lead.Inverse();
            bool negative = numerator.Coefficients.All(c => c.Sign <= 0);
            MathNode original = new MathNode.Fraction(SDisplay.Polynomial(negative ? numerator * new BigRational(-1) : numerator), SDisplay.Polynomial(term.Base * lead.Inverse()));
            var parts = new List<MathNode.SumTerm>();
            if (!cosine.IsZero)
            {
                parts.Add(new MathNode.SumTerm(cosine.Sign < 0, CoefficientTimes(cosine.Abs(), new MathNode.Fraction(SDisplay.Linear(sigma), square))));
            }

            if (!sine.IsZero)
            {
                parts.Add(new MathNode.SumTerm(sine.Sign < 0, CoefficientTimes(sine.Abs(), new MathNode.Fraction(MathNode.FromNumber(omega), square))));
            }

            MathNode left = negative ? MathNode.Negate(original) : original;
            return MathNode.EquationOf(left, parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts));
        }

        private static int TableNumber(TimeTerm term) => (term.Shape, term.Power, term.Rate.IsZero) switch
        {
            (TimeShape.Plain, 0, true) => 2,
            (TimeShape.Plain, 1, true) => 3,
            (TimeShape.Plain, _, true) => 4,
            (TimeShape.Plain, 0, false) => 5,
            (TimeShape.Plain, _, false) => 6,
            (TimeShape.Sine, _, true) => 7,
            (TimeShape.Cosine, _, true) => 8,
            (TimeShape.Sine, _, false) => 9,
            _ => 10,
        };
    }
}
