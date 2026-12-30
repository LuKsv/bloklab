using System.Diagnostics;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The time of the whole model set (LWZ-010): every task of <c>examples/laplace</c> solved and checked by all the methods
/// in under 30 s, and every single task solved with its steps in under 1 s.
/// </summary>
[Trait("Category", "Perf")]
[Collection(PerfCollection.Name)]
public sealed class LaplaceSetPerformanceTests(ITestOutputHelper output)
{
#if DEBUG
    private const int DebugSlack = 2;
#else
    private const int DebugSlack = 1;
#endif

    private static string Folder => RepositoryFiles.PathOf("examples/laplace");

    private static List<(string File, FileTask Task)> AllTasks()
    {
        var tasks = new List<(string, FileTask)>();
        foreach (string name in LaplaceExampleFilesTests.Files().Select(row => row.Data))
        {
            Assert.True(TaskFileFormat.TryRead(File.ReadAllText(Path.Combine(Folder, name)), out TaskFile? file, out ParseError? error), error?.Message);
            tasks.AddRange(file.Tasks.Select(task => (name, task)));
        }

        return tasks;
    }

    // A transform and a convolution are checked by their own paths in the agreement test, not by the set solver.
    private static bool Solvable(FileTask task) => task.Task.Classification.Kind is not (LaplaceTaskKind.Forward or LaplaceTaskKind.Convolution);

    [Fact]
    public void TheWholeSet_WithAllMethods_TakesUnder30Seconds()
    {
        List<(string File, FileTask Task)> tasks = AllTasks();
        var checks = new LaplaceMethodsAgreementTests();
        Stopwatch stopwatch = Stopwatch.StartNew();

        foreach ((string file, FileTask task) in tasks.Where(item => Solvable(item.Task)))
        {
            SolvedSetTask solved = SetTaskSolver.Solve(task.Task);
            Assert.True(solved.Solution is not null, $"{file}, zadanie {task.Task.Number}: {solved.Error}");
        }

        foreach (string file in tasks.Select(item => item.File).Distinct(StringComparer.Ordinal))
        {
            checks.EveryModelTask_AllMethodsAgree(file);
        }

        stopwatch.Stop();
        int limit = 30 * DebugSlack;
        output.WriteLine($"{tasks.Count} zadań: {stopwatch.Elapsed.TotalSeconds:F1} s (limit {limit} s).");
        Assert.True(tasks.Count >= 100, $"Wzorców jest tylko {tasks.Count}.");
        Assert.True(stopwatch.Elapsed.TotalSeconds < limit, $"{tasks.Count} zadań trzema metodami trwało {stopwatch.Elapsed.TotalSeconds:F1} s; limit {limit} s.");
    }

    [Fact]
    public void EveryTask_IsSolvedUnderOneSecond()
    {
        var slow = new List<string>();
        foreach ((string file, FileTask task) in AllTasks().Where(item => Solvable(item.Task)))
        {
            // The first run warms up the code; the better of two runs is measured.
            TimeSpan best = TimeSpan.MaxValue;
            for (int run = 0; run < 2; run++)
            {
                Stopwatch stopwatch = Stopwatch.StartNew();
                _ = SetTaskSolver.Solve(task.Task);
                stopwatch.Stop();
                best = stopwatch.Elapsed < best ? stopwatch.Elapsed : best;
            }

            if (best.TotalMilliseconds >= 1000 * DebugSlack)
            {
                slow.Add($"{file}, zadanie {task.Task.Number}: {best.TotalMilliseconds:F0} ms ({task.Task.Text})");
            }
        }

        Assert.True(slow.Count == 0, string.Join('\n', slow));
    }
}
