// Atrybuty null; potem rozwiązania.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The solution of a differential equation as on the classes (LRR-019): the blocks in the order of docs/STYL.md §2
/// (Dane, Rozpiszemy każdy element po kolei, Równanie w s, X(s), Proste części, Transformata odwrotna, Wynik, Uwagi,
/// Sprawdzenie), the badge of the three methods (substitution, classical method, simulation) and the levels of detail.
/// </summary>
// Rozwiązanie równania różniczkowego w kolejności bloków z zajęć, z odznaką trzech metod.
public static class OdeExplainer
{
    /// <summary>The solution of <paramref name="task"/> with the steps of <paramref name="level"/>; the result and the badge do not depend on the level.</summary>
    // Rozwiązanie zadania na danym poziomie szczegółowości.
    public static bool TryExplain(OdeTask task, DetailLevel level, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Pełne rozwiązanie (wszystkie sprawdzenia)…
        if (!OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), DetailLevel.Detailed, out OdeSolution? full, out error))
        {
            // …nie wyszło.
            solution = null;
            // Porażka.
            return false;
        }

        // Kroki w kolejności bloków (stabilnie: w bloku kolejność solvera).
        SolutionStep[] ordered = [.. Ordered(full.Solution.Steps)];
        // Numery od 1.
        IEnumerable<SolutionStep> numbered = ordered.Select((step, i) => new SolutionStep(i + 1, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
        // Całe rozwiązanie.
        var whole = new Solution(full.Solution.Title, full.Solution.Method, numbered, full.Solution.Result, full.Solution.Warnings, full.Solution.VerifiedBy);
        // Niezgodne sprawdzenie widać zawsze (wtedy okno ukrywa wynik), inaczej przycięte do poziomu.
        solution = full with { Solution = whole.Steps.Any(step => step.Verdict?.StartsWith("niezgodne", StringComparison.Ordinal) == true) ? whole : SolutionDetail.Apply(whole, level) };
        // Sukces.
        return true;
    }

    /// <summary>The block of every step, in the order of the solution; a step of a block the solver does not name stays in the block before it.</summary>
    // Bloki kolejnych kroków.
    public static IReadOnlyList<OdeBlock> Blocks(IEnumerable<SolutionStep> steps)
    {
        // Kroki nie mogą być null.
        ArgumentNullException.ThrowIfNull(steps);
        // Wynik.
        List<OdeBlock> blocks = [];
        // Poprzedni blok.
        OdeBlock previous = OdeBlock.Given;
        // Dla każdego kroku…
        foreach (SolutionStep step in steps)
        {
            // …jego blok albo poprzedni.
            previous = BlockOf(step) ?? previous;
            // …zapisujemy.
            blocks.Add(previous);
        }

        // Wynik.
        return blocks;
    }

    /// <summary>The Polish name of a block, as in docs/STYL.md §2.</summary>
    // Nazwa bloku po polsku.
    public static string NameOf(OdeBlock block) => block switch
    {
        // Dane.
        OdeBlock.Given => "Dane",
        // Elementy.
        OdeBlock.Elements => "Rozpiszemy każdy element po kolei",
        // Równanie w s.
        OdeBlock.EquationInS => "Równanie w s",
        // X(s).
        OdeBlock.Transform => "X(s)",
        // Ułamki proste.
        OdeBlock.Fractions => "Proste części",
        // Odwrotna.
        OdeBlock.Inverse => "Transformata odwrotna",
        // Wynik.
        OdeBlock.Result => "Wynik",
        // Uwagi.
        OdeBlock.Notes => "Uwagi",
        // Sprawdzenie.
        _ => "Sprawdzenie",
    };

    // Kroki: tok rozwiązania, potem uwagi, potem sprawdzenia (główne pierwsze).
    private static IEnumerable<SolutionStep> Ordered(IEnumerable<SolutionStep> steps)
    {
        // Lista.
        SolutionStep[] all = [.. steps];
        // Tok rozwiązania.
        IEnumerable<SolutionStep> main = all.Where(step => BlockOf(step) is not (OdeBlock.Notes or OdeBlock.Check));
        // Uwagi.
        IEnumerable<SolutionStep> notes = all.Where(step => BlockOf(step) == OdeBlock.Notes);
        // Sprawdzenia.
        IEnumerable<SolutionStep> checks = all.Where(step => BlockOf(step) == OdeBlock.Check);
        // Razem.
        return main.Concat(notes).Concat(checks);
    }

    // Blok kroku po regule i rodzaju; null, gdy reguła nie wskazuje bloku.
    private static OdeBlock? BlockOf(SolutionStep step) => step switch
    {
        // Uwagi.
        { Kind: StepKind.Notes } => OdeBlock.Notes,
        // Sprawdzenia (także główne „sprawdzenie” zwykłego kroku).
        { Kind: StepKind.Check } => OdeBlock.Check,
        // Sprawdzenie zwykłym krokiem.
        _ when step.RuleId.StartsWith("sprawdzenie", StringComparison.Ordinal) => OdeBlock.Check,
        // Dane i porządkowanie.
        { RuleId: "dane" or "porzadek" } => OdeBlock.Given,
        // Elementy (W5, W6, rozdzielenie wymuszenia).
        { RuleId: "W5" or "W6" } => OdeBlock.Elements,
        // Równanie w s.
        { RuleId: "W1" or "rownanie.s" } => OdeBlock.EquationInS,
        // X(s).
        { RuleId: "algebra" } => OdeBlock.Transform,
        // Ułamki.
        { RuleId: "ulamki" } => OdeBlock.Fractions,
        // Odwrotna.
        { RuleId: "tablica" or "czesc" } => OdeBlock.Inverse,
        // Wynik.
        { RuleId: "wynik" } => OdeBlock.Result,
        // Inne: blok poprzedniego kroku.
        _ => null,
    };
}
