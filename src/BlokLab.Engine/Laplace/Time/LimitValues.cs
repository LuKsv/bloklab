// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The initial and the final value (W10, W11, LTR-020): the task „oblicz f(0⁺) i f(∞) z F(s)” and the check step that every
/// solution with F(s) and f(t) ends with. The theorems come from <see cref="ValueTheorems"/>; when W11 must not be used the
/// message says whether a pole lies in the right half-plane, at zero or on the imaginary axis.
/// </summary>
// Twierdzenia o wartości początkowej (W10) i końcowej (W11); klasa statyczna.
public static class LimitValues
{
    /// <summary>The theorems for F(s) compared with the values of f(t).</summary>
    // Porównuje twierdzenia z wartościami oryginału.
    public static ValueCheck Check(RationalFunction image, TimeExpr original)
    {
        // Transformata nie null.
        ArgumentNullException.ThrowIfNull(image);
        // Oryginał nie null.
        ArgumentNullException.ThrowIfNull(original);
        // W10.
        ValueTheoremResult initial = Initial(image);
        // W11.
        ValueTheoremResult final = Final(image);
        // f(0⁺) z oryginału.
        RationalFunction atZero = TimeValues.AtZero(original);
        // Granica oryginału.
        TimeLimit limit = TimeValues.Limit(original);
        // Czy się zgadza.
        bool agrees = (initial.Applicable != true || initial.Value == atZero)
            && (final.Applicable != true || (limit.Kind == TimeLimitKind.Finite && limit.Value == final.Value));
        // Wynik.
        return new ValueCheck(initial, final, atZero, limit, agrees);
    }

    /// <summary>W10 with the message for an improper F(s).</summary>
    // W10.
    public static ValueTheoremResult Initial(RationalFunction image) => ValueTheorems.Initial(image);

    /// <summary>W11; when it must not be used, the reason names where the poles of sF(s) are.</summary>
    // W11 z powodem, gdy nie działa.
    public static ValueTheoremResult Final(RationalFunction image)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(image);
        // Wynik.
        ValueTheoremResult result = ValueTheorems.Final(image);
        // Powód.
        return result.Applicable == false ? result with { Reason = WhyNotFinal(image * RationalFunction.Of(Symbol.S)) } : result;
    }

    /// <summary>The check step: both theorems, the values of the result and whether they agree.</summary>
    // Krok sprawdzenia.
    public static SolutionStep CheckStep(int number, RationalFunction image, TimeExpr original)
    {
        // Sprawdzenie.
        ValueCheck check = Check(image, original);
        // Teksty:
        var text = new List<string>
        {
            // …W10…
            check.Initial.Applicable == true
                ? $"W10: f(0⁺) = lim sF(s) dla s → ∞ = {Show(check.Initial.Value!)}; z wyniku f(0⁺) = {Show(check.AtZero)}."
                : $"W10 nie działa: {check.Initial.Reason}",
            // …W11…
            check.Final.Applicable == true
                ? $"W11: f(∞) = lim sF(s) dla s → 0 = {Show(check.Final.Value!)}; z wyniku {LimitText(check.Limit)}."
                : $"W11 nie działa: {check.Final.Reason}",
            // …zgodność.
            check.Agrees ? "Wartości się zgadzają." : "Wartości się nie zgadzają: to błąd programu.",
        };
        // Krok.
        return new SolutionStep(number, "Sprawdzenie: wartość początkowa i końcowa", "laplace.values.check",
            new RichTextBuilder().AddText(string.Join(" ", text)).Build(), [ProductNode(image)]);
    }

    /// <summary>
    /// The task „wartość początkowa i końcowa”: F(s), sF(s), W10, the condition of W11 and its value; when the original can be
    /// found, the values are compared with it in the last step.
    /// </summary>
    // Rozwiązanie zadania o wartościach granicznych.
    public static Solution Explain(RationalFunction image)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(image);
        // W10.
        ValueTheoremResult initial = Initial(image);
        // W11.
        ValueTheoremResult final = Final(image);
        // s·F(s).
        MathNode product = ProductNode(image);
        // Kroki:
        var steps = new List<SolutionStep>
        {
            // …dane…
            Step(1, "Dane", "laplace.values.data", "Szukamy wartości początkowej f(0⁺) i końcowej f(∞) bez wyznaczania f(t). Mnożymy F(s) przez s.",
                MathNode.EquationOf(Name("F", "s"), DisplayBuilder.FromRational(image)), product),
            // …W10…
            Step(2, "Wartość początkowa (W10)", "laplace.values.initial",
                initial.Applicable == true ? "f(0⁺) = lim sF(s) dla s → ∞: liczy się stosunek wyrazów najwyższego stopnia." : initial.Reason!,
                initial.Value is { } a ? [MathNode.EquationOf(Name("f", "0⁺"), Limit(product, "∞"), DisplayBuilder.FromRational(a))] : []),
            // …W11.
            Step(3, "Wartość końcowa (W11)", "laplace.values.final",
                final.Applicable == true ? "Wszystkie bieguny sF(s) mają część rzeczywistą ujemną, więc twierdzenie można stosować: f(∞) = lim sF(s) dla s → 0." : final.Reason!,
                final.Value is { } b ? [MathNode.EquationOf(Name("f", "∞"), Limit(product, "0"), DisplayBuilder.FromRational(b))] : []),
        };
        // Jest oryginał…
        if (TableInverse.TryOf(image, out TimeExpr? original))
        {
            // …sprawdzenie…
            SolutionStep check = CheckStep(4, image, original);
            // …z oryginałem.
            steps.Add(new SolutionStep(check.Number, check.Title, check.RuleId, check.Body, [MathNode.EquationOf(Name("f", "t"), original.ToMathNode())]));
        }

        // Wyniki.
        var results = new List<MathNode>();
        // Jest f(0⁺)…
        if (initial.Value is { } start)
        {
            // …dodajemy.
            results.Add(MathNode.EquationOf(Name("f", "0⁺"), DisplayBuilder.FromRational(start)));
        }

        // Jest f(∞)…
        if (final.Value is { } end)
        {
            // …dodajemy.
            results.Add(MathNode.EquationOf(Name("f", "∞"), DisplayBuilder.FromRational(end)));
        }

        // Wynik.
        MathNode result = results.Count == 0 ? new MathNode.Text("brak wartości") : MathNode.RowOf([.. results.SelectMany((node, i) => i == 0 ? [node] : new[] { new MathNode.Text(", "), node })]);
        // Rozwiązanie.
        return new Solution("Wartość początkowa i końcowa", "twierdzenia o wartości granicznej (W10, W11)", steps, result);
    }

    // Dlaczego W11 nie działa.
    private static string WhyNotFinal(RationalFunction product)
    {
        // Mianownik.
        CharacteristicInput input = CharacteristicPolynomial.FromPolynomial(product.Denominator);
        // Routh.
        RouthVerdict? verdict = input.Polynomial is { } polynomial ? RouthCriterion.Judge(polynomial) : null;
        // Nie da się ocenić…
        if (verdict is null)
        {
            // …ogólny powód.
            return "s·F(s) ma biegun poza lewą półpłaszczyzną, więc f(t) się nie ustala i twierdzenie o wartości końcowej nie ma zastosowania.";
        }

        // Prawa półpłaszczyzna…
        if (verdict.RightHalfPlaneRoots > 0)
        {
            // …rośnie.
            return "s·F(s) ma biegun w prawej półpłaszczyźnie (Re s > 0): f(t) rośnie wykładniczo bez ograniczeń, więc wartości końcowej nie ma i twierdzenia nie wolno stosować.";
        }

        // Biegun w zerze.
        bool atZero = product.Denominator.Substitute(Symbol.S, Polynomial.Zero).IsZero;
        // Rodzaj bieguna na osi.
        return atZero && verdict.ImaginaryAxisRoots == 1
            ? "s·F(s) ma biegun w zerze: f(t) rośnie bez ograniczeń (jak t), więc wartości końcowej nie ma i twierdzenia nie wolno stosować."
            : atZero
                ? "s·F(s) ma biegun w zerze i inne na osi urojonej: f(t) nie ma granicy, więc twierdzenia nie wolno stosować."
                : "s·F(s) ma bieguny na osi urojonej (s = ±jω): f(t) drga bez końca i nie ma granicy, więc twierdzenia o wartości końcowej nie wolno stosować (wzór dałby fałszywą liczbę).";
    }

    // Opis granicy…
    private static string LimitText(TimeLimit limit) => limit.Kind switch
    {
        // …skończona…
        TimeLimitKind.Finite => $"lim f(t) = {Show(limit.Value!)}",
        // …nieograniczona…
        TimeLimitKind.Unbounded => "f(t) rośnie bez ograniczeń",
        // …drga…
        TimeLimitKind.Oscillates => "f(t) drga bez granicy",
        // …zależy od parametrów.
        _ => "granica zależy od parametrów",
    };

    // Wartość jako tekst.
    private static string Show(RationalFunction value) => TextFormatter.Format(DisplayBuilder.FromRational(value));

    // s·F(s).
    private static MathNode ProductNode(RationalFunction image) =>
        MathNode.EquationOf(MathNode.ProductOf(new MathNode.Symbol("s"), Name("F", "s")), DisplayBuilder.FromRational((image * RationalFunction.Of(Symbol.S))));

    // Granica.
    private static MathNode Limit(MathNode product, string target) =>
        new MathNode.Limit(((MathNode.Equation)product).Sides[^1], new MathNode.Symbol("s"), target == "∞" ? new MathNode.Text("∞") : MathNode.FromNumber(BigRational.Zero));

    // f(x).
    private static MathNode Name(string name, string argument) =>
        MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument.Length == 1 ? new MathNode.Symbol(argument) : new MathNode.Text(argument)));

    // Krok z wzorami.
    private static SolutionStep Step(int number, string title, string rule, string text, IReadOnlyList<MathNode> formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);

    // Krok z wzorami (lista).
    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        Step(number, title, rule, text, (IReadOnlyList<MathNode>)formulas);
}
