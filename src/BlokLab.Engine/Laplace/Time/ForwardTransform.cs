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
/// The transform of a function of time read from the table (LTR-006): every term matched to an entry T1…T20 with its parameters,
/// the sum by linearity (W1), and a step with the general formula of each entry, the substitution and the result.
/// </summary>
// Transformata prosta z tablicy; klasa statyczna.
public static class ForwardTransform
{
    /// <summary>Finds every term in the table; false with the first term that needs a property first.</summary>
    // Dopasowuje każdy wyraz do tablicy; zwraca brakujący wyraz.
    public static bool TryMatch(TimeExpr function, out ImmutableArray<TableMatch> matches, [NotNullWhen(false)] out TimeExprTerm? missing)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Dopasowania.
        var found = ImmutableArray.CreateBuilder<TableMatch>();
        // Dla każdego wyrazu…
        foreach (TimeExprTerm term in function.Terms)
        {
            // …brak w tablicy…
            if (LaplaceTable.Match(term) is not { } match)
            {
                // …pusto…
                matches = [];
                // …brakujący…
                missing = term;
                // …porażka.
                return false;
            }

            // …dodajemy.
            found.Add(match);
        }

        // Dopasowania.
        matches = found.ToImmutable();
        // Bez braków.
        missing = null;
        // Sukces.
        return true;
    }

    /// <summary>The sum of the transforms (W1), one part per delay, from the smallest delay.</summary>
    // Suma transformat pogrupowana po opóźnieniu.
    public static ImmutableArray<DelayedImage> Sum(IEnumerable<TableMatch> matches)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(matches);
        // Grupy po opóźnieniu, niezerowe.
        return [.. matches.GroupBy(m => m.Image.Delay).OrderBy(g => g.Key)
            .Select(g => new DelayedImage(Surds.Reduce(g.Aggregate(RationalFunction.Zero, (sum, m) => sum + m.Image.Function)), g.Key))
            .Where(image => !image.Function.IsZero)];
    }

    /// <summary>
    /// The step „Transformata z tablicy”: for each term the entry (ℒ[original] = transform), the values of its parameters and
    /// the transform of the term; at the end F(s) as the sum of the terms' transforms.
    /// </summary>
    // Krok rozwiązania z tablicą.
    public static SolutionStep Step(int number, string name, ImmutableArray<TableMatch> matches)
    {
        // Nazwa nie null.
        ArgumentNullException.ThrowIfNull(name);
        // Wzory.
        var formulas = new List<MathNode>();
        // Dla każdego dopasowania…
        foreach (TableMatch match in matches)
        {
            // …pozycja tablicy…
            formulas.Add(MathNode.EquationOf(new MathNode.Text($"{match.Entry.Label}: ℒ{{{match.Entry.Original}}}"), new MathNode.Text(match.Entry.Transform)));
            // …parametry…
            if (!match.Parameters.IsEmpty)
            {
                // …ich wartości…
                formulas.Add(MathNode.RowOf([.. match.Parameters.SelectMany((p, i) => Parameter(p, i))]));
            }

            // …transformata wyrazu.
            formulas.Add(MathNode.EquationOf(Transform(TimeExpr.Of(match.Term).ToMathNode()), Image(match.Image)));
        }

        // F.
        MathNode original = new MathNode.Symbol(name.ToUpperInvariant());
        // Składniki sumy.
        List<MathNode.SumTerm> sum = [.. matches.Select(m => new MathNode.SumTerm(ParamValue.IsNegative(m.Image.Function), Image(m.Image with { Function = ParamValue.Abs(m.Image.Function) })))];
        // F(s) = suma.
        formulas.Add(MathNode.EquationOf(
            MathNode.RowOf(original, new MathNode.Group(new MathNode.Symbol("s"))),
            sum switch
            {
                [] => new MathNode.Number(BigRational.Zero),
                [{ Negative: false } single] => single.Node,
                _ => MathNode.SumOf(sum),
            }));

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Transformata jest liniowa (W1): transformata sumy to suma transformat, a stała wychodzi przed ℒ. Każdy składnik odczytujemy z tablicy: wzór ogólny pozycji, wartości jej parametrów i wynik.")
            .Build();
        // Krok.
        return new SolutionStep(number, "Transformata z tablicy", "laplace.forward.table", body, formulas);
    }

    /// <summary>e^(−τs)·F(s) as on paper (F alone without a delay).</summary>
    // Transformata jako wzór.
    public static MathNode Image(DelayedImage image)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(image);
        // Funkcja.
        MathNode function = Surds.Rewrite(ParamValue.Node(image.Function));
        // Bez opóźnienia…
        if (image.Delay.IsZero)
        {
            // …sama funkcja.
            return function;
        }

        // e^(−τs).
        MathNode factor = new MathNode.Power(new MathNode.Symbol("e"), MathNode.Negate(ExactCoefficientTimesS(image.Delay)));
        // Iloczyn.
        return ParamValue.IsOne(image.Function) ? factor : MathNode.ProductOf(factor, function is MathNode.Sum ? new MathNode.Group(function) : function);
    }

    // τ·s.
    private static MathNode ExactCoefficientTimesS(BigRational delay) => ExactDisplay.CoefficientTimes(delay, new MathNode.Symbol("s"));

    // ℒ{…}.
    private static MathNode Transform(MathNode original) => new MathNode.Function("ℒ", original, FunctionBrackets.Curly);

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
