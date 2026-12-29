using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The collective test of the model tasks (LWZ-001): every <c>examples/laplace/*.zad</c> file is read, every task is
/// solved and its result is compared with each line <c>oczekiwane: f(t) = …</c> by equivalence: the Laplace transform of
/// the difference is zero (not by the text). A task without such a line (zestaw-1.zad before LWZ-002) must still be solved.
/// </summary>
public sealed class LaplaceExampleFilesTests
{
    private static string Folder => RepositoryFiles.PathOf("examples/laplace");

    public static TheoryData<string> Files() => [.. Directory.GetFiles(Folder, "*.zad").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

    private static TaskFile Read(string name)
    {
        Assert.True(TaskFileFormat.TryRead(File.ReadAllText(Path.Combine(Folder, name)), out TaskFile? file, out ParseError? error), $"{name}: {error?.Message}");
        return file;
    }

    private static TimeExpr Parse(string text, string where)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), $"{where}: „{text}”: {error?.Message}");
        return function;
    }

    // The result of the program as a function of time; for a system, the original of the unknown <paramref name="name"/>.
    private static TimeExpr ResultOf(SetTask task, SolvedSetTask solved, string name, string where)
    {
        Assert.True(solved.Solution is not null, $"{where}: {solved.Error}");
        // A delayed input (1(t − τ)) is only in the text of the result, by intervals.
        if (solved.Equation is { } equation && OdeParser.TryParse(task.Text, out OdeTask? ode, out _) && ode.Equation.Shifted.IsEmpty)
        {
            return TimeExpr.From(equation.Result);
        }

        if (task.Classification.Kind == LaplaceTaskKind.EquationSystem)
        {
            Assert.True(OdeParser.TryParseSystem(task.Text, out OdeSystem? system, out _), where);
            Assert.True(OdeSystemSolver.TrySolve(system, out _, out var originals, out string? error), $"{where}: {error}");
            return Assert.Single(originals, original => original.Unknown == name).Original;
        }

        return Parse(TextFormatter.Format(Assert.IsType<MathNode.Equation>(solved.Solution.Result).Sides[^1]), where);
    }

    /// <summary>True when the transform of <paramref name="difference"/> is zero, so the two functions are the same for t &gt; 0.</summary>
    internal static bool TransformIsZero(TimeExpr difference)
    {
        if (difference.IsZero)
        {
            return true;
        }

        return ForwardTransform.TryMatch(difference, out var matches, out _) && ForwardTransform.Sum(matches).All(image => image.Function.IsZero);
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryTask_GivesTheExpectedResult(string name)
    {
        TaskFile file = Read(name);
        var problems = new List<string>();

        foreach (FileTask task in file.Tasks)
        {
            string where = $"{name}, zadanie {task.Task.Number}";
            SolvedSetTask solved = SetTaskSolver.Solve(task.Task);
            Assert.True(solved.Solution is not null, $"{where}: {solved.Error}");
            foreach (string line in task.Expected)
            {
                int equals = line.IndexOf('=', StringComparison.Ordinal);
                string left = equals > 0 ? line[..equals].TrimEnd() : "";
                Assert.True(left.EndsWith("(t)", StringComparison.Ordinal), $"{where}: linia „oczekiwane: {line}” powinna mieć postać „f(t) = …”.");
                TimeExpr result = ResultOf(task.Task, solved, left[..^3].Trim(), where);
                TimeExpr expected = Parse(line[(equals + 1)..].Trim(), where);
                if (!TransformIsZero(result - expected))
                {
                    problems.Add($"{where}: oczekiwane {expected}, program dał {result}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    [Fact]
    public void TheFirstFile_HasEveryTaskWithAnExpectedResult()
    {
        TaskFile file = Read("01-podstawowe.zad");

        Assert.Equal(8, file.Tasks.Length);
        Assert.All(file.Tasks, task => Assert.Single(task.Expected));
    }

    [Fact]
    public void TheOriginals_AreFortyInverseTasks_EachWithAResult()
    {
        TaskFile file = Read("03-oryginaly.zad");

        Assert.Equal(40, file.Tasks.Length);
        Assert.All(file.Tasks, task => Assert.Equal(LaplaceTaskKind.Inverse, task.Task.Classification.Kind));
        Assert.All(file.Tasks, task => Assert.Single(task.Expected));
    }

    [Fact]
    public void TheEquations_AreFortyEquationsAndSixSystems()
    {
        TaskFile file = Read("04-rownania.zad");

        Assert.Equal(40, file.Tasks.Count(task => task.Task.Classification.Kind == LaplaceTaskKind.DifferentialEquation));
        Assert.Equal(6, file.Tasks.Count(task => task.Task.Classification.Kind == LaplaceTaskKind.EquationSystem));
        Assert.All(file.Tasks, task => Assert.NotEmpty(task.Expected));
    }

    [Fact]
    public void TheComparison_IsByEquivalence_NotByText()
    {
        TimeExpr folded = Parse("2e^(-2t)·(1 + 4t)", "test");
        TimeExpr expanded = Parse("2e^(-2t) + 8t·e^(-2t)", "test");
        TimeExpr other = Parse("2e^(-2t) + 7t·e^(-2t)", "test");

        Assert.True(TransformIsZero(folded - expanded));
        Assert.False(TransformIsZero(folded - other));
    }
}
