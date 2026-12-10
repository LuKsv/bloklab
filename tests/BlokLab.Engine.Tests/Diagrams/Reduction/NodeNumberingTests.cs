using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class NodeNumberingTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static ReductionResult Solve(string pattern)
    {
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, pattern).Single()));
        DiagramExpectation pair = diagram.Expectations[0];
        return ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName);
    }

    [Fact]
    public void Solve_NumbersEverySumAndPickoff_WithOneSequenceFromTheLeft()
    {
        ReductionResult result = Solve("07-*.blok");

        Element[] nodes = [.. result.Steps[0].Before.Diagram.Elements.Where(element => element is SumElement or BranchElement)];
        Assert.NotEmpty(nodes);
        int[] numbers = [.. nodes.Select(node => Naming.NodeNumber(node.Name) ?? -1)];
        Assert.DoesNotContain(-1, numbers);
        Assert.Equal(Enumerable.Range(1, nodes.Length), numbers.Order());
        Assert.Equal(nodes.OrderBy(node => node.Position.X).ThenBy(node => node.Position.Y).Select(node => node.Name), nodes.OrderBy(node => Naming.NodeNumber(node.Name)).Select(node => node.Name));
    }

    [Fact]
    public void StepDescriptions_SayWezelWithTheNumber_NeverTheInternalName()
    {
        ReductionResult result = Solve("07-*.blok");

        string text = string.Join(' ', result.Steps.Select(step => step.Description.ToPlainText()));
        Assert.Contains("węzł", text, StringComparison.Ordinal);
        Assert.DoesNotContain(" w1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("S1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("P1", text, StringComparison.Ordinal);
    }

    [Fact]
    public void NodeNumber_ReadsOnlyWNumbers()
    {
        Assert.Equal(12, Naming.NodeNumber("w12"));
        Assert.Null(Naming.NodeNumber("S1"));
        Assert.Null(Naming.NodeNumber("w"));
        Assert.Null(Naming.NodeNumber("wx"));
    }
}
