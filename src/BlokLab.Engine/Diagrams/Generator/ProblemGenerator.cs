// Przestrzenie nazw algebry, układu, przekształceń i grafu sygnałów.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw generatora zadań.
namespace BlokLab.Engine.Diagrams.Generator;

/// <summary>
/// Makes block-diagram practice tasks of a chosen level. Candidates come from <see cref="RandomDiagramGenerator"/> and are kept only
/// when the step-by-step reduction finishes by itself (no fallback to Mason's formula) and agrees with Mason, so every task has a full answer key.
/// The same level and seed always give the same task, also on a slow or busy computer: a candidate is limited by the number of
/// states of the search, not by the time.
/// </summary>
// Generator zadań do ćwiczeń; klasa statyczna.
public static class ProblemGenerator
{
    // Limit prób.
    private const int MaxAttempts = 400;
    // Nazwa wejścia.
    private const string Input = "U";
    // Nazwa wyjścia.
    private const string Output = "Y";
    // Limit stanów przeszukiwania: kandydat zbyt trudny jest odrzucany niezależnie od szybkości komputera.
    private const int SearchStates = 2_000;
    // Czas tylko jako bezpiecznik, znacznie powyżej czasu przeszukania tylu stanów.
    private const int SafetyMilliseconds = 30_000;

    /// <summary>The task for the level and seed.</summary>
    /// <exception cref="InvalidOperationException">No suitable diagram was found in the allowed number of attempts (should not happen).</exception>
    // Losuje zadanie danego poziomu (ze stałym ziarnem).
    public static GeneratedProblem Generate(ProblemLevel level, int seed)
    {
        // Generator z ziarnem.
        Random random = new(seed);
        // Reguły przesuwania.
        string[] moveRules = [.. ReductionEngine.MoveRules.Select(rule => rule.Id)];
        // Próby…
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            // …ustawienia…
            RandomDiagramOptions options = OptionsFor(level, random);
            // …losowy schemat…
            Diagram candidate = new RandomDiagramGenerator(random.Next(), options).Generate();
            // …wzór Masona…
            MasonResult mason = MasonSolver.Solve(candidate, Input, Output);
            // …osobliwy albo zero…
            if (mason.Result is null || mason.Result.IsZero)
            {
                // …dalej.
                continue;
            }

            // …klucz (przekształcenia)…
            ReductionResult key = ReductionEngine.Solve(candidate, Input, Output, new ReductionOptions { MaxStates = SearchStates, TimeLimitMilliseconds = SafetyMilliseconds });
            // …niepełny albo inny niż Mason…
            if (!key.IsComplete || key.UsedMasonFallback || key.Transfer != mason.Result)
            {
                // …dalej.
                continue;
            }

            // …czy klucz przesuwa węzły…
            bool movesNodes = key.Steps.Any(step => moveRules.Contains(step.RuleId));
            // …nie pasuje do poziomu…
            if (movesNodes != (level == ProblemLevel.Hard))
            {
                // …dalej.
                continue;
            }

            // …zadanie.
            return new GeneratedProblem(level, seed, AutoLayout.Arrange(candidate), Input, Output, mason.Result, key);
        }

        // Nie udało się: błąd.
        throw new InvalidOperationException($"Nie udało się wylosować zadania poziomu {level} dla ziarna {seed}.");
    }

    // Ustawienia zależne od poziomu.
    private static RandomDiagramOptions OptionsFor(ProblemLevel level, Random random) => level switch
    {
        // Łatwy.
        ProblemLevel.Easy => new RandomDiagramOptions(random.Next(2, 4), 1, 0),
        // Średni.
        ProblemLevel.Medium => new RandomDiagramOptions(random.Next(3, 5), 2, 0),
        // Trudny.
        _ => new RandomDiagramOptions(random.Next(4, 6), random.Next(2, 4), 1),
    };
}
