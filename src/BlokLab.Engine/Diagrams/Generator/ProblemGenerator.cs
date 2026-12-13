using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Generator;

/// <summary>
/// Makes block-diagram practice tasks of a chosen level. Candidates come from <see cref="RandomDiagramGenerator"/> and are kept only
/// when the step-by-step reduction finishes by itself (no fallback to Mason's formula) and agrees with Mason, so every task has a full answer key.
/// The same level and seed always give the same task.
/// </summary>
public static class ProblemGenerator
{
    private const int MaxAttempts = 400;
    private const string Input = "U";
    private const string Output = "Y";

    /// <summary>The task for the level and seed.</summary>
    /// <exception cref="InvalidOperationException">No suitable diagram was found in the allowed number of attempts (should not happen).</exception>
    public static GeneratedProblem Generate(ProblemLevel level, int seed)
    {
        Random random = new(seed);
        string[] moveRules = [.. ReductionEngine.MoveRules.Select(rule => rule.Id)];
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            RandomDiagramOptions options = OptionsFor(level, random);
            Diagram candidate = new RandomDiagramGenerator(random.Next(), options).Generate();
            MasonResult mason = MasonSolver.Solve(candidate, Input, Output);
            if (mason.Result is null || mason.Result.IsZero)
            {
                continue;
            }

            ReductionResult key = ReductionEngine.Solve(candidate, Input, Output, new ReductionOptions { TimeLimitMilliseconds = 300 });
            if (!key.IsComplete || key.UsedMasonFallback || key.Transfer != mason.Result)
            {
                continue;
            }

            bool movesNodes = key.Steps.Any(step => moveRules.Contains(step.RuleId));
            if (movesNodes != (level == ProblemLevel.Hard))
            {
                continue;
            }

            return new GeneratedProblem(level, seed, AutoLayout.Arrange(candidate), Input, Output, mason.Result, key);
        }

        throw new InvalidOperationException($"Nie udało się wylosować zadania poziomu {level} dla ziarna {seed}.");
    }

    private static RandomDiagramOptions OptionsFor(ProblemLevel level, Random random) => level switch
    {
        ProblemLevel.Easy => new RandomDiagramOptions(random.Next(2, 4), 1, 0),
        ProblemLevel.Medium => new RandomDiagramOptions(random.Next(3, 5), 2, 0),
        _ => new RandomDiagramOptions(random.Next(4, 6), random.Next(2, 4), 1),
    };
}
