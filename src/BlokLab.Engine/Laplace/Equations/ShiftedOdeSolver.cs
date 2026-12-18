using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// An equation with delayed steps <c>c·1(t − τ)</c> or impulses <c>c·δ(t − τ)</c> on the right side (docs/MATH.md W3, T15,
/// T16): the equation is linear, so x(t) = x₀(t) + Σ c·h(t − τ)·1(t − τ), where x₀ solves the equation without them (with
/// the initial values) and h is the response to 1(t) or to δ(t) at zero initial values (ℒ⁻¹[e^(−τs)H(s)] = h(t − τ)·1(t − τ)).
/// An impulse at t = 0 changes x⁽ⁿ⁻¹⁾(0⁺) by c/aₙ instead.
/// </summary>
internal static class ShiftedOdeSolver
{
    private static readonly MathNode Time = new MathNode.Symbol("t");

    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IReadOnlyCollection<int> notGiven, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        solution = null;
        int order = ode.Order;
        RationalFunction lead = ode.Coefficients[^1];
        RationalFunction jump = ode.Shifted.Where(s => s.Impulse && s.Delay.IsZero).Aggregate(RationalFunction.Zero, (sum, s) => sum + s.Coefficient);
        RationalFunction[] start = [.. conditions];
        start[order - 1] += jump / lead;

        LinearOde plain = ode.WithoutShifted();
        if (!OdeSolver.TrySolve(plain, start, notGiven, out OdeSolution? main, out error))
        {
            return false;
        }

        OdeTerm[] unknownSide = [.. ode.Left.Where(t => t.IsUnknown), .. ode.Right.Where(t => t.IsUnknown).Select(t => t.Negated())];
        RationalFunction[] zero = [.. Enumerable.Repeat(RationalFunction.Zero, order)];
        OdeSolution? step = null;
        OdeSolution? impulse = null;
        if (ode.Shifted.Any(s => !s.Impulse))
        {
            var stepOde = new LinearOde(ode.Unknown, unknownSide, [new OdeTerm(RationalFunction.One, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero))], ode.Notation);
            if (!OdeSolver.TrySolve(stepOde, zero, out step, out error))
            {
                return false;
            }
        }

        if (ode.Shifted.Any(s => s.Impulse && !s.Delay.IsZero))
        {
            var impulseOde = new LinearOde(ode.Unknown, unknownSide, [], ode.Notation);
            RationalFunction[] kick = [.. zero];
            kick[order - 1] = lead.Inverse();
            if (!OdeSolver.TrySolve(impulseOde, kick, out impulse, out error))
            {
                return false;
            }
        }

        var parts = new List<ShiftedPart>();
        foreach (IGrouping<BigRational, ShiftedInput> group in ode.Shifted.Where(s => !s.Delay.IsZero).GroupBy(s => s.Delay).OrderBy(g => g.Key))
        {
            IEnumerable<ParamTimeTerm> terms = group.SelectMany(s => (s.Impulse ? impulse! : step!).Result.Select(t => t.WithCoefficient(t.Coefficient * s.Coefficient)));
            ImmutableArray<ParamTimeTerm> combined = TimeCalculus.Combine(terms);
            if (!combined.IsEmpty)
            {
                parts.Add(new ShiftedPart(group.Key, combined));
            }
        }

        bool delayed = ode.Shifted.Any(i => !i.Delay.IsZero);
        string zeroName = ode.Unknown[..1] + "₀(t)";
        var steps = new List<SolutionStep> { GivenStep(ode, main, jump, lead) };
        if (delayed)
        {
            steps.Add(SplitStep(ode, step is not null, impulse is not null, steps.Count + 1));
        }

        steps.Add(PartStep(ode, main, steps.Count + 1, delayed ? "Część bez przesunięć: " + zeroName : "Rozwiązanie z nowym warunkiem w 0⁺", "0", main.Result));
        if (step is not null)
        {
            steps.Add(PartStep(ode, step, steps.Count + 1, "Odpowiedź na skok 1(t) przy zerowych warunkach: h(t)", "h", step.Result));
        }

        if (impulse is not null)
        {
            steps.Add(PartStep(ode, impulse, steps.Count + 1, "Odpowiedź na impuls δ(t) przy zerowych warunkach: g(t)", "g", impulse.Result));
        }

        if (delayed)
        {
            steps.Add(ShiftStep(ode, parts, step is not null, impulse is not null, steps.Count + 1));
        }

        MathNode whole = Whole(main.Result, parts);
        MathNode unknownOfTime = new MathNode.Evaluated(ode.UnknownSymbol, Time);
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "wynik", new RichTextBuilder().AddText("Dodajemy części. Wynik dla t ≥ 0:").Build(), [MathNode.EquationOf(unknownOfTime, new MathNode.Boxed(whole))]));

        OdeSolution[] all = [main, .. new[] { step, impulse }.OfType<OdeSolution>()];
        List<string> warnings = [.. all.SelectMany(s => s.Solution.Warnings).Distinct()];
        bool agree = warnings.Count == 0 && all.All(s => s.Solution.VerifiedBy.Length == 3);
        steps.Add(CheckStep(ode, main, step, impulse, agree, zeroName, steps.Count + 1));
        List<string> verified = agree ? ["warunki początkowe", "podstawienie do równania (przedziałami)", "transformata każdej części"] : [];
        solution = new OdeSolution(
            new Solution($"Równanie różniczkowe rzędu {order}", "Metoda transformaty Laplace’a z przesunięciem w czasie (W3): rozwiązanie bez przesunięć i odpowiedzi przesunięte.", steps, MathNode.EquationOf(unknownOfTime, whole), warnings, verified),
            main.Transform,
            main.Result)
        {
            Shifted = [.. parts],
        };
        error = null;
        return true;
    }

    // The data of the whole task (the equation with 1(t − τ), δ(t − τ)); the rest as for the part without them.
    private static SolutionStep GivenStep(LinearOde ode, OdeSolution main, RationalFunction jump, RationalFunction lead)
    {
        SolutionStep given = main.Solution.Steps[0];
        RichTextBuilder body = new();
        foreach (RichText.Segment segment in given.Body.Segments)
        {
            _ = segment switch
            {
                RichText.MathSegment math => body.AddMath(math.Node, math.Mode),
                RichText.TextSegment text => body.AddText(text.Text),
                RichText.StrongSegment strong => body.AddStrong(strong.Text),
                _ => body,
            };
        }

        if (!jump.IsZero)
        {
            body.AddText(" Impuls w chwili 0 zmienia warunek najwyższej pochodnej: ")
                .AddMath(MathNode.EquationOf(
                    new MathNode.Evaluated(Derivative(ode, ode.Order - 1), new MathNode.OneSided(new MathNode.Number(BigRational.Zero))),
                    MathNode.SumOf(
                        MathNode.Plus(new MathNode.Evaluated(Derivative(ode, ode.Order - 1), new MathNode.OneSided(new MathNode.Number(BigRational.Zero), FromRight: false))),
                        ParamValue.Term(jump / lead, new MathNode.Number(BigRational.One)))))
                .AddText(" (całka z c·δ daje skok c/aₙ).");
        }

        return new SolutionStep(1, given.Title, given.RuleId, body.Build(), [ode.ToMathNode(), .. given.Formulas.Skip(1)]);
    }

    private static MathNode Derivative(LinearOde ode, int order) => order == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, order);

    private static SolutionStep SplitStep(LinearOde ode, bool hasStep, bool hasImpulse, int number)
    {
        var formulas = new List<MathNode>();
        MathNode s = SDisplay.S;
        MathNode p = SDisplay.Polynomial(ParamPolynomial.FromAscending(ode.Coefficients));
        MathNode grouped = p is MathNode.Sum ? new MathNode.Group(p) : p;
        var parts = new List<MathNode.SumTerm> { MathNode.Plus(new MathNode.Evaluated(new MathNode.Symbol(TransformLetter(ode), "0"), s)) };
        foreach (ShiftedInput input in ode.Shifted.Where(i => !i.Delay.IsZero))
        {
            MathNode shiftE = ExactDisplay.Exponential(-input.Delay, s);
            MathNode transform = input.Impulse ? shiftE : new MathNode.Fraction(shiftE, s);
            formulas.Add(MathNode.EquationOf(new MathNode.Function("ℒ", LinearOde.ShiftedNode(input.Delay, input.Impulse), FunctionBrackets.Curly), transform));
            MathNode h = new MathNode.Evaluated(new MathNode.Symbol(input.Impulse ? "G" : "H"), s);
            parts.Add(ParamValue.Term(input.Coefficient, MathNode.ProductOf(shiftE, h)));
        }

        formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(ode.TransformSymbol, s), MathNode.SumOf(parts)));
        if (hasStep)
        {
            formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Symbol("H"), s), new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(s, grouped))));
        }

        if (hasImpulse)
        {
            formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Symbol("G"), s), new MathNode.Fraction(new MathNode.Number(BigRational.One), p)));
        }

        RichText body = new RichTextBuilder()
            .AddText("Równanie jest liniowe, więc wynik to suma: rozwiązanie bez członów przesuniętych (z warunkami początkowymi) i odpowiedzi na każdy człon przesunięty przy zerowych warunkach. Z tablicy: ℒ{1(t − τ)} = e^(−τs)/s (T15), ℒ{δ(t − τ)} = e^(−τs) (T16); czynnik e^(−τs) wyłączamy (W3).")
            .Build();
        return new SolutionStep(number, "Rozdzielamy wymuszenie (liniowość)", "W3", body, formulas);
    }

    // The work of a part (equation in s, X(s), fractions, the table) with X renamed, then its original.
    private static SolutionStep PartStep(LinearOde ode, OdeSolution part, int number, string title, string name, ImmutableArray<ParamTimeTerm> result)
    {
        MathNode transformFrom = new MathNode.Evaluated(ode.TransformSymbol, SDisplay.S);
        MathNode transformTo = name == "0"
            ? new MathNode.Evaluated(new MathNode.Symbol(TransformLetter(ode), "0"), SDisplay.S)
            : new MathNode.Evaluated(new MathNode.Symbol(name == "h" ? "H" : "G"), SDisplay.S);
        MathNode original = name == "0" ? new MathNode.Symbol(ode.Unknown[..1], "0") : new MathNode.Symbol(name);
        MathNode Rename(MathNode node) => MathNodeMap.Map(node, leaf => leaf == transformFrom ? transformTo : null);
        IEnumerable<MathNode> work = part.Solution.Steps.Skip(3).Take(Math.Max(0, part.Solution.Steps.Length - 5)).SelectMany(s => s.Formulas).Select(Rename);
        MathNode value = TimeDisplay.Folded(result) ?? TimeDisplay.Sum(result);
        RichText body = new RichTextBuilder()
            .AddText(name == "0" ? "Liczymy jak w zwykłym zadaniu: wyznaczamy transformatę, rozkładamy na ułamki proste i odwracamy z tablicy." : "Te same kroki dla prawej strony 1(t) albo δ(t) i zerowych warunków początkowych.")
            .Build();
        return new SolutionStep(number, title, "czesc", body, [.. work, MathNode.EquationOf(new MathNode.Evaluated(original, Time), value)]);
    }

    private static SolutionStep ShiftStep(LinearOde ode, List<ShiftedPart> parts, bool hasStep, bool hasImpulse, int number)
    {
        var formulas = new List<MathNode>();
        foreach (ShiftedInput input in ode.Shifted.Where(i => !i.Delay.IsZero))
        {
            MathNode shiftE = ExactDisplay.Exponential(-input.Delay, SDisplay.S);
            string name = input.Impulse ? "g" : "h";
            MathNode transform = ParamValue.Times(ParamValue.Abs(input.Coefficient), MathNode.ProductOf(shiftE, new MathNode.Evaluated(new MathNode.Symbol(name.ToUpperInvariant()), SDisplay.S)));
            MathNode inverse = ParamValue.Times(ParamValue.Abs(input.Coefficient), MathNode.ProductOf(new MathNode.Evaluated(new MathNode.Symbol(name), Shifted(input.Delay)), LinearOde.ShiftedNode(input.Delay, impulse: false)));
            bool negative = ParamValue.IsNegative(input.Coefficient);
            formulas.Add(MathNode.EquationOf(
                new MathNode.Function("ℒ⁻¹", negative ? MathNode.Negate(transform) : transform, FunctionBrackets.Curly),
                negative ? MathNode.Negate(inverse) : inverse));
        }

        foreach (ShiftedPart part in parts)
        {
            formulas.Add(PartNode(part));
        }

        RichText body = new RichTextBuilder()
            .AddText("Twierdzenie o przesunięciu w czasie (W3): ℒ⁻¹[e^(−τs)F(s)] = f(t − τ)·1(t − τ). Część zaczyna działać dopiero od t = τ" + (hasStep && hasImpulse ? "; h i g wzięte z poprzednich kroków." : "."))
            .Build();
        return new SolutionStep(number, "Przesunięcie w czasie", "W3", body, formulas);
    }

    private static SolutionStep CheckStep(LinearOde ode, OdeSolution main, OdeSolution? step, OdeSolution? impulse, bool agree, string zeroName, int number)
    {
        var formulas = new List<MathNode>(main.Solution.Steps[^1].Formulas);
        bool delayed = ode.Shifted.Any(i => !i.Delay.IsZero);
        RichTextBuilder body = new RichTextBuilder()
            .AddText(!agree ? "Sprawdzenie części się nie zgadza. "
                : delayed ? $"Sprawdzamy przedziałami. Dla 0 ≤ t < τ działa tylko {zeroName}: spełnia warunki początkowe i równanie bez członów przesuniętych. "
                : "Dla t > 0 impuls już nie działa: wynik spełnia równanie bez prawej strony i warunek w 0⁺ po skoku. ");
        if (step is not null)
        {
            body.AddText("Funkcja h spełnia równanie z prawą stroną 1 i ma zerowe warunki, więc od t = τ dodaje dokładnie c·1(t − τ), a x i jego pochodne do rzędu n − 1 są ciągłe w t = τ. ");
            formulas.AddRange(step.Solution.Steps[^1].Formulas.Select(f => Renamed(ode, f, "h")));
        }

        if (impulse is not null)
        {
            body.AddText("Funkcja g spełnia równanie bez prawej strony, a jej pochodna rzędu n − 1 zaczyna od 1/aₙ, więc w t = τ ta pochodna x skacze o c/aₙ, czyli całkę z c·δ(t − τ). ");
            formulas.AddRange(impulse.Solution.Steps[^1].Formulas.Select(f => Renamed(ode, f, "g")));
        }

        return new SolutionStep(number, "Sprawdzenie", "sprawdzenie", body.Build(), formulas);
    }

    private static MathNode Renamed(LinearOde ode, MathNode node, string name) =>
        MathNodeMap.Map(node, leaf => leaf == ode.UnknownSymbol ? new MathNode.Symbol(name) : null);

    private static string TransformLetter(LinearOde ode) => ode.TransformName[..1];

    // (t − τ) for a number τ > 0.
    private static MathNode Shifted(BigRational delay) => MathNode.SumOf(MathNode.Plus(Time), MathNode.Minus(new MathNode.Number(delay)));

    // g(t − τ)·1(t − τ): the terms of g written with t − τ in place of t.
    private static MathNode PartNode(ShiftedPart part)
    {
        MathNode argument = new MathNode.Group(Shifted(part.Delay));
        MathNode g = MathNodeMap.Map(
            TimeDisplay.Folded(part.Terms) ?? TimeDisplay.Sum(part.Terms),
            leaf => leaf == Time ? argument : leaf is MathNode.Function { Argument: var inner } f && inner == Time ? f with { Argument = Shifted(part.Delay) } : null);
        return MathNode.ProductOf(g is MathNode.Sum ? new MathNode.Group(g) : g, LinearOde.ShiftedNode(part.Delay, impulse: false));
    }

    private static MathNode Whole(ImmutableArray<ParamTimeTerm> main, List<ShiftedPart> parts)
    {
        var terms = new List<MathNode.SumTerm>();
        if (!main.IsEmpty)
        {
            terms.AddRange(main.Select(TimeDisplay.Term));
        }

        terms.AddRange(parts.Select(p => MathNode.Plus(PartNode(p))));
        return terms switch
        {
            [] => new MathNode.Number(BigRational.Zero),
            [{ Negative: false } single] => single.Node,
            _ => MathNode.SumOf(terms),
        };
    }
}
