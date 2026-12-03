using System.Text.Json.Nodes;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class SignalEquationsTests
{
    [Theory]
    [InlineData("06-*", new[] { "E1", "E2", "Y" })]
    [InlineData("04-*", new[] { "E1", "E2", "Y" })]
    public void Build_Examples_CreatesExpectedSignalEquations(string pattern, string[] equationNames)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        SignalEquations equations = SignalEquations.Build(diagram);

        Assert.Equal(equationNames, equations.Equations.Select(equation => equation.Name));
        if (pattern.StartsWith("06", StringComparison.Ordinal))
        {
            AssertEquation(equations, "E1", Term("U", Sign.Plus), Term("Y", Sign.Minus, "H1"));
            AssertEquation(equations, "E2", Term("E1", Sign.Plus, "G1"), Term("Z", Sign.Plus));
            AssertEquation(equations, "Y", Term("E2", Sign.Plus, "G2"));
        }
        else
        {
            AssertEquation(equations, "E1", Term("U", Sign.Plus), Term("E1", Sign.Minus, "G1", "H1"));
            AssertEquation(equations, "E2", Term("E1", Sign.Plus, "G1"), Term("Y", Sign.Minus, "H2"));
            AssertEquation(equations, "Y", Term("E2", Sign.Plus, "G2"));
        }
    }

    [Fact]
    public void Build_SumDirectlyBehindOutput_UsesOutputNameWithoutDuplicateEquation()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nsumatory: S1\nU -> S1 -> Y");

        SignalEquations equations = SignalEquations.Build(diagram);

        SignalEquation equation = Assert.Single(equations.Equations);
        Assert.Equal("Y", equation.Name);
        AssertTerm(Assert.Single(equation.Terms), "U", Sign.Plus);
    }

    [Fact]
    public void Build_UsesWireLabelAsSummedSignalName()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nsumatory: S1\nblocks: G1\nU -> S1 -> G1 -> Y");
        SumElement sum = Assert.IsType<SumElement>(diagram.FindByName("S1"));
        JsonObject json = JsonNode.Parse(DiagramJson.Serialize(diagram))!.AsObject();
        JsonObject labelledWire = json["wires"]!.AsArray()
            .Select(node => node!.AsObject())
            .Single(wire => wire["fromElementId"]!.GetValue<string>() == sum.Id);
        labelledWire["label"] = "X";
        diagram = DiagramJson.Deserialize(json.ToJsonString());

        SignalEquations equations = SignalEquations.Build(diagram);

        Assert.Equal(["X", "Y"], equations.Equations.Select(equation => equation.Name));
        AssertTerm(Assert.Single(equations.Equations[0].Terms), "U", Sign.Plus);
        AssertTerm(Assert.Single(equations.Equations[1].Terms), "X", Sign.Plus, "G1");
    }

    private static void AssertEquation(
        SignalEquations equations,
        string name,
        params (string SourceName, Sign Sign, string[] Blocks)[] expectedTerms)
    {
        SignalEquation equation = Assert.Single(equations.Equations, candidate => candidate.Name == name);
        Assert.Equal(expectedTerms.Length, equation.Terms.Length);
        for (int index = 0; index < expectedTerms.Length; index++)
        {
            (string sourceName, Sign sign, string[] blocks) = expectedTerms[index];
            AssertTerm(equation.Terms[index], sourceName, sign, blocks);
        }
    }

    private static (string SourceName, Sign Sign, string[] Blocks) Term(string sourceName, Sign sign, params string[] blocks) =>
        (sourceName, sign, blocks);

    private static void AssertTerm(SignalTerm term, string sourceName, Sign sign, params string[] blocks)
    {
        Assert.Equal(sourceName, term.SourceName);
        Assert.Equal(sign, term.Sign);
        Assert.Equal(Monomial.FromFactors(blocks.Select(block => (new Symbol(block), 1))), term.Gain);
        Assert.NotEmpty(term.WireIds);
    }
}
