using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// The inverse transform when the denominator does not factor exactly (LTR-018, docs/MATH.md §12.8 point 6), e.g. 1/(s³ + s + 1):
/// the poles found numerically by <see cref="RootFinder"/>, the residues of F(s)e^(st) from Taylor series around each pole, every
/// value written with 4 significant digits and marked „wartości przybliżone (4 cyfry znaczące)”. The result is checked numerically
/// instead of exactly: by a simulation of the impulse response, by its transform at points of s and by the value theorems.
/// </summary>
public static class ApproximateInverse
{
    /// <summary>The marker written in every step with approximate values.</summary>
    public const string Marker = "Wartości przybliżone (4 cyfry znaczące).";

    private const double SimulationTolerance = 1e-6;
    private const double PointTolerance = 1e-9;

    // A simulation step longer than this part of the fastest time scale is not trusted (a stiff system).
    private const double TrustedStep = 0.05;

    private static readonly MathNode S = new MathNode.Symbol("s");
    private static readonly MathNode T = new MathNode.Symbol("t");

    /// <summary>f(t) with numeric poles; false with a Polish message when F has parameters or its denominator factors exactly.</summary>
    public static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out ApproximateOriginal? original, [NotNullWhen(false)] out string? message) =>
        TrySolve(function, out _, out original, out message);

    /// <summary>The solution in the style of the classes with approximate values; false with a Polish message when the method cannot be used or a check fails.</summary>
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(function);
        solution = null;
        if (!TrySolve(function, out PreparedInverse? prepared, out ApproximateOriginal? original, out message))
        {
            return false;
        }

        MathNode f = Name("f", T);
        MathNode result = original.ToMathNode();
        var steps = new List<SolutionStep>
        {
            SolutionBlocks.Data(1, "Szukamy oryginału: f(t) = ? Mianownik nie rozkłada się dokładnie, więc bieguny i współczynniki policzymy numerycznie. " + Marker,
                MathNode.EquationOf(Name("F", S), DisplayBuilder.FromRational(function))),
        };

        // The factored denominator says nothing new when it is one factor written as it was.
        bool unchanged = prepared.Denominator.Factors is [{ Power: 1 }];
        foreach (SolutionStep step in prepared.Steps.Skip(1).Where(step => !(unchanged && step.RuleId == "laplace.inverse.denominator")))
        {
            steps.Add(Renumber(step, steps.Count + 1));
        }

        UnivariatePolynomial denominator = prepared.Denominator.Expand();
        UnivariatePolynomial derivative = denominator.Derivative();
        double scale = original.Scale(1);
        steps.Add(PolesStep(steps.Count + 1, prepared, original));
        foreach (ApproximatePole pole in original.Poles)
        {
            steps.Add(PoleStep(steps.Count + 1, pole, prepared.Numerator, derivative, scale));
        }

        string constant = prepared.Constant == BigRational.One ? string.Empty : $" i mnożymy przez stałą {UnicodeFormatter.Format(MathNode.FromNumber(prepared.Constant))} sprzed ℒ⁻¹";
        steps.Add(Step(steps.Count + 1, "Suma residuów", "laplace.approximate.sum",
            "Dodajemy residua (para sprzężona daje razem 2·Re)" + constant + (prepared.Impulses.IsZero ? "." : "; dopisujemy impulsy z części całkowitej.") + " " + Marker,
            MathNode.EquationOf(f, result)));
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "blocks.result", Text("Wynik przybliżony. " + Marker), [MathNode.EquationOf(f, result)], kind: StepKind.Result));
        steps.Add(SolutionBlocks.Notes(steps.Count + 1, Notes(original, prepared)));

        List<string> verifiedBy = [];
        bool agrees = true;
        if (SimulationCheck(steps.Count + 1, prepared, denominator, original) is { } simulation)
        {
            steps.Add(simulation.Step);
            agrees &= simulation.Agrees;
            verifiedBy.Add("symulacja numeryczna");
        }

        (SolutionStep pointStep, bool pointsAgree) = PointCheck(steps.Count + 1, function, prepared, original);
        steps.Add(pointStep);
        agrees &= pointsAgree;
        verifiedBy.Add("transformata wyniku w punktach");
        double atZero = Clean(original.Evaluate(0), original.Scale(prepared.Constant.ToDouble()));
        ValueTheoremResult initial = ValueTheorems.Initial(function);
        if (initial.Applicable == true && initial.Value is { } start && prepared.Impulses.IsZero)
        {
            BigRational expected = Constant(start);
            bool initialAgrees = Close(atZero, expected.ToDouble());
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "wartość początkowa", SolutionBlocks.InitialValueTheorem, initialAgrees,
                $"Z wyniku f(0⁺) = {ApproximateDisplay.Text(atZero)}; lim sF(s) dla s → ∞ = {UnicodeFormatter.Format(MathNode.FromNumber(expected))}. {Marker}"));
            agrees &= initialAgrees;
            verifiedBy.Add("twierdzenie o wartości początkowej");
        }

        ValueTheoremResult final = ValueTheorems.Final(function);
        if (final.Applicable == true && final.Value is { } end)
        {
            // All other poles decay; only a simple pole at 0 leaves a constant.
            double atInfinity = prepared.Constant.ToDouble() * original.Poles.Where(pole => pole.Value == Complex.Zero).Sum(pole => pole.Coefficients[0].Real);
            BigRational expected = Constant(end);
            bool finalAgrees = Close(atInfinity, expected.ToDouble());
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "wartość końcowa", SolutionBlocks.FinalValueTheorem, finalAgrees,
                $"Z wyniku f(∞) = {ApproximateDisplay.Text(Clean(atInfinity, original.Scale(prepared.Constant.ToDouble())))} (składniki z biegunami w lewej półpłaszczyźnie zanikają); lim sF(s) dla s → 0 = {UnicodeFormatter.Format(MathNode.FromNumber(expected))}. {Marker}"));
            agrees &= finalAgrees;
            verifiedBy.Add("twierdzenie o wartości końcowej");
        }

        if (!agrees)
        {
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            return false;
        }

        solution = new Solution("Transformata odwrotna", "metoda residuów, wartości przybliżone", steps, MathNode.EquationOf(f, result),
            warnings: ["Wynik przybliżony: mianownik nie rozkłada się dokładnie, więc bieguny i współczynniki policzono numerycznie (4 cyfry znaczące)."],
            verifiedBy: verifiedBy);
        return true;
    }

    /// <summary>
    /// The coefficients c₀ … cₙ₋₁ of Res[N(s)/D(s)·e^(st)] = Σ cₘtᵐe^(pt) at a pole p of multiplicity n: with D(s) = (s − p)ⁿQ(s) and
    /// N/Q = Σ gⱼ(s − p)ʲ, cₘ = gₙ₋₁₋ₘ/m!. The Taylor coefficients of N and D come from repeated division by (s − p).
    /// </summary>
    internal static ImmutableArray<Complex> Coefficients(UnivariatePolynomial numerator, UnivariatePolynomial denominator, Complex pole, int multiplicity)
    {
        Complex[] top = Taylor(numerator, pole, multiplicity);
        Complex[] bottom = Taylor(denominator, pole, 2 * multiplicity);
        Complex[] q = bottom[multiplicity..];
        var g = new Complex[multiplicity];
        for (int j = 0; j < multiplicity; j++)
        {
            Complex sum = top[j];
            for (int i = 1; i <= j; i++)
            {
                sum -= q[i] * g[j - i];
            }

            g[j] = sum / q[0];
        }

        var coefficients = new Complex[multiplicity];
        double factorial = 1;
        for (int m = 0; m < multiplicity; m++)
        {
            factorial *= Math.Max(1, m);
            coefficients[m] = g[multiplicity - 1 - m] / factorial;
        }

        return [.. coefficients];
    }

    private static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out PreparedInverse? prepared, [NotNullWhen(true)] out ApproximateOriginal? original, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(function);
        original = null;
        if (!InversePreparation.TryPrepare(function, out prepared, out message))
        {
            return false;
        }

        if (prepared.Numerator.IsZero || prepared.Denominator.IsExact)
        {
            message = "Mianownik rozkłada się dokładnie na czynniki, więc oryginał liczymy dokładnie metodą residuów, bez wartości przybliżonych.";
            prepared = null;
            return false;
        }

        UnivariatePolynomial denominator = prepared.Denominator.Expand();
        List<ApproximatePole> poles = [];
        foreach (ExactFactor factor in prepared.Denominator.Factors)
        {
            IEnumerable<(Complex Value, ExactComplex? Exact)> roots = factor.IsExact
                ? factor.Roots.OrderByDescending(root => root.Imaginary.Sign).Select(root => (root.ToApproximate(), (ExactComplex?)root))
                : Ordered(factor.ApproximateRoots).Select(root => (root, (ExactComplex?)null));
            foreach ((Complex value, ExactComplex? exact) in roots)
            {
                ImmutableArray<Complex> coefficients = Coefficients(prepared.Numerator, denominator, value, factor.Power);
                if (coefficients.Any(c => !double.IsFinite(c.Real) || !double.IsFinite(c.Imaginary)))
                {
                    message = "Residuów nie udało się policzyć numerycznie (bieguny leżą za blisko siebie albo współczynniki są za duże). Uprość funkcję albo zmień współczynniki.";
                    prepared = null;
                    return false;
                }

                poles.Add(new ApproximatePole(poles.Count + 1, value, factor.Power, coefficients, exact));
            }
        }

        original = new ApproximateOriginal(prepared.Impulses, prepared.Constant, [.. poles]);
        return true;
    }

    // The real roots descending, then the complex pairs, each with the upper member first (docs/MATH.md §12.7).
    private static IEnumerable<Complex> Ordered(ImmutableArray<Complex> roots)
    {
        foreach (Complex root in roots.Where(root => root.Imaginary == 0).OrderByDescending(root => root.Real))
        {
            yield return root;
        }

        foreach (Complex root in roots.Where(root => root.Imaginary > 0).OrderByDescending(root => root.Real).ThenBy(root => root.Imaginary))
        {
            yield return root;
            yield return Complex.Conjugate(root);
        }
    }

    // P(p), P′(p), P″(p)/2!, …: each division by (s − p) gives the next Taylor coefficient as its remainder.
    private static Complex[] Taylor(UnivariatePolynomial polynomial, Complex point, int count)
    {
        Complex[] current = [.. polynomial.Coefficients.Select(c => new Complex(c.ToDouble(), 0))];
        var result = new Complex[count];
        for (int k = 0; k < count && current.Length > 0; k++)
        {
            var quotient = new Complex[current.Length - 1];
            Complex value = current[0];
            for (int i = 1; i < current.Length; i++)
            {
                quotient[i - 1] = value;
                value = (value * point) + current[i];
            }

            result[k] = value;
            current = quotient;
        }

        return result;
    }

    private static SolutionStep PolesStep(int number, PreparedInverse prepared, ApproximateOriginal original)
    {
        List<string> factors = [.. prepared.Denominator.Factors.Where(factor => !factor.IsExact).Select(factor => UnicodeFormatter.Format(Poly(factor.Polynomial)))];
        string which = factors.Count == 1
            ? $"Czynnik {factors[0]} nie ma pierwiastków wymiernych i nie rozkłada się na czynniki o współczynnikach wymiernych, więc jego pierwiastki"
            : $"Czynniki {string.Join(", ", factors)} nie mają pierwiastków wymiernych i nie rozkładają się na czynniki o współczynnikach wymiernych, więc ich pierwiastki";
        string list = string.Join("; ", original.Poles.Select(pole => $"s{ApproximateDisplay.Subscript(pole.Index)} = {UnicodeFormatter.Format(ApproximateDisplay.Pole(pole))}, n{ApproximateDisplay.Subscript(pole.Index)} = {pole.Multiplicity}"));
        string text = which + " liczymy numerycznie (metoda Aberth–Ehrlicha, obliczenia w pełnej precyzji). " + Marker + " Bieguny: " + list
            + ". Oryginał to suma residuów funkcji F(s)·e^(st) we wszystkich biegunach"
            + (prepared.Constant == BigRational.One ? "." : $"; stała {UnicodeFormatter.Format(MathNode.FromNumber(prepared.Constant))} stoi przed ℒ⁻¹.");
        MathNode fraction = new MathNode.Fraction(Poly(prepared.Numerator), prepared.Denominator.ToMathNode(Symbol.S));
        MathNode inverse = prepared.Constant == BigRational.One
            ? MathNode.RowOf(new MathNode.Text("ℒ⁻¹"), new MathNode.Group(fraction))
            : MathNode.ProductOf(MathNode.FromNumber(prepared.Constant), new MathNode.Text("ℒ⁻¹"), new MathNode.Group(fraction));
        List<MathNode> formulas =
        [
            MathNode.EquationOf(Name("f", T), inverse),
            MathNode.EquationOf(Name("f", T), MathNode.RowOf(new MathNode.Text("Σₖ Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))), new MathNode.Text(" dla s = sₖ"))),
            .. original.Poles.Select(pole => MathNode.EquationOf(PoleName(pole.Index), ApproximateDisplay.Pole(pole))),
        ];
        return Step(number, "Bieguny (wartości przybliżone)", "laplace.approximate.poles", text, [.. formulas]);
    }

    private static SolutionStep PoleStep(int number, ApproximatePole pole, UnivariatePolynomial numerator, UnivariatePolynomial derivative, double scale)
    {
        string name = $"s{ApproximateDisplay.Subscript(pole.Index)}";
        string value = UnicodeFormatter.Format(ApproximateDisplay.Pole(pole));
        string title = $"Residuum w {name} = {value}";
        MathNode head = MathNode.RowOf(new MathNode.Text("Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))), new MathNode.Text($" dla s = {name}"));
        Complex p = pole.Value;
        MathNode written = Sum(ApproximateOriginal.TermsOf(pole, 1, scale));
        if (p.Imaginary < 0)
        {
            return Step(number, title, "laplace.approximate.conjugate",
                $"Biegun {name} = {value} jest sprzężony z poprzednim, więc jego residuum jest liczbą sprzężoną do poprzedniego i para daje razem 2·Re (policzone wyżej). {Marker}",
                MathNode.EquationOf(head, ComplexResidue(pole)));
        }

        List<MathNode> formulas = [];
        string text;
        string rule;
        if (pole.Multiplicity == 1)
        {
            Complex top = numerator.Evaluate(p);
            Complex bottom = derivative.Evaluate(p);
            MathNode symbolic = MathNode.ProductOf(new MathNode.Fraction(Name("N", PoleName(pole.Index)), MathNode.RowOf(new MathNode.Derivative(new MathNode.Symbol("D"), 1, DerivativeNotation.Prime, "s"), new MathNode.Group(PoleName(pole.Index)))),
                new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(PoleName(pole.Index), T)));
            MathNode substituted = p.Imaginary == 0
                ? Product(new MathNode.Fraction(ApproximateDisplay.Number(top.Real), ApproximateDisplay.Number(bottom.Real)), ApproximateDisplay.Exponential(p.Real))
                : MathNode.ProductOf(new MathNode.Fraction(ApproximateDisplay.Complex(top), ApproximateDisplay.Complex(bottom)), ApproximateDisplay.ComplexExponential(p));
            formulas.Add(MathNode.EquationOf(head, symbolic, substituted, p.Imaginary == 0 ? written : ComplexResidue(pole)));
            rule = "laplace.approximate.residue";
            text = $"Biegun pojedynczy {name} = {value}: Res = N({name})/D′({name})·e^({name}t), gdzie N(s) = {UnicodeFormatter.Format(Poly(numerator))}, a D′(s) = {UnicodeFormatter.Format(Poly(derivative))} to pochodna mianownika. "
                + $"Podstawiamy {name} w pełnej precyzji. {Marker}";
        }
        else
        {
            int order = pole.Multiplicity - 1;
            MathNode before = new MathNode.Fraction(new MathNode.Number(BigRational.One), new MathNode.Text($"{order}!"));
            MathNode inside = MathNode.ProductOf(new MathNode.Power(new MathNode.Group(MathNode.SumOf(MathNode.Plus(S), MathNode.Minus(PoleName(pole.Index)))), new MathNode.Number(pole.Multiplicity)), Name("F", S), Exponential(S));
            MathNode derivativeSign = new MathNode.Text(order == 1 ? "d/ds" : $"d{ApproximateDisplay.Superscript(order)}/ds{ApproximateDisplay.Superscript(order)}");
            formulas.Add(MathNode.EquationOf(head, MathNode.ProductOf(before, new MathNode.Limit(MathNode.RowOf(derivativeSign, new MathNode.Group(inside)), S, PoleName(pole.Index))),
                p.Imaginary == 0 ? written : ComplexResidue(pole)));
            rule = "laplace.approximate.multiple";
            text = $"Biegun {pole.Multiplicity}-krotny {name} = {value}: Res = 1/(n−1)!·lim dⁿ⁻¹/dsⁿ⁻¹[(s − {name})ⁿF(s)e^(st)] z n = {pole.Multiplicity}. "
                + $"Pochodne liczymy numerycznie z szeregów Taylora wokół {name}: (s − {name})ⁿF(s) = Σ gⱼ(s − {name})ʲ i e^(st) = e^({name}t)·Σ tᵐ(s − {name})ᵐ/m!, "
                + $"więc Res = e^({name}t)·Σ gₙ₋₁₋ₘ·tᵐ/m!. {Marker}";
        }

        if (p.Imaginary > 0)
        {
            formulas.Add(MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("2·Re"), new MathNode.Group(ComplexResidue(pole))), written));
            text += $" Para sprzężona daje K·e^({name}t) + K̄·e^({name}̄t) = 2·Re[K·e^({name}t)] = e^(σt)(2·Re K·cos ωt − 2·Im K·sin ωt), czyli postać rzeczywistą (D28).";
        }

        return Step(number, title, rule, text, [.. formulas]);
    }

    // Σ cₘ·tᵐ·e^((σ + jω)t) with the complex coefficients, powers of t descending.
    private static MathNode ComplexResidue(ApproximatePole pole)
    {
        List<MathNode.SumTerm> terms = [];
        for (int m = pole.Coefficients.Length - 1; m >= 0; m--)
        {
            terms.Add(MathNode.Plus(MathNode.ProductOf([new MathNode.Group(ApproximateDisplay.Complex(pole.Coefficients[m])), .. ApproximateDisplay.PowerOfT(m), ApproximateDisplay.ComplexExponential(pole.Value)])));
        }

        return ApproximateDisplay.Sum(terms);
    }

    private static IEnumerable<string> Notes(ApproximateOriginal original, PreparedInverse prepared)
    {
        yield return $"{Marker[..^1]}: tak zapisujemy bieguny i współczynniki; obliczenia i sprawdzenia idą w pełnej precyzji liczb zmiennoprzecinkowych (około 16 cyfr).";
        yield return "Wielomiany stopnia 3 i 4 mają wzory na pierwiastki (Cardana, Ferrariego), ale dają one długie wyrażenia z pierwiastkami trzeciego stopnia; od stopnia 5 takich wzorów w ogólności nie ma (twierdzenie Abela–Ruffiniego). Dlatego bieguny liczymy numerycznie.";
        if (original.Poles.Any(pole => pole.Multiplicity == 1))
        {
            yield return "Dla bieguna pojedynczego Res = N(sₖ)/D′(sₖ)·e^(sₖt) to ten sam wzór co lim (s − sₖ)F(s)e^(st): z D(s) = (s − sₖ)Q(s) wynika D′(sₖ) = Q(sₖ).";
        }

        if (prepared.Constant != BigRational.One)
        {
            yield return "Stałą sprzed ℒ⁻¹ mnożymy dopiero sumę residuów.";
        }
    }

    private static (SolutionStep Step, bool Agrees)? SimulationCheck(int number, PreparedInverse prepared, UnivariatePolynomial denominator, ApproximateOriginal original)
    {
        RationalFunction proper = RationalFunction.FromPolynomial((prepared.Numerator * prepared.Constant).ToPolynomial(Symbol.S)) / RationalFunction.FromPolynomial(denominator.ToPolynomial(Symbol.S));
        StepResponse simulation = StepResponse.Impulse(proper);
        double fastest = original.Poles.Max(pole => pole.Value.Magnitude);
        if (simulation.Message is not null || simulation.Times.Length < 2 || simulation.Step * Math.Max(fastest, 1e-6) > TrustedStep)
        {
            return null;
        }

        double difference = Difference(original, simulation);
        bool agrees = difference < SimulationTolerance;
        string part = prepared.Impulses.IsZero ? "F(s)" : "części właściwej F(s) (bez impulsów)";
        string text = $"Odpowiedź impulsową {part} symulujemy metodą RK4 (krok h = {ApproximateDisplay.Text(simulation.Step)}, do t = {ApproximateDisplay.Text(simulation.Times[^1])}, {simulation.Times.Length} punktów"
            + (simulation.Diverged ? ", przerwana po przekroczeniu 1000" : string.Empty) + $") i porównujemy z wynikiem w tych samych chwilach: największa różnica względna {ApproximateDisplay.Scientific(difference)} < 10⁻⁶. {Marker}";
        return (SolutionBlocks.Check(number, "symulacja numeryczna", "symulacją numeryczną", agrees, text), agrees);
    }

    // max |f(tᵢ) − yᵢ| / max(1, max |yᵢ|): relative to the size of the response, so that a growing one is measured fairly.
    private static double Difference(ApproximateOriginal original, StepResponse simulation)
    {
        double largest = Math.Max(1, simulation.Values.Max(value => Math.Abs(value)));
        double worst = 0;
        for (int i = 0; i < simulation.Times.Length; i++)
        {
            worst = Math.Max(worst, Math.Abs(original.Evaluate(simulation.Times[i]) - simulation.Values[i]));
        }

        return worst / largest;
    }

    private static (SolutionStep Step, bool Agrees) PointCheck(int number, RationalFunction function, PreparedInverse prepared, ApproximateOriginal original)
    {
        UnivariatePolynomial top = UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S);
        UnivariatePolynomial bottom = UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S);
        double right = Math.Max(0, original.Poles.Max(pole => pole.Value.Real));
        double worst = 0;
        List<string> points = [];
        for (int k = 1; k <= 3; k++)
        {
            var s = new Complex(Math.Round(right) + k, 0);
            Complex exact = top.Evaluate(s) / bottom.Evaluate(s);
            Complex fromResult = prepared.WholePart.Evaluate(s) + original.Transform(s);
            worst = Math.Max(worst, (exact - fromResult).Magnitude / Math.Max(1, exact.Magnitude));
            points.Add(ApproximateDisplay.Text(s.Real));
        }

        bool agrees = worst < PointTolerance;
        string text = $"Liczymy ℒ[f(t)] = {(prepared.WholePart.IsZero ? string.Empty : "W(s) + ")}K·Σ cₘ·m!/(s − sₖ)^(m+1) z wyniku w punktach s = {string.Join(", ", points)} i porównujemy z F(s): "
            + $"największa różnica względna {ApproximateDisplay.Scientific(worst)} < 10⁻⁹. {Marker}";
        return (SolutionBlocks.Check(number, "transformata wyniku w punktach", "wartościami F(s)", agrees, text), agrees);
    }

    private static bool Close(double value, double expected) => Math.Abs(value - expected) <= PointTolerance * Math.Max(1, Math.Abs(expected));

    private static double Clean(double value, double scale) => Math.Abs(value) <= 1e-12 * Math.Max(scale, 1e-300) ? 0 : value;

    private static BigRational Constant(RationalFunction value) => value.Evaluate(ImmutableDictionary<Symbol, BigRational>.Empty);

    private static MathNode Sum(IEnumerable<MathNode.SumTerm> terms) => ApproximateDisplay.Sum([.. terms]);

    private static MathNode Product(MathNode first, IEnumerable<MathNode> rest)
    {
        List<MathNode> factors = [first, .. rest];
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    private static MathNode PoleName(int index) => new MathNode.Symbol("s", index.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    private static MathNode Exponential(MathNode s) => new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(s, T));

    private static MathNode Name(string name, MathNode argument) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument));

    private static RichText Text(string text) => new RichTextBuilder().AddText(text).Build();

    private static SolutionStep Renumber(SolutionStep step, int number) =>
        new(number, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict);

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, Text(text), formulas);
}
