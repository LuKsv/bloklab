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

    // „Znajdź transformatę” (LWZ-005): every term by the table and the properties (PropertyTransform), compared with the
    // expected F(s) read as a sum of parts R(s)·e^(−τs), delay by delay.
    private static IEnumerable<string> CheckForward(FileTask task, string where)
    {
        Assert.True(TimeExprParser.TryParse(task.Task.Text, out TimeExpr? function, out _, out ParseError? error), $"{where}: {error?.Message}");
        var program = new List<DelayedImage>();
        foreach (TimeExprTerm term in function.Terms)
        {
            Assert.True(PropertyTransform.TryTransform(term, out TermTransform? transform), $"{where}: brak transformaty składnika {term}.");
            program.Add(transform.Image);
        }

        foreach (string line in task.Expected)
        {
            int equals = line.IndexOf('=', StringComparison.Ordinal);
            Assert.True(equals > 0 && line[..equals].TrimEnd().EndsWith("(s)", StringComparison.Ordinal), $"{where}: linia „oczekiwane: {line}” powinna mieć postać „F(s) = …”.");
            List<DelayedImage> expected = ImagesOf(line[(equals + 1)..], where);
            if (!SameImages(program, expected))
            {
                yield return $"{where}: oczekiwane {line}, program dał {string.Join(" + ", program.Select(image => $"({image.Function})·e^(−{image.Delay}s)"))}";
            }
        }
    }

    // „Oblicz splot” (LWZ-005): f ∗ g from the integral and by the transform (W9); both must equal the expected f(t).
    private static IEnumerable<string> CheckConvolution(FileTask task, string where)
    {
        string text = task.Task.Text;
        int equals = text.IndexOf('=', StringComparison.Ordinal);
        string[] factors = text[(equals + 1)..].Split('∗');
        Assert.True(factors.Length == 2, $"{where}: splot to dwie funkcje połączone znakiem ∗.");
        TimeExpr f = Parse(factors[0].Trim(), where);
        TimeExpr g = Parse(factors[1].Trim(), where);
        TimeExpr? integral = Convolution.TryOf(f, g);
        Assert.True(integral is not null, $"{where}: splotu nie da się policzyć z całki.");
        Assert.True(Convolution.TryByTransform(f, g, out TimeExpr? byTransform), $"{where}: splotu nie da się policzyć przez transformatę.");
        foreach (string line in task.Expected)
        {
            TimeExpr expected = Parse(line[(line.IndexOf('=', StringComparison.Ordinal) + 1)..].Trim(), where);
            if (!TransformIsZero(integral - expected) || !TransformIsZero(byTransform - expected))
            {
                yield return $"{where}: oczekiwane {expected}, z całki {integral}, przez transformatę {byTransform}";
            }
        }
    }

    // The parts of „R₁(s) ± R₂(s)·e^(−τs) ± …”: split at the signs outside parentheses, each part read as an image with its delay.
    private static List<DelayedImage> ImagesOf(string text, string where)
    {
        var parts = new List<DelayedImage>();
        int depth = 0;
        int from = 0;
        for (int i = 0; i <= text.Length; i++)
        {
            char c = i < text.Length ? text[i] : '+';
            depth += c == '(' ? 1 : c == ')' ? -1 : 0;
            if (depth == 0 && c is '+' or '-' && text[from..i].Trim().Length > 0)
            {
                string part = text[from..i].Trim();
                bool negative = part.StartsWith('-');
                Assert.True(TaskSFunctionParser.TryParse("F(s) = " + part.TrimStart('+', '-').Trim(), out SFunctionTask? image, out ParseError? error), $"{where}: „{part}”: {error?.Message}");
                parts.Add(new DelayedImage(negative ? -image.Function : image.Function, image.Delay));
                from = i;
            }
        }

        return parts;
    }

    // The same sum of delayed images: for every delay the functions add up to the same F(s).
    private static bool SameImages(IEnumerable<DelayedImage> left, IEnumerable<DelayedImage> right)
    {
        var sums = new Dictionary<Algebra.BigRational, Algebra.RationalFunction>();
        foreach ((DelayedImage image, int sign) in left.Select(image => (image, 1)).Concat(right.Select(image => (image, -1))))
        {
            Algebra.RationalFunction value = sign > 0 ? image.Function : -image.Function;
            sums[image.Delay] = sums.TryGetValue(image.Delay, out Algebra.RationalFunction? sum) ? sum + value : value;
        }

        return sums.Values.All(sum => Surds.Reduce(sum).IsZero);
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
            if (task.Task.Classification.Kind == LaplaceTaskKind.Forward)
            {
                problems.AddRange(CheckForward(task, where));
                continue;
            }

            if (task.Task.Classification.Kind == LaplaceTaskKind.Convolution)
            {
                problems.AddRange(CheckConvolution(task, where));
                continue;
            }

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
    public void TheTransforms_AreFifteenForwardTasksAndEightConvolutions()
    {
        TaskFile file = Read("05-transformaty-sploty.zad");

        Assert.Equal(15, file.Tasks.Count(task => task.Task.Classification.Kind == LaplaceTaskKind.Forward));
        Assert.Equal(8, file.Tasks.Count(task => task.Task.Classification.Kind == LaplaceTaskKind.Convolution));
        Assert.All(file.Tasks, task => Assert.Single(task.Expected));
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
