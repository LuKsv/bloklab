// Kolekcje niezmienne, atrybuty null; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// An equation with delayed steps <c>c·1(t − τ)</c> or impulses <c>c·δ(t − τ)</c> on the right side (docs/MATH.md W3, T15,
/// T16): the equation is linear, so x(t) = x₀(t) + Σ c·h(t − τ)·1(t − τ), where x₀ solves the equation without them (with
/// the initial values) and h is the response to 1(t) or to δ(t) at zero initial values (ℒ⁻¹[e^(−τs)H(s)] = h(t − τ)·1(t − τ)).
/// An impulse at t = 0 changes x⁽ⁿ⁻¹⁾(0⁺) by c/aₙ instead.
/// </summary>
// Rozwiązanie równania z przesuniętymi skokami i impulsami (liniowość + przesunięcie); klasa statyczna.
internal static class ShiftedOdeSolver
{
    // Symbol t.
    private static readonly MathNode Time = new MathNode.Symbol("t");

    // Rozwiązuje równanie z sygnałami przesuniętymi.
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IReadOnlyCollection<int> notGiven, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        // Na razie brak.
        solution = null;
        // Rząd.
        int order = ode.Order;
        // Współczynnik najwyższej pochodnej.
        RationalFunction lead = ode.Coefficients[^1];
        // Impuls w chwili 0.
        RationalFunction jump = ode.Shifted.Where(s => s.Impulse && s.Delay.IsZero).Aggregate(RationalFunction.Zero, (sum, s) => sum + s.Coefficient);
        // Warunki…
        RationalFunction[] start = [.. conditions];
        // …impuls zmienia najwyższy warunek.
        start[order - 1] += jump / lead;

        // Równanie bez przesuniętych.
        LinearOde plain = ode.WithoutShifted();
        // Rozwiązujemy; nie wyszło…
        if (!OdeSolver.TrySolve(plain, start, notGiven, out OdeSolution? main, out error))
        {
            // …porażka.
            return false;
        }

        // Wyrazy z niewiadomą po lewej.
        OdeTerm[] unknownSide = [.. ode.Left.Where(t => t.IsUnknown), .. ode.Right.Where(t => t.IsUnknown).Select(t => t.Negated())];
        // Zerowe warunki.
        RationalFunction[] zero = [.. Enumerable.Repeat(RationalFunction.Zero, order)];
        // Odpowiedź na skok.
        OdeSolution? step = null;
        // Odpowiedź na impuls.
        OdeSolution? impulse = null;
        // Są skoki…
        if (ode.Shifted.Any(s => !s.Impulse))
        {
            // …równanie z prawą stroną 1…
            var stepOde = new LinearOde(ode.Unknown, unknownSide, [new OdeTerm(RationalFunction.One, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero))], ode.Notation);
            // …rozwiązanie; nie wyszło…
            if (!OdeSolver.TrySolve(stepOde, zero, out step, out error))
            {
                // …porażka.
                return false;
            }
        }

        // Są impulsy przesunięte…
        if (ode.Shifted.Any(s => s.Impulse && !s.Delay.IsZero))
        {
            // …równanie bez prawej strony…
            var impulseOde = new LinearOde(ode.Unknown, unknownSide, [], ode.Notation);
            // …warunki…
            RationalFunction[] kick = [.. zero];
            // …skok najwyższej pochodnej…
            kick[order - 1] = lead.Inverse();
            // …rozwiązanie; nie wyszło…
            if (!OdeSolver.TrySolve(impulseOde, kick, out impulse, out error))
            {
                // …porażka.
                return false;
            }
        }

        // Części przesunięte.
        var parts = new List<ShiftedPart>();
        // Dla każdego opóźnienia…
        foreach (IGrouping<BigRational, ShiftedInput> group in ode.Shifted.Where(s => !s.Delay.IsZero).GroupBy(s => s.Delay).OrderBy(g => g.Key))
        {
            // …wyrazy razy współczynniki…
            IEnumerable<ParamTimeTerm> terms = group.SelectMany(s => (s.Impulse ? impulse! : step!).Result.Select(t => t.WithCoefficient(t.Coefficient * s.Coefficient)));
            // …suma…
            ImmutableArray<ParamTimeTerm> combined = TimeCalculus.Combine(terms);
            // …niezerowa…
            if (!combined.IsEmpty)
            {
                // …dodajemy.
                parts.Add(new ShiftedPart(group.Key, combined));
            }
        }

        // Czy są opóźnienia.
        bool delayed = ode.Shifted.Any(i => !i.Delay.IsZero);
        // Nazwa x₀(t).
        string zeroName = ode.Unknown[..1] + "₀(t)";
        // Krok 1: dane.
        var steps = new List<SolutionStep> { GivenStep(ode, main, jump, lead) };
        // Opóźnienia…
        if (delayed)
        {
            // …rozdzielenie.
            steps.Add(SplitStep(ode, step is not null, impulse is not null, steps.Count + 1));
        }

        // Część główna.
        steps.Add(PartStep(ode, main, steps.Count + 1, delayed ? "Część bez przesunięć: " + zeroName : "Rozwiązanie z nowym warunkiem w 0⁺", "0", main.Result));
        // Skok…
        if (step is not null)
        {
            // …jego część.
            steps.Add(PartStep(ode, step, steps.Count + 1, "Odpowiedź na skok 1(t) przy zerowych warunkach: h(t)", "h", step.Result));
        }

        // Impuls…
        if (impulse is not null)
        {
            // …jego część.
            steps.Add(PartStep(ode, impulse, steps.Count + 1, "Odpowiedź na impuls δ(t) przy zerowych warunkach: g(t)", "g", impulse.Result));
        }

        // Opóźnienia…
        if (delayed)
        {
            // …przesunięcie.
            steps.Add(ShiftStep(ode, parts, step is not null, impulse is not null, steps.Count + 1));
        }

        // Cały wynik.
        MathNode whole = Whole(main.Result, parts);
        // x(t).
        MathNode unknownOfTime = new MathNode.Evaluated(ode.UnknownSymbol, Time);
        // Krok wyniku.
        steps.Add(new SolutionStep(
            steps.Count + 1,
            "Wynik",
            "wynik",
            new RichTextBuilder().AddText(parts.Count > 0 ? "Dodajemy części. Wynik dla t ≥ 0, a pod nim ten sam wynik przedziałami (1(t − τ) jest zerem przed τ i jedynką od τ):" : "Dodajemy części. Wynik dla t ≥ 0:").Build(),
            [MathNode.EquationOf(unknownOfTime, new MathNode.Boxed(whole)), .. Intervals(unknownOfTime, main.Result, parts)]));

        // Impuls w chwili 0: uwaga o warunkach w 0⁻ i 0⁺ (LRR-012).
        if (!jump.IsZero)
        {
            // Krok uwag.
            steps.Add(ImpulseNote(ode, conditions, jump, lead, steps.Count + 1));
        }

        // Wszystkie części.
        OdeSolution[] all = [main, .. new[] { step, impulse }.OfType<OdeSolution>()];
        // Ostrzeżenia.
        List<string> warnings = [.. all.SelectMany(s => s.Solution.Warnings).Distinct()];
        // Czy wszystko się zgadza.
        bool agree = warnings.Count == 0 && all.All(s => s.Solution.VerifiedBy.Length == 3);
        // Sprawdzenie.
        steps.Add(CheckStep(ode, main, step, impulse, agree, zeroName, steps.Count + 1));
        // Co się zgadza.
        List<string> verified = agree ? ["warunki początkowe", "podstawienie do równania (przedziałami)", "transformata każdej części"] : [];
        // Rozwiązanie.
        solution = new OdeSolution(
            new Solution($"Równanie różniczkowe rzędu {order}", "Metoda transformaty Laplace’a z przesunięciem w czasie (W3): rozwiązanie bez przesunięć i odpowiedzi przesunięte.", steps, MathNode.EquationOf(unknownOfTime, whole), warnings, verified),
            main.Transform,
            main.Result)
        {
            // Części przesunięte.
            Shifted = [.. parts],
        };
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // „Uwagi”: impuls b·δ(t) zmienia skokowo tylko najwyższą pochodną, x⁽ⁿ⁻¹⁾(0⁺) = x⁽ⁿ⁻¹⁾(0⁻) + b/aₙ; reszta warunków bez zmian.
    private static SolutionStep ImpulseNote(LinearOde ode, IReadOnlyList<RationalFunction> conditions, RationalFunction jump, RationalFunction lead, int number)
    {
        // Rząd.
        int order = ode.Order;
        // Najwyższa pochodna warunków.
        MathNode top = order == 1 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, order - 1);
        // Warunek w 0⁻ i w 0⁺.
        MathNode before = new MathNode.Evaluated(top, new MathNode.OneSided(new MathNode.Number(BigRational.Zero), FromRight: false));
        // Warunek w 0⁺.
        MathNode after = new MathNode.Evaluated(top, new MathNode.OneSided(new MathNode.Number(BigRational.Zero)));
        // Skok b/aₙ.
        RationalFunction size = jump / lead;
        // Wzór: x⁽ⁿ⁻¹⁾(0⁺) = x⁽ⁿ⁻¹⁾(0⁻) + b/aₙ = wartość.
        MathNode formula = MathNode.EquationOf(
            after,
            MathNode.SumOf(MathNode.Plus(before), new MathNode.SumTerm(ParamValue.IsNegative(size), ParamValue.Factor(ParamValue.Abs(size)))),
            ParamValue.Signed(conditions[order - 1] + size));
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Impuls δ(t) działa w samej chwili 0, więc warunki tuż przed nim (0⁻, z zadania) i tuż po nim (0⁺) są różne. ")
            .AddText($"Całkujemy równanie od 0⁻ do 0⁺: całki z ograniczonych wyrazów znikają, zostaje skok najwyższej pochodnej o b/aₙ, gdzie b to mnożnik impulsu. ")
            .AddText(order == 1 ? "Przy równaniu rzędu 1 skacze sam wynik." : "Niższe pochodne i sam wynik są ciągłe, więc ich warunki w 0⁻ i 0⁺ są równe.")
            .Build();
        // Krok uwag.
        return new SolutionStep(number, "Uwagi: impuls i warunki w 0⁻ oraz 0⁺", "uwagi.impuls", body, [formula], kind: StepKind.Notes);
    }

    // The data of the whole task (the equation with 1(t − τ), δ(t − τ)); the rest as for the part without them.
    private static SolutionStep GivenStep(LinearOde ode, OdeSolution main, RationalFunction jump, RationalFunction lead)
    {
        // Krok „dane” części głównej.
        SolutionStep given = main.Solution.Steps[0];
        // Opis.
        RichTextBuilder body = new();
        // Przepisujemy jego segmenty…
        foreach (RichText.Segment segment in given.Body.Segments)
        {
            // …według rodzaju…
            _ = segment switch
            {
                // …wzór…
                RichText.MathSegment math => body.AddMath(math.Node, math.Mode),
                // …tekst…
                RichText.TextSegment text => body.AddText(text.Text),
                // …pogrubienie…
                RichText.StrongSegment strong => body.AddStrong(strong.Text),
                // …inne.
                _ => body,
            };
        }

        // Impuls w 0…
        if (!jump.IsZero)
        {
            // …opis skoku warunku.
            body.AddText(" Impuls w chwili 0 zmienia warunek najwyższej pochodnej: ")
                .AddMath(MathNode.EquationOf(
                    new MathNode.Evaluated(Derivative(ode, ode.Order - 1), new MathNode.OneSided(new MathNode.Number(BigRational.Zero))),
                    MathNode.SumOf(
                        MathNode.Plus(new MathNode.Evaluated(Derivative(ode, ode.Order - 1), new MathNode.OneSided(new MathNode.Number(BigRational.Zero), FromRight: false))),
                        ParamValue.Term(jump / lead, new MathNode.Number(BigRational.One)))))
                .AddText(" (całka z c·δ daje skok c/aₙ).");
        }

        // Krok z równaniem całego zadania.
        return new SolutionStep(1, given.Title, given.RuleId, body.Build(), [ode.ToMathNode(), .. given.Formulas.Skip(1)]);
    }

    // Pochodna danego rzędu.
    private static MathNode Derivative(LinearOde ode, int order) => order == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, order);

    // Krok rozdzielenia wymuszenia.
    private static SolutionStep SplitStep(LinearOde ode, bool hasStep, bool hasImpulse, int number)
    {
        // Wzory.
        var formulas = new List<MathNode>();
        // s.
        MathNode s = SDisplay.S;
        // Wielomian charakterystyczny.
        MathNode p = SDisplay.Polynomial(ParamPolynomial.FromAscending(ode.Coefficients));
        // W nawiasie.
        MathNode grouped = p is MathNode.Sum ? new MathNode.Group(p) : p;
        // Składniki X(s).
        var parts = new List<MathNode.SumTerm> { MathNode.Plus(new MathNode.Evaluated(new MathNode.Symbol(TransformLetter(ode), "0"), s)) };
        // Dla każdego opóźnionego…
        foreach (ShiftedInput input in ode.Shifted.Where(i => !i.Delay.IsZero))
        {
            // …e^(−τs)…
            MathNode shiftE = ExactDisplay.Exponential(-input.Delay, s);
            // …transformata…
            MathNode transform = input.Impulse ? shiftE : new MathNode.Fraction(shiftE, s);
            // …wzór…
            formulas.Add(MathNode.EquationOf(new MathNode.Function("ℒ", LinearOde.ShiftedNode(input.Delay, input.Impulse), FunctionBrackets.Curly), transform));
            // …H albo G…
            MathNode h = new MathNode.Evaluated(new MathNode.Symbol(input.Impulse ? "G" : "H"), s);
            // …składnik.
            parts.Add(ParamValue.Term(input.Coefficient, MathNode.ProductOf(shiftE, h)));
        }

        // X(s).
        formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(ode.TransformSymbol, s), MathNode.SumOf(parts)));
        // Jest skok…
        if (hasStep)
        {
            // …H(s).
            formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Symbol("H"), s), new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(s, grouped))));
        }

        // Jest impuls…
        if (hasImpulse)
        {
            // …G(s).
            formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Symbol("G"), s), new MathNode.Fraction(new MathNode.Number(BigRational.One), p)));
        }

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Równanie jest liniowe, więc wynik to suma: rozwiązanie bez członów przesuniętych (z warunkami początkowymi) i odpowiedzi na każdy człon przesunięty przy zerowych warunkach. Z tablicy: ℒ{1(t − τ)} = e^(−τs)/s (T15), ℒ{δ(t − τ)} = e^(−τs) (T16); czynnik e^(−τs) wyłączamy (W3).")
            .Build();
        // Krok.
        return new SolutionStep(number, "Rozdzielamy wymuszenie (liniowość)", "W3", body, formulas);
    }

    // The work of a part (equation in s, X(s), fractions, the table) with X renamed, then its original.
    private static SolutionStep PartStep(LinearOde ode, OdeSolution part, int number, string title, string name, ImmutableArray<ParamTimeTerm> result)
    {
        // X(s).
        MathNode transformFrom = new MathNode.Evaluated(ode.TransformSymbol, SDisplay.S);
        // Nowa nazwa transformaty.
        MathNode transformTo = name == "0"
            ? new MathNode.Evaluated(new MathNode.Symbol(TransformLetter(ode), "0"), SDisplay.S)
            : new MathNode.Evaluated(new MathNode.Symbol(name == "h" ? "H" : "G"), SDisplay.S);
        // Oryginał.
        MathNode original = name == "0" ? new MathNode.Symbol(ode.Unknown[..1], "0") : new MathNode.Symbol(name);
        // Funkcja lokalna: zmiana nazwy.
        MathNode Rename(MathNode node) => MathNodeMap.Map(node, leaf => leaf == transformFrom ? transformTo : null);
        // Obliczenia części.
        IEnumerable<MathNode> work = part.Solution.Steps.Skip(3).Take(Math.Max(0, part.Solution.Steps.Length - 5)).SelectMany(s => s.Formulas).Select(Rename);
        // Wynik części.
        MathNode value = TimeDisplay.Folded(result) ?? TimeDisplay.Sum(result);
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText(name == "0" ? "Liczymy jak w zwykłym zadaniu: wyznaczamy transformatę, rozkładamy na ułamki proste i odwracamy z tablicy." : "Te same kroki dla prawej strony 1(t) albo δ(t) i zerowych warunków początkowych.")
            .Build();
        // Krok.
        return new SolutionStep(number, title, "czesc", body, [.. work, MathNode.EquationOf(new MathNode.Evaluated(original, Time), value)]);
    }

    // Krok przesunięcia w czasie.
    private static SolutionStep ShiftStep(LinearOde ode, List<ShiftedPart> parts, bool hasStep, bool hasImpulse, int number)
    {
        // Wzory.
        var formulas = new List<MathNode>();
        // Dla każdego opóźnionego…
        foreach (ShiftedInput input in ode.Shifted.Where(i => !i.Delay.IsZero))
        {
            // …e^(−τs)…
            MathNode shiftE = ExactDisplay.Exponential(-input.Delay, SDisplay.S);
            // …h albo g…
            string name = input.Impulse ? "g" : "h";
            // …transformata…
            MathNode transform = ParamValue.Times(ParamValue.Abs(input.Coefficient), MathNode.ProductOf(shiftE, new MathNode.Evaluated(new MathNode.Symbol(name.ToUpperInvariant()), SDisplay.S)));
            // …oryginał…
            MathNode inverse = ParamValue.Times(ParamValue.Abs(input.Coefficient), MathNode.ProductOf(new MathNode.Evaluated(new MathNode.Symbol(name), Shifted(input.Delay)), LinearOde.ShiftedNode(input.Delay, impulse: false)));
            // …znak…
            bool negative = ParamValue.IsNegative(input.Coefficient);
            // …wzór.
            formulas.Add(MathNode.EquationOf(
                new MathNode.Function("ℒ⁻¹", negative ? MathNode.Negate(transform) : transform, FunctionBrackets.Curly),
                negative ? MathNode.Negate(inverse) : inverse));
        }

        // Dla każdej części…
        foreach (ShiftedPart part in parts)
        {
            // …wzór.
            formulas.Add(PartNode(part));
        }

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Twierdzenie o przesunięciu w czasie (W3): ℒ⁻¹[e^(−τs)F(s)] = f(t − τ)·1(t − τ). Część zaczyna działać dopiero od t = τ" + (hasStep && hasImpulse ? "; h i g wzięte z poprzednich kroków." : "."))
            .Build();
        // Krok.
        return new SolutionStep(number, "Przesunięcie w czasie", "W3", body, formulas);
    }

    // Krok sprawdzenia.
    private static SolutionStep CheckStep(LinearOde ode, OdeSolution main, OdeSolution? step, OdeSolution? impulse, bool agree, string zeroName, int number)
    {
        // Sprawdzenie części głównej.
        var formulas = new List<MathNode>(main.Solution.Steps[^1].Formulas);
        // Opóźnienia.
        bool delayed = ode.Shifted.Any(i => !i.Delay.IsZero);
        // Opis.
        RichTextBuilder body = new RichTextBuilder()
            .AddText(!agree ? "Sprawdzenie części się nie zgadza. "
                : delayed ? $"Sprawdzamy przedziałami. Dla 0 ≤ t < τ działa tylko {zeroName}: spełnia warunki początkowe i równanie bez członów przesuniętych. "
                : "Dla t > 0 impuls już nie działa: wynik spełnia równanie bez prawej strony i warunek w 0⁺ po skoku. ");
        // Skok…
        if (step is not null)
        {
            // …opis…
            body.AddText("Funkcja h spełnia równanie z prawą stroną 1 i ma zerowe warunki, więc od t = τ dodaje dokładnie c·1(t − τ), a x i jego pochodne do rzędu n − 1 są ciągłe w t = τ. ");
            // …wzory.
            formulas.AddRange(step.Solution.Steps[^1].Formulas.Select(f => Renamed(ode, f, "h")));
        }

        // Impuls…
        if (impulse is not null)
        {
            // …opis…
            body.AddText("Funkcja g spełnia równanie bez prawej strony, a jej pochodna rzędu n − 1 zaczyna od 1/aₙ, więc w t = τ ta pochodna x skacze o c/aₙ, czyli całkę z c·δ(t − τ). ");
            // …wzory.
            formulas.AddRange(impulse.Solution.Steps[^1].Formulas.Select(f => Renamed(ode, f, "g")));
        }

        // Krok.
        return new SolutionStep(number, "Sprawdzenie", "sprawdzenie", body.Build(), formulas);
    }

    // Zmiana nazwy niewiadomej.
    private static MathNode Renamed(LinearOde ode, MathNode node, string name) =>
        MathNodeMap.Map(node, leaf => leaf == ode.UnknownSymbol ? new MathNode.Symbol(name) : null);

    // Litera transformaty.
    private static string TransformLetter(LinearOde ode) => ode.TransformName[..1];

    // (t − τ) for a number τ > 0.
    private static MathNode Shifted(BigRational delay) => MathNode.SumOf(MathNode.Plus(Time), MathNode.Minus(new MathNode.Number(delay)));

    // g(t − τ)·1(t − τ): the terms of g written with t − τ in place of t.
    private static MathNode PartNode(ShiftedPart part)
    {
        // Argument.
        MathNode argument = new MathNode.Group(Shifted(part.Delay));
        // g z argumentem t − τ.
        MathNode g = MathNodeMap.Map(
            TimeDisplay.Folded(part.Terms) ?? TimeDisplay.Sum(part.Terms),
            leaf => leaf == Time ? argument : leaf is MathNode.Function { Argument: var inner } f && inner == Time ? f with { Argument = Shifted(part.Delay) } : null);
        // Razy 1(t − τ).
        return MathNode.ProductOf(g is MathNode.Sum ? new MathNode.Group(g) : g, LinearOde.ShiftedNode(part.Delay, impulse: false));
    }

    // Wynik przedziałami (LRR-013): „dla 0 ≤ t < τ₁: x(t) = …”, „dla τ₁ ≤ t < τ₂: …”, „dla t ≥ τₙ: …”.
    private static IEnumerable<MathNode> Intervals(MathNode unknownOfTime, ImmutableArray<ParamTimeTerm> main, List<ShiftedPart> parts)
    {
        // Granice przedziałów.
        BigRational[] delays = [.. parts.Select(p => p.Delay).Distinct().Order()];
        // Dla każdego przedziału…
        for (int k = 0; k <= delays.Length && delays.Length > 0; k++)
        {
            // …opis przedziału…
            string range = k == 0
                ? $"dla 0 ≤ t < {delays[0]}: "
                : k == delays.Length ? $"dla t ≥ {delays[k - 1]}: " : $"dla {delays[k - 1]} ≤ t < {delays[k]}: ";
            // …składniki: część główna i części już włączone…
            var terms = new List<MathNode.SumTerm>(main.Select(TimeDisplay.Term));
            // …części z opóźnieniem do początku przedziału…
            terms.AddRange(parts.Where(p => k > 0 && p.Delay <= delays[k - 1]).Select(p => MathNode.Plus(Argument(p) is MathNode.Sum sum ? new MathNode.Group(sum) : Argument(p))));
            // …wiersz.
            yield return MathNode.RowOf(new MathNode.Text(range), MathNode.EquationOf(unknownOfTime, terms switch
            {
                // Zero.
                [] => new MathNode.Number(BigRational.Zero),
                // Jeden dodatni (bez zbędnego nawiasu).
                [{ Negative: false } single] => single.Node is MathNode.Group group ? group.Inner : single.Node,
                // Suma.
                _ => MathNode.SumOf(terms),
            }));
        }
    }

    // g(t − τ) bez czynnika 1(t − τ).
    private static MathNode Argument(ShiftedPart part)
    {
        // Argument.
        MathNode argument = new MathNode.Group(Shifted(part.Delay));
        // g z argumentem t − τ.
        return MathNodeMap.Map(
            TimeDisplay.Folded(part.Terms) ?? TimeDisplay.Sum(part.Terms),
            leaf => leaf == Time ? argument : leaf is MathNode.Function { Argument: var inner } f && inner == Time ? f with { Argument = Shifted(part.Delay) } : null);
    }

    // Cały wynik jako wzór.
    private static MathNode Whole(ImmutableArray<ParamTimeTerm> main, List<ShiftedPart> parts)
    {
        // Składniki.
        var terms = new List<MathNode.SumTerm>();
        // Część główna…
        if (!main.IsEmpty)
        {
            // …dodajemy.
            terms.AddRange(main.Select(TimeDisplay.Term));
        }

        // Części przesunięte.
        terms.AddRange(parts.Select(p => MathNode.Plus(PartNode(p))));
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
}
