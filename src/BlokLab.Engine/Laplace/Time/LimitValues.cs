using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The initial and the final value (W10, W11, LTR-020): the task „oblicz f(0⁺) i f(∞) z F(s)” and the check step that every
/// solution with F(s) and f(t) ends with. The theorems come from <see cref="ValueTheorems"/>; when W11 must not be used the
/// message says whether a pole lies in the right half-plane, at zero or on the imaginary axis.
/// </summary>
public static class LimitValues
{
    /// <summary>The theorems for F(s) compared with the values of f(t).</summary>
    public static ValueCheck Check(RationalFunction image, TimeExpr original)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(original);
        ValueTheoremResult initial = Initial(image);
        ValueTheoremResult final = Final(image);
        RationalFunction atZero = TimeValues.AtZero(original);
        TimeLimit limit = TimeValues.Limit(original);
        bool agrees = (initial.Applicable != true || initial.Value == atZero)
            && (final.Applicable != true || (limit.Kind == TimeLimitKind.Finite && limit.Value == final.Value));
        return new ValueCheck(initial, final, atZero, limit, agrees);
    }

    /// <summary>W10 with the message for an improper F(s).</summary>
    public static ValueTheoremResult Initial(RationalFunction image) => ValueTheorems.Initial(image);

    /// <summary>W11; when it must not be used, the reason names where the poles of sF(s) are.</summary>
    public static ValueTheoremResult Final(RationalFunction image)
    {
        ArgumentNullException.ThrowIfNull(image);
        ValueTheoremResult result = ValueTheorems.Final(image);
        return result.Applicable == false ? result with { Reason = WhyNotFinal(image * RationalFunction.Of(Symbol.S)) } : result;
    }

    /// <summary>The check step: both theorems, the values of the result and whether they agree.</summary>
    public static SolutionStep CheckStep(int number, RationalFunction image, TimeExpr original)
    {
        ValueCheck check = Check(image, original);
        var text = new List<string>
        {
            check.Initial.Applicable == true
                ? $"W10: f(0⁺) = lim sF(s) dla s → ∞ = {Show(check.Initial.Value!)}; z wyniku f(0⁺) = {Show(check.AtZero)}."
                : $"W10 nie działa: {check.Initial.Reason}",
            check.Final.Applicable == true
                ? $"W11: f(∞) = lim sF(s) dla s → 0 = {Show(check.Final.Value!)}; z wyniku {LimitText(check.Limit)}."
                : $"W11 nie działa: {check.Final.Reason}",
            check.Agrees ? "Wartości się zgadzają." : "Wartości się nie zgadzają: to błąd programu.",
        };
        return new SolutionStep(number, "Sprawdzenie: wartość początkowa i końcowa", "laplace.values.check",
            new RichTextBuilder().AddText(string.Join(" ", text)).Build(), [ProductNode(image)]);
    }

    /// <summary>
    /// The task „wartość początkowa i końcowa”: F(s), sF(s), W10, the condition of W11 and its value; when the original can be
    /// found, the values are compared with it in the last step.
    /// </summary>
    public static Solution Explain(RationalFunction image)
    {
        ArgumentNullException.ThrowIfNull(image);
        ValueTheoremResult initial = Initial(image);
        ValueTheoremResult final = Final(image);
        MathNode product = ProductNode(image);
        var steps = new List<SolutionStep>
        {
            Step(1, "Dane", "laplace.values.data", "Szukamy wartości początkowej f(0⁺) i końcowej f(∞) bez wyznaczania f(t). Mnożymy F(s) przez s.",
                MathNode.EquationOf(Name("F", "s"), DisplayBuilder.FromRational(image)), product),
            Step(2, "Wartość początkowa (W10)", "laplace.values.initial",
                initial.Applicable == true ? "f(0⁺) = lim sF(s) dla s → ∞: liczy się stosunek wyrazów najwyższego stopnia." : initial.Reason!,
                initial.Value is { } a ? [MathNode.EquationOf(Name("f", "0⁺"), Limit(product, "∞"), DisplayBuilder.FromRational(a))] : []),
            Step(3, "Wartość końcowa (W11)", "laplace.values.final",
                final.Applicable == true ? "Wszystkie bieguny sF(s) mają część rzeczywistą ujemną, więc twierdzenie można stosować: f(∞) = lim sF(s) dla s → 0." : final.Reason!,
                final.Value is { } b ? [MathNode.EquationOf(Name("f", "∞"), Limit(product, "0"), DisplayBuilder.FromRational(b))] : []),
        };
        if (TableInverse.TryOf(image, out TimeExpr? original))
        {
            SolutionStep check = CheckStep(4, image, original);
            steps.Add(new SolutionStep(check.Number, check.Title, check.RuleId, check.Body, [MathNode.EquationOf(Name("f", "t"), original.ToMathNode())]));
        }

        var results = new List<MathNode>();
        if (initial.Value is { } start)
        {
            results.Add(MathNode.EquationOf(Name("f", "0⁺"), DisplayBuilder.FromRational(start)));
        }

        if (final.Value is { } end)
        {
            results.Add(MathNode.EquationOf(Name("f", "∞"), DisplayBuilder.FromRational(end)));
        }

        MathNode result = results.Count == 0 ? new MathNode.Text("brak wartości") : MathNode.RowOf([.. results.SelectMany((node, i) => i == 0 ? [node] : new[] { new MathNode.Text(", "), node })]);
        return new Solution("Wartość początkowa i końcowa", "twierdzenia o wartości granicznej (W10, W11)", steps, result);
    }

    private static string WhyNotFinal(RationalFunction product)
    {
        CharacteristicInput input = CharacteristicPolynomial.FromPolynomial(product.Denominator);
        RouthVerdict? verdict = input.Polynomial is { } polynomial ? RouthCriterion.Judge(polynomial) : null;
        if (verdict is null)
        {
            return "s·F(s) ma biegun poza lewą półpłaszczyzną, więc f(t) się nie ustala i twierdzenie o wartości końcowej nie ma zastosowania.";
        }

        if (verdict.RightHalfPlaneRoots > 0)
        {
            return "s·F(s) ma biegun w prawej półpłaszczyźnie (Re s > 0): f(t) rośnie wykładniczo bez ograniczeń, więc wartości końcowej nie ma i twierdzenia nie wolno stosować.";
        }

        bool atZero = product.Denominator.Substitute(Symbol.S, Polynomial.Zero).IsZero;
        return atZero && verdict.ImaginaryAxisRoots == 1
            ? "s·F(s) ma biegun w zerze: f(t) rośnie bez ograniczeń (jak t), więc wartości końcowej nie ma i twierdzenia nie wolno stosować."
            : atZero
                ? "s·F(s) ma biegun w zerze i inne na osi urojonej: f(t) nie ma granicy, więc twierdzenia nie wolno stosować."
                : "s·F(s) ma bieguny na osi urojonej (s = ±jω): f(t) drga bez końca i nie ma granicy, więc twierdzenia o wartości końcowej nie wolno stosować (wzór dałby fałszywą liczbę).";
    }

    private static string LimitText(TimeLimit limit) => limit.Kind switch
    {
        TimeLimitKind.Finite => $"lim f(t) = {Show(limit.Value!)}",
        TimeLimitKind.Unbounded => "f(t) rośnie bez ograniczeń",
        TimeLimitKind.Oscillates => "f(t) drga bez granicy",
        _ => "granica zależy od parametrów",
    };

    private static string Show(RationalFunction value) => TextFormatter.Format(DisplayBuilder.FromRational(value));

    private static MathNode ProductNode(RationalFunction image) =>
        MathNode.EquationOf(MathNode.ProductOf(new MathNode.Symbol("s"), Name("F", "s")), DisplayBuilder.FromRational((image * RationalFunction.Of(Symbol.S))));

    private static MathNode Limit(MathNode product, string target) =>
        new MathNode.Limit(((MathNode.Equation)product).Sides[^1], new MathNode.Symbol("s"), target == "∞" ? new MathNode.Text("∞") : MathNode.FromNumber(BigRational.Zero));

    private static MathNode Name(string name, string argument) =>
        MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument.Length == 1 ? new MathNode.Symbol(argument) : new MathNode.Text(argument)));

    private static SolutionStep Step(int number, string title, string rule, string text, IReadOnlyList<MathNode> formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        Step(number, title, rule, text, (IReadOnlyList<MathNode>)formulas);
}
