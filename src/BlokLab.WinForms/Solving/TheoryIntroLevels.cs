// Biblioteki: kompendium teorii i rozwiązania.
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The four levels of the introduction „Wstęp teoretyczny” in the window (LDZ-033): 0 „Same wzory”, 1 „Wzory z
/// wyjaśnieniem”, 2 „Z wyprowadzeniami”, 3 „Pełny” (the whole compendium); the intro of one solution or one shared by a set.
/// </summary>
// Poziomy wstępu teoretycznego (klasa statyczna).
public static class TheoryIntroLevels
{
    /// <summary>The number of levels.</summary>
    // Liczba poziomów.
    public const int Count = 4;

    /// <summary>The level of the window when nothing is remembered: „Wzory z wyjaśnieniem”.</summary>
    // Poziom domyślny.
    public const int Default = 1;

    /// <summary>The Polish name of level <paramref name="index"/>.</summary>
    // Nazwa poziomu.
    public static string NameOf(int index) => Clamp(index) switch
    {
        // Same wzory.
        0 => Ui.LaplaceTheoryFormulas,
        // Z wyjaśnieniem.
        1 => Ui.LaplaceTheoryExplained,
        // Z wyprowadzeniami.
        2 => Ui.LaplaceTheoryDerivations,
        // Pełny.
        _ => Ui.LaplaceTheoryFull,
    };

    /// <summary>A level within 0…3 (a damaged setting gives the nearest one).</summary>
    // Poziom w zakresie.
    public static int Clamp(int index) => Math.Clamp(index, 0, Count - 1);

    /// <summary>The introduction of <paramref name="solution"/> at level <paramref name="index"/>.</summary>
    // Wstęp do jednego rozwiązania.
    public static SolutionStep Intro(Solution solution, int index) => TheoryIntroBuilder.Intro(solution, LevelOf(index), full: Clamp(index) == Count - 1);

    /// <summary>
    /// One introduction shared by all <paramref name="solutions"/> (the PDF of a set „raz na początku”): the theory any of
    /// them used, each part once; null without solutions.
    /// </summary>
    // Wspólny wstęp dla kilku rozwiązań.
    public static SolutionStep? IntroOfAll(IReadOnlyList<Solution> solutions, int index)
    {
        // Rozwiązania nie mogą być null.
        ArgumentNullException.ThrowIfNull(solutions);
        // Brak rozwiązań: brak wstępu.
        if (solutions.Count == 0)
        {
            // Nic.
            return null;
        }

        // Jedno rozwiązanie ze wszystkimi krokami: wstęp zbiera to, czego użyto gdziekolwiek.
        var all = new Solution(Ui.LaplaceTheoryTitle, string.Empty, solutions.SelectMany(solution => solution.Steps.Where(step => step.Kind != StepKind.Theory)), solutions[0].Result);
        // Wstęp.
        return Intro(all, index);
    }

    // Poziom silnika dla poziomu okna (pełny wstęp z wyprowadzeniami).
    private static TheoryLevel LevelOf(int index) => Clamp(index) switch
    {
        // Same wzory.
        0 => TheoryLevel.Formulas,
        // Z wyjaśnieniem.
        1 => TheoryLevel.Explained,
        // Z wyprowadzeniami i pełny.
        _ => TheoryLevel.Derivations,
    };
}
