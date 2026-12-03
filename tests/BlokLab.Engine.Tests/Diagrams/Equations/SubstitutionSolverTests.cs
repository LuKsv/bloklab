using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class SubstitutionSolverTests
{
    [Theory]
    [InlineData("01-*", new[] { "Równania sygnałów", "Podstawienie E1", "Wynik" })]
    [InlineData("06-*", new[] { "Równania sygnałów", "Podstawienie E2", "Podstawienie E1", "Wynik" })]
    public void Solve_Examples_MatchesApprovedTextAndIndependentSolvers(string pattern, string[] expectedSteps)
    {
        Diagram diagram = ParseExample(pattern);
        Solution solution = SubstitutionSolver.Solve(diagram, "U", "Y");
        string text = SolutionTextWriter.Write(solution);
        string approvedPath = Path.Combine(AppContext.BaseDirectory, "Approved", $"substitution-{pattern[..2]}.txt");
        string expected = File.ReadAllText(approvedPath);

        Assert.Equal(Normalize(expected), Normalize(text));
        Assert.Equal(DisplayBuilder.FromRational(MasonSolver.Solve(diagram, "U", "Y").Result!), solution.Result);
        Assert.Equal(DisplayBuilder.FromRational(CramerSolver.Solve(diagram, "U", "Y")!), solution.Result);
        Assert.Equal(expectedSteps, solution.Steps.Select(step => step.Title));
        Assert.All(solution.Steps, step => Assert.NotEmpty(step.RuleId));
    }

    [Theory]
    [InlineData("04-*")]
    [InlineData("07-*")]
    public void Solve_FeedbackExamples_MatchesMason(string pattern)
    {
        Diagram diagram = ParseExample(pattern);

        Solution solution = SubstitutionSolver.Solve(diagram, "U", "Y");
        MasonResult mason = MasonSolver.Solve(diagram, "U", "Y");

        Assert.Equal(DisplayBuilder.FromRational(mason.Result!), solution.Result);
    }

    [Fact]
    public void Solve_MatchesMason_ForEveryPairInAllExamples()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        foreach (string path in Directory.EnumerateFiles(examples, "*.blok").Order(StringComparer.Ordinal))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
            foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
            {
                Solution solution = SubstitutionSolver.Solve(diagram, mason.InputName, mason.OutputName);
                MathNode expected = mason.Result is null
                    ? new MathNode.Text("Układ osobliwy")
                    : DisplayBuilder.FromRational(mason.ValueSubstitutedResult!);
                Assert.Equal(expected, solution.Result);
            }
        }
    }

    private static Diagram ParseExample(string pattern)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        return BlokScriptParser.Parse(File.ReadAllText(example));
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();
}
