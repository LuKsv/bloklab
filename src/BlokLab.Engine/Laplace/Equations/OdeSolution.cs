// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>The solution of a differential equation by the Laplace transform.</summary>
/// <param name="Solution">The steps in the style of the classes (docs/STYL.md §2).</param>
/// <param name="Transform">The transform X(s) of the unknown (a function of s and the parameters).</param>
/// <param name="Result">The unknown x(t) for t ≥ 0 as a sum of table entries.</param>
/// <remarks>With delayed steps or impulses the full x(t) is <see cref="Result"/> plus the parts of <see cref="Shifted"/>, and <see cref="Transform"/> is the transform of <see cref="Result"/> alone.</remarks>
// Rozwiązanie równania: kroki, transformata i wynik w czasie.
public sealed record OdeSolution(Solution Solution, RationalFunction Transform, ImmutableArray<ParamTimeTerm> Result)
{
    /// <summary>The parts that start later, <c>g(t − τ)·1(t − τ)</c>, by growing τ; empty without delayed steps and impulses.</summary>
    // Części od sygnałów przesuniętych.
    public ImmutableArray<ShiftedPart> Shifted { get; init; } = [];

    /// <summary>
    /// The same solution whose step „Dane” shows the equation as typed (<paramref name="typed"/>) and then, when it looks
    /// different, the equation put in order on a line of its own („po uporządkowaniu”); without <paramref name="typed"/> it is unchanged.
    /// </summary>
    // Wstawia równanie wpisane przez użytkownika na początek kroku „dane”.
    public OdeSolution WithTypedEquation(MathNode? typed)
    {
        // Brak wpisu albo nietypowe kroki…
        if (typed is null || Solution.Steps.IsEmpty || Solution.Steps[0] is not { RuleId: "dane", Formulas: [var ordered, .. var rest] } given)
        {
            // …bez zmian.
            return this;
        }

        // Wzory: wpisane…
        List<MathNode> formulas = [typed];
        // …różni się od uporządkowanego…
        if (TextFormatter.Format(typed) != TextFormatter.Format(ordered))
        {
            // …dopisujemy uporządkowane.
            formulas.Add(MathNode.RowOf(new MathNode.Text("po uporządkowaniu: "), ordered));
        }

        // Reszta wzorów.
        formulas.AddRange(rest);
        // Nowy krok.
        var step = new SolutionStep(given.Number, given.Title, given.RuleId, given.Body, formulas, given.Snapshot, given.Highlights, given.Legend);
        // Nowe rozwiązanie.
        var solution = new Solution(Solution.Title, Solution.Method, Solution.Steps.SetItem(0, step), Solution.Result, Solution.Warnings, Solution.VerifiedBy);
        // Kopia.
        return this with { Solution = solution };
    }
}
