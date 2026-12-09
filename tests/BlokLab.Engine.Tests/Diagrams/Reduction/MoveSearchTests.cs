using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class MoveSearchTests
{
    private static readonly string[] MoveIds = ["branch-before-block", "branch-after-block", "sum-input-behind-block", "sum-input-before-block", "sum-swap"];

    public static TheoryData<string> Files() =>
    [
        "07-ogata-zazebione.blok", "10-sciezka-rownolegla.blok", "11-dwie-petle-zazebione.blok", "15-mieszany.blok",
        "21-kolokwium-a-dwa-tory.blok", "22-kolokwium-b-sumator-w-sprzezeniu.blok", "23-kolokwium-c-powtorzone-bloki.blok",
        "24-kolokwium-d-symetryczne-tory.blok", "25-kolokwium-e-liczbowy.blok",
    ];

    private static Diagram Load(string file) =>
        BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file)));

    [Theory]
    [MemberData(nameof(Files))]
    public void Example_EndsInOneBlock_AndMatchesTheExpectation(string file)
    {
        Diagram diagram = Load(file);
        Dictionary<Symbol, RationalFunction> values = diagram.Elements.OfType<BlockElement>().Where(b => b.Value is not null || diagram.Values.ContainsKey(b.Name))
            .ToDictionary(b => new Symbol(b.Name), b => BlockValues.Resolve(b, diagram));
        Assert.NotEmpty(diagram.Expectations);

        foreach (DiagramExpectation expected in diagram.Expectations)
        {
            string pair = $"{file} {expected.OutputName}/{expected.InputName}";
            ReductionResult result = ReductionEngine.Solve(diagram, expected.InputName, expected.OutputName, new ReductionOptions { ExactCheck = true });

            Assert.True(result.IsComplete, pair);
            Assert.False(result.LimitExceeded, pair);
            RationalFunction actual = expected.Mode == DiagramExpectationMode.Numeric ? result.Transfer!.SubstituteAll(values) : result.Transfer!;
            Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected.Expression), actual), pair);
        }
    }

    [Theory]
    [InlineData("07-ogata-zazebione.blok")]
    [InlineData("11-dwie-petle-zazebione.blok")]
    public void Examples07And11_NeedOneMove_AndNoInverseBlocks(string file)
    {
        ReductionResult result = ReductionEngine.Solve(Load(file), "U", "Y");

        string[] moves = [.. result.Steps.Select(s => s.RuleId).Where(MoveIds.Contains)];
        Assert.Single(moves);
        Assert.DoesNotContain(moves, id => id is "branch-after-block" or "sum-input-before-block");
    }

    [Fact]
    public void Search_IsDeterministic()
    {
        string[] a = [.. ReductionEngine.Solve(Load("07-ogata-zazebione.blok"), "U", "Y").Steps.Select(s => s.RuleId + ":" + string.Join(',', s.ElementIds))];
        string[] b = [.. ReductionEngine.Solve(Load("07-ogata-zazebione.blok"), "U", "Y").Steps.Select(s => s.RuleId + ":" + string.Join(',', s.ElementIds))];

        Assert.Equal(a, b);
    }

    [Fact]
    public void WithoutMoves_InterlockedLoopsStayUnfinished()
    {
        ReductionResult result = ReductionEngine.Solve(Load("07-ogata-zazebione.blok"), "U", "Y", new ReductionOptions { MaxMoves = 0 });

        Assert.False(result.IsComplete);
        Assert.Null(result.Transfer);
    }

    [Fact]
    public void TinyLimit_StopsTheSearch_AndSaysSo()
    {
        ReductionResult result = ReductionEngine.Solve(Load("07-ogata-zazebione.blok"), "U", "Y", new ReductionOptions { MaxStates = 1 });

        Assert.False(result.IsComplete);
        Assert.True(result.LimitExceeded);
    }
}
