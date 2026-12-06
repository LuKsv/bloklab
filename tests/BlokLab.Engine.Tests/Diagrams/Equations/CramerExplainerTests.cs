using System.Xml.Linq;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class CramerExplainerTests
{
    [Theory]
    [InlineData("01-*")]
    [InlineData("06-*")]
    public void Explain_SystemsWithAtMostSixSignals_ShowsMatrixAndCramerRule(string pattern)
    {
        Diagram diagram = ParseExample(pattern);

        Solution solution = CramerExplainer.Explain(diagram, "U", "Y");

        SolutionStep step = Assert.Single(solution.Steps, item => item.RuleId == "cramer.matrix");
        Assert.Equal("Wzory Cramera", step.Title);
        Assert.Equal(5, step.Formulas.Length);
        Assert.All(step.Formulas.Take(4), formula => Assert.Contains(
            MathMLFormatter.Namespace + "mtable",
            XDocument.Parse(MathMLFormatter.Format(formula)).Descendants().Select(element => element.Name)));
        Assert.Contains("Y/U", UnicodeFormatter.Format(step.Formulas[4]));
        Assert.Equal(DisplayBuilder.FromRational(CramerSolver.Solve(diagram, "U", "Y")!), solution.Result);
        Assert.Contains(solution.Steps, item => item.RuleId == "cramer.result");
    }

    [Fact]
    public void Explain_SystemWithMoreThanSixSignals_OmitsLargeMatrixDisplay()
    {
        Diagram diagram = BlokScriptParser.Parse(CreateSevenSummingLoopDiagram());

        Solution solution = CramerExplainer.Explain(diagram, "U", "Y");

        Assert.DoesNotContain(solution.Steps, item => item.RuleId == "cramer.matrix");
        Assert.Contains(solution.Steps, item => item.RuleId == "cramer.result");
    }

    private static Diagram ParseExample(string pattern)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        return BlokScriptParser.Parse(File.ReadAllText(example));
    }

    private static string CreateSevenSummingLoopDiagram()
    {
        List<string> forward = ["U"];
        for (int index = 1; index <= 7; index++)
        {
            forward.Add($"S{index}");
            forward.Add($"G{index}");
        }

        forward.Add("P1");
        forward.Add("Y");
        List<string> lines = ["wejścia: U", "wyjścia: Y", string.Join(" -> ", forward)];
        for (int index = 1; index <= 7; index++)
        {
            lines.Add($"P1 -> H{index} -> -S{index}");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
