// Biblioteki: wzory, przekształcenia wzorów, zadania i rozwiązania.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The solution of „znajdź oryginał” in the words of the task (LDZ-039, docs/STYL.md §1): the function as it was typed
/// instead of its expanded form (in the data and in the checks), and the names of the task, Y(s) and y(t) instead of F(s)
/// and f(t).
/// </summary>
// Rozwiązanie z postacią i nazwami z zadania.
public static class OriginalNames
{
    /// <summary><paramref name="solution"/> with the typed function and the names of <paramref name="task"/>.</summary>
    // Podmienia postać funkcji i nazwy.
    public static Solution Apply(Solution solution, SFunctionTask task)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Nazwa transformaty.
        string image = task.Name.Length == 0 ? "F" : task.Name;
        // Nazwa oryginału.
        string original = task.OriginalName;
        // Inne nazwy niż F i f.
        bool rename = image != "F" || original != "f";
        // Postać rozwinięta, którą zastępuje wpisana.
        MathNode expanded = DisplayBuilder.FromRational(task.Function);
        // Nic do zmiany…
        if (!rename && (task.Given is null || task.Given.Equals(expanded)))
        {
            // …to samo rozwiązanie.
            return solution;
        }

        // Wzór: postać wpisana i nazwy.
        MathNode Node(MathNode node) => MathNodeMap.Map(node, part => part switch
        {
            // Postać rozwinięta → wpisana.
            _ when task.Given is { } given && part.Equals(expanded) => given,
            // f(t) → y(t).
            MathNode.Row { Items: [MathNode.Symbol { Letter: "f", Subscript: null }, MathNode.Group { Inner: MathNode.Symbol { Letter: "t" } } argument] } when rename => MathNode.RowOf(new MathNode.Symbol(original), argument),
            // F(s) → Y(s).
            MathNode.Row { Items: [MathNode.Symbol { Letter: "F", Subscript: null }, MathNode.Group { Inner: MathNode.Symbol { Letter: "s" } } argument] } when rename => MathNode.RowOf(new MathNode.Symbol(image), argument),
            // Inne bez zmian.
            _ => null,
        });
        // Tekst: f(t), f(0…) i F(s) z nazwami zadania.
        string Words(string text) => rename
            ? text.Replace("f(t)", original + "(t)", StringComparison.Ordinal).Replace("f(0", original + "(0", StringComparison.Ordinal).Replace("F(s)", image + "(s)", StringComparison.Ordinal)
            : text;
        // Fragment opisu.
        RichText.Segment Segment(RichText.Segment segment) => segment switch
        {
            // Zwykły tekst.
            RichText.TextSegment text => text with { Text = Words(text.Text) },
            // Pogrubiony tekst.
            RichText.StrongSegment strong => strong with { Text = Words(strong.Text) },
            // Wzór w tekście.
            RichText.MathSegment math => math with { Node = Node(math.Node) },
            // Odnośnik bez zmian.
            _ => segment,
        };
        // Kroki z nową postacią i nazwami.
        IEnumerable<SolutionStep> steps = solution.Steps.Select(step => new SolutionStep(step.Number, Words(step.Title), step.RuleId, new RichText([.. step.Body.Segments.Select(Segment)]), [.. step.Formulas.Select(Node)], step.Snapshot, step.Highlights, [.. step.Legend.Select(Node)], step.Kind, step.Verdict is null ? null : Words(step.Verdict)));
        // Rozwiązanie z nową postacią i nazwami.
        return new Solution(solution.Title, solution.Method, steps, Node(solution.Result), solution.Warnings.Select(Words), solution.VerifiedBy);
    }
}
