using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams;

public class DiagramReductionTests
{
    private static Diagram Example(string file) =>
        BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file)));

    [Theory]
    [InlineData("06-zaklocenie.blok")]
    [InlineData("14-zaklocenie-i-uchyb.blok")]
    public void WithOnlyInput_EveryInput_KeepsEveryTransferFromThatInput(string file)
    {
        Diagram diagram = Example(file);
        string[] inputs = [.. diagram.Elements.OfType<InputElement>().Select(e => e.Name)];
        string[] outputs = [.. diagram.Elements.OfType<OutputElement>().Select(e => e.Name)];

        foreach (string input in inputs)
        {
            DiagramReduction reduction = diagram.WithOnlyInput(input);

            Assert.Equal(inputs.Where(name => name != input), reduction.RemovedInputNames);
            Assert.Single(reduction.Diagram.Elements.OfType<InputElement>());
            Assert.Empty(DiagramValidator.Validate(reduction.Diagram).Where(issue => issue.Severity == IssueSeverity.Error));
            foreach (string output in outputs)
            {
                Assert.Equal(
                    MasonSolver.Solve(diagram, input, output).Result,
                    MasonSolver.Solve(reduction.Diagram, input, output).Result);
            }
        }
    }

    [Fact]
    public void WithOnlyInput_Example06_RemovesZAndTheMatchingSumInput()
    {
        Diagram diagram = Example("06-zaklocenie.blok");

        DiagramReduction reduction = diagram.WithOnlyInput("U");

        Assert.Equal(["Z"], reduction.RemovedInputNames);
        SumInputRemoval removed = Assert.Single(reduction.RemovedSumInputs);
        Assert.Equal(("S2", 2, Sign.Plus, "Z"), (removed.SumName, removed.InputNumber, removed.Sign, removed.SourceName));
        SumElement s2 = Assert.IsType<SumElement>(reduction.Diagram.FindByName("S2"));
        Assert.Single(s2.Inputs);
        Assert.Equal(diagram.Wires.Length - 1, reduction.Diagram.Wires.Length);
        Assert.False(reduction.IsUnchanged);
    }

    [Fact]
    public void WithOnlyInput_OnlyInput_ChangesNothing()
    {
        Diagram diagram = Example("01-pojedyncza-petla.blok");

        DiagramReduction reduction = diagram.WithOnlyInput("U");

        Assert.True(reduction.IsUnchanged);
        Assert.Equal(diagram.StructuralKey(), reduction.Diagram.StructuralKey());
    }

    [Fact]
    public void WithOnlyInput_RemovesElementsThatLostTheirSupplyAndMarksSilentOutputs()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U, Z\nwyjścia: Y, W\nU -> A -> Y\nZ -> B -> W\n");

        DiagramReduction reduction = diagram.WithOnlyInput("U");

        Assert.Equal(["Z", "B"], reduction.RemovedElements.Select(e => e.Name));
        Assert.Equal(["W"], reduction.UnconnectedOutputs);
        Assert.NotNull(reduction.Diagram.FindByName("W"));
    }

    [Fact]
    public void WithOnlyInput_UnknownName_ExplainsInPolish()
    {
        DiagramException error = Assert.Throws<DiagramException>(() => Example("06-zaklocenie.blok").WithOnlyInput("X"));

        Assert.Contains("wejścia", error.Message, StringComparison.Ordinal);
    }
}
