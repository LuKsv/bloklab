using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The mechanical examples of examples/mechanika (MEC-009): every task of the notebook is solved from its text to the result, and
/// the results agree with the lines „# oczekiwane” (the transfer functions exactly and by the second method and the state equations,
/// the responses for numbers at several instants).
/// </summary>
public sealed class MechanicalExampleTests
{
    private static readonly Dictionary<string, double> Values = new(StringComparer.Ordinal)
    {
        ["k"] = 2,
        ["m"] = 1.5,
        ["b"] = 1,
        ["l"] = 3,
        ["h0"] = 4,
        ["x0"] = 2,
        ["F0"] = 5,
    };

    private static string Directory => RepositoryFiles.PathOf("examples/mechanika");

    public static TheoryData<string> Files => new(System.IO.Directory.EnumerateFiles(Directory, "*.mech").Select(Path.GetFileName).Order(StringComparer.Ordinal)!);

    private static Dictionary<string, string> Expected(string text) => text.Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.StartsWith("# oczekiwane ", StringComparison.Ordinal))
        .Select(line => line["# oczekiwane ".Length..].Split(" = ", 2))
        .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);

    private static string Key(string name, int index) => index == 0 ? $"{name}(" : $"{name}{index + 1}(";

    [Fact]
    public void ThereAreTheTasksOfTheNotebook() => Assert.Equal(10, Files.Count);

    [Theory]
    [MemberData(nameof(Files))]
    public void TheExample_IsSolved_AndTheResultsAreTheExpectedOnes(string file)
    {
        string text = File.ReadAllText(Path.Combine(Directory, file));
        Dictionary<string, string> expected = Expected(text);
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        Assert.StartsWith("# tytuł: ", text, StringComparison.Ordinal);

        MechanicalTransfer transfer = MechanicalTransfer.Of(task.System)!;
        for (int index = 0; index < task.System.Outputs.Length; index++)
        {
            Assert.Equal(BlockValues.Parse(expected[Key("G", index) + "s)"]), transfer.Outputs[index]);
        }

        Assert.Equal(transfer.Displacements, transfer.ByElimination());
        if (MechanicalStateSpace.Of(task.System) is { } space)
        {
            Assert.Equal(transfer.Outputs, Enumerable.Range(0, task.System.Outputs.Length).Select(row => space.Model.Transfer()[row, 0]));
        }

        TaskResult result = new MechanicalTaskType().Solve(text);
        Assert.True(result.Succeeded, string.Join("\n", result.Errors));
        Assert.Empty(result.Solutions[0].Warnings);
        Assert.DoesNotContain(result.Solutions[0].Steps, step => step.Kind == StepKind.Check && step.Verdict is { } verdict && verdict.Contains("błąd", StringComparison.Ordinal));
        if (task.Forcing is not null)
        {
            MechanicalResponse response = MechanicalResponse.Solve(task);
            for (int index = 0; index < task.System.Outputs.Length; index++)
            {
                if (expected.TryGetValue(Key("y", index) + "t)", out string? value))
                {
                    Assert.True(TimeExprParser.TryParse(value, out TimeExpr? function, out var error), error?.Message);
                    foreach (double t in new[] { 0.0, 0.3, 1, 2.5, 7 })
                    {
                        Assert.True(Math.Abs(TimeSamples.ValueAt(function, t, Values) - TimeSamples.ValueAt(response.Outputs[index], t, Values)) < 1e-9, $"{file}, wyjście {index + 1}, t = {t}");
                    }
                }
            }
        }
    }

    [Fact]
    public void EveryResponseHasAnExpectedLine()
    {
        foreach (string file in Files)
        {
            string text = File.ReadAllText(Path.Combine(Directory, file));
            Assert.Equal(text.Contains("(t) = ", StringComparison.Ordinal) && !text.Split('\n').Where(line => line.Contains("(t) = ", StringComparison.Ordinal)).All(line => line.StartsWith('#')), Expected(text).ContainsKey("y(t)"));
        }
    }
}
