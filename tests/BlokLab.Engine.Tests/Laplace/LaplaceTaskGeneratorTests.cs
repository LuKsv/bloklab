using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Generator;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The practice task generator (LWZ-007): the same seed gives the same task, and 500 tasks of every level are solved by the
/// three methods (as the model tasks in LWZ-006) with the result equal to the answer the task was built from.
/// </summary>
[Collection(PerfCollection.Name)]
public sealed class LaplaceTaskGeneratorTests
{
    private const int Count = 500;

    private static GeneratedLaplaceTask Task(int seed, LaplaceTaskLevel level) =>
        LaplaceTaskGenerator.Generate(seed, level, seed % 2 == 0 ? GeneratedTaskKind.Original : GeneratedTaskKind.Equation);

    [Theory]
    [InlineData(LaplaceTaskLevel.Easy)]
    [InlineData(LaplaceTaskLevel.Medium)]
    [InlineData(LaplaceTaskLevel.Hard)]
    public void TheSameSeed_GivesTheSameTask(LaplaceTaskLevel level)
    {
        foreach (int seed in new[] { 1, 2, 77, 12345 })
        {
            GeneratedLaplaceTask first = Task(seed, level);
            GeneratedLaplaceTask second = Task(seed, level);

            Assert.Equal(first.Text, second.Text);
            Assert.Equal(first.Answer.ToString(), second.Answer.ToString());
        }
    }

    [Fact]
    public void DifferentSeeds_GiveDifferentTasks()
    {
        int distinct = Enumerable.Range(0, 50).Select(seed => Task(seed, LaplaceTaskLevel.Medium).Text).Distinct().Count();

        Assert.True(distinct > 40, $"tylko {distinct} różnych zadań na 50");
    }

    [Theory]
    [InlineData(LaplaceTaskLevel.Easy)]
    [InlineData(LaplaceTaskLevel.Medium)]
    [InlineData(LaplaceTaskLevel.Hard)]
    public void FiveHundredTasks_AreSolvedConsistently_ByThreeMethods(LaplaceTaskLevel level)
    {
        var problems = new List<string>();
        for (int seed = 0; seed < Count; seed++)
        {
            GeneratedLaplaceTask task = Task(seed, level);
            string where = $"ziarno {seed}, {level} ({task.Text})";
            Assert.Equal(task.Kind == GeneratedTaskKind.Original ? LaplaceTaskKind.Inverse : LaplaceTaskKind.DifferentialEquation, TaskClassifier.Classify(task.Text).Kind);
            if (task.Kind == GeneratedTaskKind.Original)
            {
                problems.AddRange(LaplaceMethodsAgreementTests.Original(task.Text, where));
                SolvedSetTask solved = SetTaskSolver.Solve(new SetTask(1, task.Text, 0, task.Text.Length, null, TaskClassifier.Classify(task.Text)));
                if (solved.Solution is null)
                {
                    problems.Add($"{where}: {solved.Error}");
                }
            }
            else
            {
                problems.AddRange(LaplaceMethodsAgreementTests.Equation(task.Text, where));
                Assert.True(OdeParser.TryParse(task.Text, out OdeTask? ode, out ParseError? error), $"{where}: {error?.Message}");
                if (OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out OdeSolution? solution, out _)
                    && !LaplaceExampleFilesTests.TransformIsZero(TimeExpr.From(solution.Result) - task.Answer))
                {
                    problems.Add($"{where}: wynik {TimeExpr.From(solution.Result)}, zadanie zbudowane z {task.Answer}");
                }
            }

            if (task.Kind == GeneratedTaskKind.Original)
            {
                Assert.True(TaskSFunctionParser.TryParse(task.Text, out SFunctionTask? function, out _), where);
                if (function.Delay.IsZero && ResidueInverse.TrySolve(function.Function, out _, out _, out TimeExpr? original, out _)
                    && !LaplaceExampleFilesTests.TransformIsZero(original - task.Answer))
                {
                    problems.Add($"{where}: residua {original}, zadanie zbudowane z {task.Answer}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems.Take(20)));
    }

    [Fact]
    public void TheLevels_HaveTheirKindOfPoles()
    {
        Assert.All(Enumerable.Range(0, 40).Where(seed => seed % 2 == 0), seed => Assert.DoesNotContain(")^", Task(seed, LaplaceTaskLevel.Easy).Text, StringComparison.Ordinal));
        Assert.Contains(Enumerable.Range(0, 40).Where(seed => seed % 2 == 0), seed => Task(seed, LaplaceTaskLevel.Medium).Text.Contains(")^", StringComparison.Ordinal));
        Assert.Contains(Enumerable.Range(0, 40).Where(seed => seed % 2 == 0), seed => Task(seed, LaplaceTaskLevel.Hard).Text.Contains("e^(-", StringComparison.Ordinal));
        Assert.Contains(Enumerable.Range(0, 40).Where(seed => seed % 2 == 1), seed => Task(seed, LaplaceTaskLevel.Hard).Text.Contains("sin", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(LaplaceTaskLevel.Easy)]
    [InlineData(LaplaceTaskLevel.Medium)]
    [InlineData(LaplaceTaskLevel.Hard)]
    public void AThousandTasks_AreAllNice(LaplaceTaskLevel level)
    {
        string[] notNice = [.. Enumerable.Range(0, 1000).Select(seed => Task(seed, level)).Where(task => !LaplaceTaskGenerator.IsNice(task)).Select(task => $"{task.Seed}: {task.Text} → {task.Answer}")];

        Assert.True(notNice.Length == 0, string.Join('\n', notNice.Take(10)));
    }

    [Theory]
    [InlineData("F(s) = 51/(s + 1)", "51*e^(-t)")]
    [InlineData("F(s) = 1/(s + 1)", "1/51*e^(-t)")]
    [InlineData("x' + x = 0, x(0+) = 1/2", "1/2*e^(-t)")]
    [InlineData("F(s) = 1/(s + 1)", "e^(-t) + e^(-2t) + e^(-3t) + e^(-4t) + e^(-5t) + e^(-6t)")]
    [InlineData("F(s) = 1/(s + 60)", "e^(-60t)")]
    public void ATaskWithBigNumbers_OrAFractionInACondition_OrManyTerms_IsNotNice(string text, string answer)
    {
        Assert.True(TimeExprParser.TryParse(answer, out TimeExpr? result, out _));
        var task = new GeneratedLaplaceTask(0, LaplaceTaskLevel.Easy, text.StartsWith('F') ? GeneratedTaskKind.Original : GeneratedTaskKind.Equation, text, result);

        Assert.False(LaplaceTaskGenerator.IsNice(task));
    }

    [Fact]
    public void ANiceTask_IsNice()
    {
        Assert.True(TimeExprParser.TryParse("2e^(-t) - 3/2*e^(-2t)", out TimeExpr? result, out _));

        Assert.True(LaplaceTaskGenerator.IsNice(new GeneratedLaplaceTask(0, LaplaceTaskLevel.Easy, GeneratedTaskKind.Equation, "x'' + 3x' + 2x = 0, x(0+) = 1, x'(0+) = 1", result)));
    }
}
