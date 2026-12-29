using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The set of the user (LWE-012): <c>examples/laplace/zestaw-1.zad</c> has the six tasks in four notations (as on the sheet,
/// primes, Leibniz, exp); every notation gives the same model as the first one.
/// </summary>
public sealed class ZadSetNotationTests
{
    // Read as a .zad file, so the lines „oczekiwane” (LWZ-002) are not a part of the tasks.
    private static IReadOnlyList<SetTask> Tasks()
    {
        Assert.True(TaskFileFormat.TryRead(File.ReadAllText(RepositoryFiles.PathOf("examples/laplace/zestaw-1.zad")), out TaskFile? file, out var error), error?.Message);
        return [.. file.Tasks.Select(task => task.Task)];
    }

    [Fact]
    public void TheFile_HasSixTasksInFourNotations()
    {
        IReadOnlyList<SetTask> tasks = Tasks();

        Assert.Equal(24, tasks.Count);
        Assert.Equal(Enumerable.Repeat(Enumerable.Range(1, 6), 4).SelectMany(numbers => numbers), tasks.Select(task => task.Number));
    }

    [Fact]
    public void EveryTask_HasTheKindOfTheSheet()
    {
        LaplaceTaskKind[] kinds = [LaplaceTaskKind.Inverse, LaplaceTaskKind.Inverse, .. Enumerable.Repeat(LaplaceTaskKind.DifferentialEquation, 4)];

        Assert.All(Tasks(), task => Assert.Equal(kinds[task.Number - 1], task.Classification.Kind));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheOriginalTasks_GiveTheSameFunction_InEveryNotation(int number)
    {
        SFunctionTask[] models = [.. Tasks().Where(task => task.Number == number).Select(task => ParseS(task.Text))];

        Assert.All(models, model => Assert.Equal((models[0].Name, models[0].Function, models[0].Delay), (model.Name, model.Function, model.Delay)));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void TheEquations_GiveTheSameModel_InEveryNotation(int number)
    {
        OdeTask[] models = [.. Tasks().Where(task => task.Number == number).Select(task => ParseOde(task.Text))];
        OdeTask first = models[0];

        Assert.All(models, model =>
        {
            Assert.Equal(first.Equation.Unknown, model.Equation.Unknown);
            Assert.Equal(first.Equation.Coefficients, model.Equation.Coefficients);
            Assert.Equal(first.Equation.Forcing, model.Equation.Forcing);
            Assert.Equal(first.Conditions, model.Conditions);
            Assert.Equal(first.Instant, model.Instant);
        });
    }

    private static SFunctionTask ParseS(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out var error), $"{text}: {error?.Message}");
        return task;
    }

    private static OdeTask ParseOde(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), $"{text}: {error?.Message}");
        return task;
    }
}
