using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>Every example (EX-007): the reduction ends without Mason's fallback, the result equals the expectation and every step keeps the transfer function (exact check).</summary>
public class ExampleReductionTests
{
    public static TheoryData<string> Files()
    {
        TheoryData<string> data = [];
        foreach (string file in Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"), "*.blok").Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void Example_IsReducedExactly(string file)
    {
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file)));
        Dictionary<Symbol, RationalFunction> values = diagram.Elements.OfType<BlockElement>().Where(b => b.Value is not null || diagram.Values.ContainsKey(b.Name))
            .ToDictionary(b => new Symbol(b.Name), b => BlockValues.Resolve(b, diagram));
        Assert.NotEmpty(diagram.Expectations);

        foreach (DiagramExpectation expected in diagram.Expectations)
        {
            string pair = $"{file} {expected.OutputName}/{expected.InputName}";
            ReductionResult result = ReductionEngine.Solve(diagram, expected.InputName, expected.OutputName, new ReductionOptions { ExactCheck = true });

            Assert.False(result.UsedMasonFallback, pair);
            Assert.True(result.IsComplete, pair);
            RationalFunction actual = expected.Mode == DiagramExpectationMode.Numeric ? result.Transfer!.SubstituteAll(values) : result.Transfer!;
            Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected.Expression), actual), pair);
        }
    }
}
