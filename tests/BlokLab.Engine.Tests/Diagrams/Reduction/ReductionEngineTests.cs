using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionEngineTests
{
    private static Diagram Example(string file) =>
        BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file)));

    private static void AssertSolved(string file)
    {
        Diagram diagram = Example(file);
        InputElement input = diagram.Elements.OfType<InputElement>().First();
        OutputElement output = diagram.Elements.OfType<OutputElement>().First();

        ReductionResult result = ReductionEngine.Solve(diagram, input.Name, output.Name);

        Assert.True(result.IsComplete, file);
        Assert.Single(result.Final.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(MasonSolver.Solve(diagram, input.Name, output.Name).Result, result.Transfer);
        foreach (ReductionStep step in result.Steps)
        {
            Assert.Equal(step.Before.TransferFunction(input.Name, output.Name), step.After.TransferFunction(input.Name, output.Name));
        }
    }

    [Fact]
    public void Example01_EndsInOneBlock() => AssertSolved("01-pojedyncza-petla.blok");

    [Fact]
    public void Example03_EndsInOneBlock() => AssertSolved("03-petle-zagniezdzone.blok");

    [Fact]
    public void Steps_EndWithTheFeedback_AndEachHasADescription()
    {
        ReductionResult result = ReductionEngine.Solve(Example("01-pojedyncza-petla.blok"), "U", "Y");

        Assert.Equal("feedback", result.Steps[^1].RuleId);
        Assert.All(result.Steps, step => Assert.False(string.IsNullOrWhiteSpace(step.Description.ToPlainText())));
    }

    [Fact]
    public void SameDiagram_GivesTheSameSteps()
    {
        Diagram diagram = Example("03-petle-zagniezdzone.blok");

        string[] a = [.. ReductionEngine.Solve(diagram, "U", "Y").Steps.Select(s => s.RuleId + ":" + string.Join(',', s.ElementIds))];
        string[] b = [.. ReductionEngine.Solve(diagram, "U", "Y").Steps.Select(s => s.RuleId + ":" + string.Join(',', s.ElementIds))];

        Assert.Equal(a, b);
    }

    [Fact]
    public void InterlockedLoops_StopWithoutCompletion()
    {
        Diagram diagram = Example("07-ogata-zazebione.blok");

        ReductionResult result = ReductionEngine.Solve(diagram, "U", "Y");

        Assert.False(result.IsComplete);
        Assert.Null(result.Transfer);
    }

    [Fact]
    public void DiagramThatStartsUntidy_GetsACleanupStepFirst()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> Y\n");

        ReductionResult result = ReductionEngine.Solve(diagram, "U", "Y");

        Assert.Equal("cleanup", result.Steps[0].RuleId);
        Assert.True(result.IsComplete);
    }

    private static void AssertPairs(string file)
    {
        Diagram diagram = Example(file);
        Assert.NotEmpty(diagram.Expectations);
        foreach (DiagramExpectation expected in diagram.Expectations)
        {
            ReductionResult result = ReductionEngine.Solve(diagram, expected.InputName, expected.OutputName, new ReductionOptions { ExactCheck = true });

            Assert.True(result.IsComplete, $"{file} {expected.OutputName}/{expected.InputName}");
            Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected.Expression), result.Transfer!), $"{file} {expected.OutputName}/{expected.InputName}");
        }
    }

    [Fact]
    public void Example06_BothPairs_MatchTheExpectation() => AssertPairs("06-zaklocenie.blok");

    [Fact]
    public void Example14_AllFourPairs_MatchTheExpectation() => AssertPairs("14-zaklocenie-i-uchyb.blok");

    [Fact]
    public void Superposition_IsTheFirstStep_AndSaysWhatIsZero()
    {
        ReductionResult result = ReductionEngine.Solve(Example("06-zaklocenie.blok"), "U", "Y");

        ReductionStep first = result.Steps[0];
        Assert.Equal("superposition", first.RuleId);
        Assert.Contains("Przyjmujemy Z = 0 (zasada superpozycji)", first.Description.ToPlainText(), StringComparison.Ordinal);
        Assert.DoesNotContain(first.After.Diagram.Elements, e => e.Name == "Z");
        Assert.NotEmpty(first.Highlights.Removed);
    }

    [Fact]
    public void InternalOutput_RemovesWhatDoesNotInfluenceIt()
    {
        ReductionResult result = ReductionEngine.Solve(Example("14-zaklocenie-i-uchyb.blok"), "U", "E");

        Assert.Contains(result.Steps, s => s.RuleId == "output-selection");
        Assert.DoesNotContain(result.Final.Diagram.Elements, e => e.Name == "Y");
    }

    [Fact]
    public void SingleInputAndOutput_HaveNoPreparationSteps()
    {
        ReductionResult result = ReductionEngine.Solve(Example("01-pojedyncza-petla.blok"), "U", "Y");

        Assert.DoesNotContain(result.Steps, s => s.RuleId is "superposition" or "output-selection");
    }
}
