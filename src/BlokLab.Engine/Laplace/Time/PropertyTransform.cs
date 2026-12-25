// Kolekcje niezmienne, atrybuty null; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The transform of a term that is not in the table (LTR-007): the properties are tried in a fixed order (W3 for a delay,
/// then W2 for e^(at), then W7 for a power of t) until the table is reached, e.g. t²e^(−t)·sin t → W2 → t²·sin t → W7 → t·sin t (T13).
/// </summary>
// Transformata z twierdzeniami W2–W7; klasa statyczna.
public static class PropertyTransform
{
    /// <summary>All properties used as rules, in the order of their numbers.</summary>
    // Wszystkie reguły (jako ILaplaceRule).
    public static ImmutableArray<ILaplaceRule> Rules { get; } = [new ShiftInSRule(), new TimeShiftRule(), new ScaleRule(), new IntegralRule(), new MultiplyByTRule()];

    // The order of the program's own choice.
    private static readonly ImmutableArray<ILaplaceRule> Automatic = [.. new[] { "W3", "W2", "W7" }.Select(label => Rules.Single(rule => rule.Label == label))];

    /// <summary>The transform of a term from the table, with properties when needed (δ⁽ⁿ⁾ by W5: sⁿ); false when no rule leads to the table.</summary>
    // Transformata wyrazu: z tablicy albo przez reguły.
    public static bool TryTransform(TimeExprTerm term, [NotNullWhen(true)] out TermTransform? result)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(term);
        // Na razie brak.
        result = null;
        // Jest w tablicy…
        if (LaplaceTable.Match(term) is { } match)
        {
            // …dopasowanie…
            result = new TermTransform(term, match, [], match.Image);
            // …sukces.
            return true;
        }

        // Pochodna impulsu δ⁽ⁿ⁾ (n ≥ 1): T1 (albo T16 z opóźnieniem) i twierdzenie o pochodnej W5, ℒ[δ⁽ⁿ⁾] = sⁿ (δ i jego pochodne są zerowe w 0⁻)…
        if (term is TimeImpulse { Order: > 0 } impulse && LaplaceTable.Match(new TimeImpulse(impulse.Coefficient, 0, impulse.Delay)) is { } impulseMatch)
        {
            // …sⁿ razy transformata impulsu…
            DelayedImage derived = new(Surds.Reduce(impulseMatch.Image.Function * RationalFunction.Of(Symbol.S).Pow(impulse.Order)), impulse.Delay);
            // …wynik…
            result = new TermTransform(term, impulseMatch, [], derived);
            // …sukces.
            return true;
        }

        // Funkcja.
        TimeExpr function = TimeExpr.Of(term);
        // Dla każdej reguły automatycznej…
        foreach (ILaplaceRule rule in Automatic)
        {
            // …rozkłada się i część ma transformatę…
            if (rule.TryDecompose(function, out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
                && inner.Terms is [TimeExprTerm simpler] && TryTransform(simpler, out TermTransform? below))
            {
                // …transformata…
                DelayedImage image = rule.Apply(below.Image, parameters);
                // …z regułą…
                result = below with { Term = term, Rules = below.Rules.Add(new RuleApplication(rule, function, inner, parameters, below.Image, image)), Image = image };
                // …sukces.
                return true;
            }
        }

        // Nie.
        return false;
    }

    /// <summary>
    /// The given property used on the function on request (also W4 and W6): the simpler function is transformed term by term,
    /// then the property is applied. Null when the property does not fit or the simpler function is not transformed.
    /// </summary>
    // Jedno użycie reguły albo null.
    public static RuleApplication? Apply(ILaplaceRule rule, TimeExpr function)
    {
        // Reguła nie null.
        ArgumentNullException.ThrowIfNull(rule);
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Nie rozkłada się…
        if (!rule.TryDecompose(function, out TimeExpr? inner, out ImmutableArray<TableParameter> parameters) || !TryTransform(inner, out DelayedImage? innerImage))
        {
            // …null.
            return null;
        }

        // Użycie.
        return new RuleApplication(rule, function, inner, parameters, innerImage, rule.Apply(innerImage, parameters));
    }

    /// <summary>The transform of a whole function whose terms all have the same delay (one e^(−τs)), term by term (W1).</summary>
    // Transformata całej funkcji.
    public static bool TryTransform(TimeExpr function, [NotNullWhen(true)] out DelayedImage? image)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Na razie brak.
        image = null;
        // Części.
        var parts = new List<DelayedImage>();
        // Dla każdego wyrazu…
        foreach (TimeExprTerm term in function.Terms)
        {
            // …brak…
            if (!TryTransform(term, out TermTransform? transform))
            {
                // …nie.
                return false;
            }

            // …dodajemy.
            parts.Add(transform.Image);
        }

        // Różne opóźnienia…
        if (parts.Select(p => p.Delay).Distinct().Count() > 1)
        {
            // …nie.
            return false;
        }

        // Suma.
        image = new DelayedImage(Surds.Reduce(parts.Aggregate(RationalFunction.Zero, (sum, p) => sum + p.Function)), parts.Count == 0 ? BigRational.Zero : parts[0].Delay);
        // Sukces.
        return true;
    }

    /// <summary>
    /// The step of one property: its general formula, the values of its parameters, the transform of the simpler function and
    /// the transform of the function.
    /// </summary>
    // Krok z regułą.
    public static SolutionStep Step(int number, RuleApplication application)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(application);
        // Wzór reguły.
        var formulas = new List<MathNode> { new MathNode.Text($"{application.Rule.Label}: {application.Rule.Formula}") };
        // Parametry…
        if (!application.Parameters.IsEmpty)
        {
            // …ich wartości.
            formulas.Add(MathNode.RowOf([.. application.Parameters.SelectMany((p, i) => Parameter(p, i))]));
        }

        // Transformata części.
        formulas.Add(MathNode.EquationOf(Transform(application.Inner), ForwardTransform.Image(application.InnerImage)));
        // Transformata funkcji.
        formulas.Add(MathNode.EquationOf(Transform(application.Function), ForwardTransform.Image(application.Image)));
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText($"Składnika nie ma wprost w tablicy, więc korzystamy z własności {application.Rule.Label} ({application.Rule.Name}): sprowadzamy go do prostszej funkcji, której transformatę już znamy.")
            .Build();
        // Krok.
        return new SolutionStep(number, $"{application.Rule.Label}: {application.Rule.Name}", $"laplace.rule.{application.Rule.Label.ToLowerInvariant()}", body, formulas);
    }

    // ℒ{…}.
    private static MathNode Transform(TimeExpr function) => new MathNode.Function("ℒ", function.ToMathNode(), FunctionBrackets.Curly);

    // Parametr jako wzór.
    private static IEnumerable<MathNode> Parameter(TableParameter parameter, int index)
    {
        // Nie pierwszy…
        if (index > 0)
        {
            // …przecinek.
            yield return new MathNode.Text(", ");
        }

        // a = wartość.
        yield return MathNode.EquationOf(new MathNode.Symbol(parameter.Name), Surds.Rewrite(ParamValue.Signed(parameter.Value)));
    }
}
