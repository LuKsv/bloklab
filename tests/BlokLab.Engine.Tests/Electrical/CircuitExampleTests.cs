using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>
/// The circuit examples of examples/obwody (ELE-014): every file is solved from its text to the result, and the results agree with
/// the lines „# oczekiwane” (the transfer function exactly and by a second method, the responses for numbers at several instants).
/// </summary>
public sealed class CircuitExampleTests
{
    private static readonly Dictionary<string, double> Values = new(StringComparer.Ordinal)
    {
        ["R"] = 2,
        ["C"] = 1.5,
        ["L"] = 5,
        ["u0"] = 4,
        ["R1"] = 2,
        ["R2"] = 3,
        ["C1"] = 0.5,
        ["C2"] = 0.25,
    };

    private static string Directory => RepositoryFiles.PathOf("examples/obwody");

    public static TheoryData<string> Files => new(System.IO.Directory.EnumerateFiles(Directory, "*.obw").Select(Path.GetFileName).Order(StringComparer.Ordinal)!);

    private static CircuitTask Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    private static Dictionary<string, string> Expected(string text) => text.Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.StartsWith("# oczekiwane ", StringComparison.Ordinal))
        .Select(line => line["# oczekiwane ".Length..].Split(" = ", 2))
        .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);

    private static void AssertSameInTime(string expected, TimeExpr actual, string file)
    {
        Assert.True(TimeExprParser.TryParse(expected, out TimeExpr? function, out var error), error?.Message);
        foreach (double t in new[] { 0.0, 0.3, 1, 2.5, 7 })
        {
            Assert.True(Math.Abs(TimeSamples.ValueAt(function, t, Values) - TimeSamples.ValueAt(actual, t, Values)) < 1e-9, $"{file}, t = {t}");
        }
    }

    [Fact]
    public void ThereAreTheFourTasksOfTheSet_AndTenMoreCircuits() => Assert.Equal(14, Files.Count);

    [Theory]
    [MemberData(nameof(Files))]
    public void TheExample_IsSolved_AndTheResultsAreTheExpectedOnes(string file)
    {
        string text = File.ReadAllText(Path.Combine(Directory, file));
        Dictionary<string, string> expected = Expected(text);
        CircuitTask task = Parse(text);

        RationalFunction transfer = CircuitTransfer.Compute(task.Circuit);
        Assert.Equal(BlockValues.Parse(expected["G(s)"]), transfer);
        if (CircuitTransfer.ByDivider(task.Circuit) is { } divider)
        {
            Assert.Equal(transfer, divider);
        }

        if (task.Circuit.Parts.Any(part => part is CapacitorPart or InductorPart) && !task.Circuit.Parts.Any(part => part is CurrentSourcePart))
        {
            Assert.Equal(transfer, CircuitStateSpace.Of(task.Circuit).Model.Transfer()[0, 0]);
        }

        Solution solution = CircuitSolutionBuilder.Build(task);
        Assert.NotEmpty(solution.Steps);
        Assert.Empty(solution.Warnings);
        if (expected.TryGetValue("y(t)", out string? response))
        {
            CircuitResponse answer = CircuitResponse.Solve(task);
            AssertSameInTime(response, answer.Output, file);
            Assert.Contains(answer.Solution.Steps, step => step.Kind == StepKind.Check && step.Verdict == "Wynik spełnia równanie i warunki początkowe.");
            foreach ((string name, string value) in expected.Where(pair => pair.Key.StartsWith("u_", StringComparison.Ordinal)))
            {
                AssertSameInTime(value, answer.Voltages[name[2..name.IndexOf('(', StringComparison.Ordinal)]], file);
            }
        }
    }
}
