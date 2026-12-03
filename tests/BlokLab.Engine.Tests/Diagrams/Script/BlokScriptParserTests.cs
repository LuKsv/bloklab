using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public class BlokScriptParserTests
{
    [Fact]
    public void ParseDeclarations_ReadsTitleAndEveryDeclarationVariant()
    {
        BlokScriptDeclarations parsed = BlokScriptParser.ParseDeclarations(
            "tytuł: Pętla testowa\ninputs: U, Z\nwyjścia: Y\nsumatory: S1\nwęzły: P_a\nblocks: K_p");

        Assert.Equal("Pętla testowa", parsed.Title);
        Assert.Equal(["U", "Z"], parsed.Inputs);
        Assert.Equal(["Y"], parsed.Outputs);
        Assert.Equal(["S1"], parsed.Sums);
        Assert.Equal(["P_a"], parsed.Branches);
        Assert.Equal(["K_p"], parsed.Blocks);
    }

    [Fact]
    public void ParseDeclarations_HandlesMultipleStatementsAndComments()
    {
        BlokScriptDeclarations parsed = BlokScriptParser.ParseDeclarations("title: Zadanie; inputs: U, Z # koniec\noutputs: Y");

        Assert.Equal("Zadanie", parsed.Title);
        Assert.Equal(["U", "Z"], parsed.Inputs);
        Assert.Equal(["Y"], parsed.Outputs);
    }

    [Theory]
    [InlineData("inputs: Gp", "Nazwa")]
    [InlineData("inputs: s", "zarezerwowana")]
    [InlineData("inputs: U, U", "więcej niż raz")]
    [InlineData("outputs U", "dwukropka")]
    [InlineData("blocks:", "co najmniej jedną nazwę")]
    public void ParseDeclarations_InvalidDeclaration_ReportsPositionAndHint(string source, string expectedMessage)
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.ParseDeclarations(source));

        Assert.Contains("Linia 1", exception.Message);
        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public void ParseDeclarations_RejectsNameRepeatedAcrossCategories()
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.ParseDeclarations("inputs: G1\nblocks: G1"));

        Assert.Contains("Linia 2", exception.Message);
        Assert.Contains("więcej niż raz", exception.Message);
    }

    [Fact]
    public void ParseDeclarations_RejectsRepeatedDeclarationCategory()
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.ParseDeclarations("inputs: U\nwejścia: Z"));

        Assert.Contains("Linia 2", exception.Message);
        Assert.Contains("tylko raz", exception.Message);
    }

    [Fact]
    public void Parse_ChainSignsCreateOrderedSumInputs()
    {
        Diagram diagram = BlokScriptParser.Parse(
            "wejścia: U, Z\nwyjścia: Y\nU -> -S1 -> G1 -> P1 -> Y\nZ -> +S1\nP1 -> H1 -> −S1");
        SumElement sum = Assert.IsType<SumElement>(diagram.FindByName("S1"));

        Assert.Equal([Sign.Minus, Sign.Plus, Sign.Minus], sum.Inputs.Select(input => input.Sign));
        Assert.Equal([0, 1, 2], diagram.Wires.Where(wire => wire.To.ElementId == sum.Id).Select(wire => wire.To.Index));
        Assert.Equal(["U", "Z"], diagram.Elements.OfType<InputElement>().Select(element => element.Name));
        Assert.Single(diagram.Elements.OfType<OutputElement>(), element => element.Name == "Y");
    }

    [Fact]
    public void Parse_RepeatedNonBranchSource_InsertsPickoffForEveryDestination()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y, E\nU -> G1 -> Y\nG1 -> E");
        BranchElement branch = Assert.IsType<BranchElement>(Assert.Single(diagram.Elements.Where(element => element is BranchElement)));

        Assert.Equal("P1", branch.Name);
        Assert.Contains(diagram.Wires, wire => wire.From == PortRef.Out("e2") && wire.To == PortRef.In(branch.Id));
        Assert.Equal(2, diagram.Wires.Count(wire => wire.From == PortRef.Out(branch.Id)));
    }

    [Fact]
    public void Parse_AnonymousBlocks_GetSequentialNamesAndValues()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> [10/(s+1)] -> [1/s] -> Y");

        Assert.Equal(["G1", "G2"], diagram.Elements.OfType<BlockElement>().Select(block => block.Name));
        Assert.Equal(["10/(s+1)", "1/s"], diagram.Elements.OfType<BlockElement>().Select(block => block.Value));
    }

    [Theory]
    [InlineData("Y -> G1", "wyjściem")]
    [InlineData("U -> −G1", "tylko przy sumatorze")]
    [InlineData("G1 -> U", "nie może być celem")]
    public void Parse_InvalidChainDirectionOrSign_ExplainsRule(string chain, string expectedMessage)
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.Parse($"wejścia: U\nwyjścia: Y\n{chain}"));

        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public void Parse_AllExampleFiles_BuildsDeclaredInputsAndOutputs()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

        foreach (string path in Directory.EnumerateFiles(examples, "*.blok"))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
            Assert.NotEmpty(diagram.Elements.OfType<InputElement>());
            Assert.NotEmpty(diagram.Elements.OfType<OutputElement>());
        }
    }

    [Fact]
    public void Parse_ValuesAndExpectations_StoresBlockParametersAndComparisonMode()
    {
        Diagram diagram = BlokScriptParser.Parse(
            "wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = K/(s+1)\nK = 4\noczekiwane Y/U = G1\noczekiwane Y/U = 4/(s+1)");

        Assert.Equal("K/(s+1)", Assert.IsType<BlockElement>(diagram.FindByName("G1")).Value);
        Assert.Equal("4", diagram.Values["K"]);
        Assert.Equal([DiagramExpectationMode.Symbolic, DiagramExpectationMode.Numeric], diagram.Expectations.Select(item => item.Mode));
    }

    [Fact]
    public void Parse_Examples_StoresValueAndExpectationStatements()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        Diagram numeric = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(examples, "09-liczbowy.blok")));
        Diagram regulator = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(examples, "12-regulator-p.blok")));
        Diagram shortcut = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(examples, "13-szybki-zapis.blok")));

        Assert.Equal(2, numeric.Expectations.Length);
        Assert.Equal([DiagramExpectationMode.Symbolic, DiagramExpectationMode.Numeric], numeric.Expectations.Select(item => item.Mode));
        Assert.Equal("4", Assert.IsType<BlockElement>(regulator.FindByName("K_p")).Value);
        Assert.Equal("10/(s+1)", Assert.IsType<BlockElement>(shortcut.FindByName("G1")).Value);
        Assert.Single(shortcut.Expectations);
    }

    [Fact]
    public void Parse_ExpectedTransfer_RequiresDeclaredInputAndOutput()
    {
        FormatException exception = Assert.Throws<FormatException>(() =>
            BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\noczekiwane Y/Q = G1"));

        Assert.Contains("Q nie jest zadeklarowanym wejściem", exception.Message);
    }
}
