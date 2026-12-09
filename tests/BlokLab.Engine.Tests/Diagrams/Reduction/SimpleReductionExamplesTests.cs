using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>The simple reductions alone solve these examples, for every input → output pair of their expected lines (RED-010).</summary>
public class SimpleReductionExamplesTests
{
    public static TheoryData<string> Files() =>
    [
        "01-pojedyncza-petla.blok", "02-uchyb.blok", "03-petle-zagniezdzone.blok", "04-petle-niestykajace.blok",
        "05-rownolegle-ze-sprzezeniem.blok", "06-zaklocenie.blok", "08-sprzezenie-dodatnie.blok", "09-liczbowy.blok",
        "12-regulator-p.blok", "13-szybki-zapis.blok", "14-zaklocenie-i-uchyb.blok",
    ];

    private static readonly string[] Allowed = ["cleanup", "superposition", "output-selection", "series", "parallel", "sum-merge", "feedback", "result-form"];

    [Theory]
    [MemberData(nameof(Files))]
    public void Example_EndsInOneBlock_WithoutMovingNodes_AndMatchesTheExpectation(string file)
    {
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file)));
        Assert.NotEmpty(diagram.Expectations);
        Dictionary<Symbol, RationalFunction> values = diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null || diagram.Values.ContainsKey(block.Name))
            .ToDictionary(block => new Symbol(block.Name), block => BlockValues.Resolve(block, diagram));

        foreach (DiagramExpectation expected in diagram.Expectations)
        {
            string pair = $"{file} {expected.OutputName}/{expected.InputName}";
            ReductionResult result = ReductionEngine.Solve(diagram, expected.InputName, expected.OutputName, new ReductionOptions { ExactCheck = true });

            Assert.True(result.IsComplete, pair);
            Assert.All(result.Steps, step => Assert.Contains(step.RuleId, Allowed));
            RationalFunction actual = expected.Mode == DiagramExpectationMode.Numeric ? result.Transfer!.SubstituteAll(values) : result.Transfer!;
            Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected.Expression), actual), pair);
        }
    }
}
