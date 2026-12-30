using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Generator;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Generator;

public class ProblemGeneratorTests
{
    [Theory]
    [InlineData(ProblemLevel.Easy)]
    [InlineData(ProblemLevel.Medium)]
    [InlineData(ProblemLevel.Hard)]
    public void HundredTasksOfALevel_SolveWithoutTheFallback_AndAgreeWithMason(ProblemLevel level)
    {
        GeneratedProblem[] problems = new GeneratedProblem[100];
        Parallel.For(0, problems.Length, index => problems[index] = ProblemGenerator.Generate(level, 1000 + index));

        for (int index = 0; index < problems.Length; index++)
        {
            GeneratedProblem problem = problems[index];
            string where = $"{level}, ziarno {1000 + index}:\n{BlokScriptPrinter.Print(problem.Diagram)}";
            Assert.True(problem.Key.IsComplete && !problem.Key.UsedMasonFallback, where);
            Assert.Equal(MasonSolver.Solve(problem.Diagram, problem.InputName, problem.OutputName).Result, problem.Answer);
            Assert.Equal(problem.Answer, problem.Key.Transfer);
            Assert.NotEmpty(problem.Key.Steps);
        }
    }

    [Fact]
    public void TheLevelsDifferInSizeAndHardOnesMoveNodes()
    {
        GeneratedProblem[] easy = [.. Enumerable.Range(0, 20).Select(seed => ProblemGenerator.Generate(ProblemLevel.Easy, seed))];
        GeneratedProblem[] hard = [.. Enumerable.Range(0, 20).Select(seed => ProblemGenerator.Generate(ProblemLevel.Hard, seed))];
        string[] moves = [.. BlokLab.Engine.Diagrams.Reduction.ReductionEngine.MoveRules.Select(rule => rule.Id)];

        Assert.All(easy, problem => Assert.Single(problem.Diagram.Elements.OfType<SumElement>()));
        Assert.All(easy, problem => Assert.DoesNotContain(problem.Key.Steps, step => moves.Contains(step.RuleId)));
        Assert.All(hard, problem => Assert.Contains(problem.Key.Steps, step => moves.Contains(step.RuleId)));
        Assert.True(hard.Average(problem => problem.Diagram.Elements.Length) > easy.Average(problem => problem.Diagram.Elements.Length));
    }

    [Fact]
    public void TheSameLevelAndSeed_GiveTheSameTask()
    {
        GeneratedProblem first = ProblemGenerator.Generate(ProblemLevel.Medium, 77);
        GeneratedProblem second = ProblemGenerator.Generate(ProblemLevel.Medium, 77);

        Assert.Equal(BlokScriptPrinter.Print(first.Diagram), BlokScriptPrinter.Print(second.Diagram));
        Assert.Equal(first.Answer, second.Answer);
        Assert.NotEqual(BlokScriptPrinter.Print(first.Diagram), BlokScriptPrinter.Print(ProblemGenerator.Generate(ProblemLevel.Medium, 78).Diagram));
    }

    [Fact]
    public void TheSameSeed_GivesTheSameTask_AlsoWhenTheComputerIsBusy()
    {
        foreach ((ProblemLevel level, int seed) in new[] { (ProblemLevel.Hard, 51), (ProblemLevel.Medium, 77), (ProblemLevel.Hard, 5) })
        {
            string[] tasks = new string[6];
            Parallel.For(0, tasks.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, index => tasks[index] = BlokScriptPrinter.Print(ProblemGenerator.Generate(level, seed).Diagram));

            Assert.Single(tasks.Distinct(StringComparer.Ordinal));
        }
    }

    [Fact]
    public void TheLayoutKeepsTheNamesAndTheStructure()
    {
        GeneratedProblem problem = ProblemGenerator.Generate(ProblemLevel.Hard, 5);

        Assert.Equal("U", problem.InputName);
        Assert.Equal("Y", problem.OutputName);
        Assert.NotNull(problem.Diagram.FindByName("U"));
        Assert.NotNull(problem.Diagram.FindByName("Y"));
        Assert.Equal(problem.Answer, MasonSolver.Solve(problem.Diagram, "U", "Y").Result);
    }
}
