using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class MasonExplainerTests
{
    [Theory]
    [InlineData("07-*", "mason-07.txt")]
    [InlineData("15-*", "mason-15.txt")]
    public void Explain_Examples_MatchesApprovedText(string pattern, string approvedFile)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));
        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Solution solution = MasonExplainer.Explain(diagram, result);
        string text = SolutionTextWriter.Write(solution);

        Assert.Equal(
            ["Ścieżki w przód", "Pętle", "Pętle niestykające się", "Wyznacznik Δ", "Δk", "Wynik"],
            solution.Steps.Select(step => step.Title));
        Assert.All(solution.Steps, step => Assert.NotEmpty(step.RuleId));
        Assert.Contains(solution.Steps.SelectMany(step => step.Body.Segments), segment => segment is RichText.ReferenceSegment);
        Assert.Contains("Y/U", text);
        Assert.DoesNotContain("U/Y", text);
        Assert.Contains("Wynik:", text);
        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Approved", approvedFile));
        Assert.Equal(Normalize(expected), Normalize(text));
    }

    [Theory]
    [InlineData("01-*", 1)]
    [InlineData("09-*", 2)]
    public void Explain_ResultStep_ShowsFormulaWithValuesOnlyWhenBlocksHaveValues(string pattern, int formulas)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(examples, pattern + ".blok").Single()));

        Solution solution = MasonExplainer.Explain(diagram, MasonSolver.Solve(diagram, "U", "Y"));

        Assert.Equal(formulas, solution.Steps[^1].Formulas.Length);
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();
}
