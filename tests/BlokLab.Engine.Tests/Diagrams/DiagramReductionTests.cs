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

    [Theory]
    [InlineData("02-uchyb.blok")]
    [InlineData("14-zaklocenie-i-uchyb.blok")]
    public void WithOnlyOutput_EveryOutput_KeepsItsTransfers(string file)
    {
        Diagram diagram = Example(file);
        string[] inputs = [.. diagram.Elements.OfType<InputElement>().Select(e => e.Name)];

        foreach (string output in diagram.Elements.OfType<OutputElement>().Select(e => e.Name))
        {
            DiagramReduction reduction = diagram.WithOnlyOutput(output);

            Assert.Single(reduction.Diagram.Elements.OfType<OutputElement>());
            Assert.Empty(DiagramValidator.Validate(reduction.Diagram).Where(issue => issue.Severity == IssueSeverity.Error));
            foreach (string input in reduction.Diagram.Elements.OfType<InputElement>().Select(e => e.Name))
            {
                Assert.Equal(
                    MasonSolver.Solve(diagram, input, output).Result,
                    MasonSolver.Solve(reduction.Diagram, input, output).Result);
            }

            Assert.All(inputs.Except(reduction.RemovedElements.Select(e => e.Name)), name => Assert.NotNull(reduction.Diagram.FindByName(name)));
        }
    }

    [Fact]
    public void WithOnlyOutput_Example02_OutputE_DropsTheForwardPathAndMergesThePickoff()
    {
        Diagram diagram = Example("02-uchyb.blok");

        DiagramReduction reduction = diagram.WithOnlyOutput("E");

        Assert.Equal(["Y"], reduction.RemovedElements.OfType<OutputElement>().Select(e => e.Name));
        Assert.Contains(reduction.Diagram.Elements, e => e.Name == "H1");
        Assert.DoesNotContain(reduction.Diagram.Elements.OfType<BranchElement>(), branch =>
            reduction.Diagram.Wires.Count(wire => wire.From.ElementId == branch.Id) < 2);
    }

    [Fact]
    public void WithOutputAt_AddsAnOutputOnAnySignal_InsertingAPickoffWhenNeeded()
    {
        Diagram diagram = Example("01-pojedyncza-petla.blok");

        Diagram withError = diagram.WithOutputAt("S1", "E");

        Assert.Single(withError.Elements.OfType<OutputElement>(), e => e.Name == "E");
        Assert.Empty(DiagramValidator.Validate(withError).Where(issue => issue.Severity == IssueSeverity.Error));
        Assert.Equal(BlokLab.Algebra.Parsing.ExprParser.Parse("1/(1+G1*H1)").Value!.ToRationalFunction(), MasonSolver.Solve(withError, "U", "E").Result);
        Assert.Equal(MasonSolver.Solve(diagram, "U", "Y").Result, MasonSolver.Solve(withError, "U", "Y").Result);
    }

    [Fact]
    public void WithOutputAt_UnusedSignalAndExistingBranch_NeedNoNewPickoffOrJustOne()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");

        Diagram withMiddle = diagram.WithOutputAt("G1", "M");

        Assert.Equal(BlokLab.Algebra.Parsing.ExprParser.Parse("G1").Value!.ToRationalFunction(), MasonSolver.Solve(withMiddle, "U", "M").Result);
        Assert.Single(withMiddle.Elements.OfType<BranchElement>());
        Diagram again = withMiddle.WithOutputAt("G1", "N");
        Assert.Single(again.Elements.OfType<BranchElement>());
        Assert.Empty(DiagramValidator.Validate(again).Where(issue => issue.Severity == IssueSeverity.Error));
    }

    [Fact]
    public void WithOutputAt_Errors_ExplainInPolish()
    {
        Diagram diagram = Example("01-pojedyncza-petla.blok");

        Assert.Throws<DiagramException>(() => diagram.WithOutputAt("Nie", "E"));
        Assert.Throws<DiagramException>(() => diagram.WithOutputAt("Y", "E"));
        Assert.Throws<DiagramException>(() => diagram.WithOutputAt("S1", "Y"));
    }
}
