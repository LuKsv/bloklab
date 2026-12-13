using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Photo;

namespace BlokLab.Engine.Tests.Photo;

public class DiagramPromptTests
{
    public static TheoryData<int> ExampleIndexes => [0, 1, 2];

    [Theory]
    [MemberData(nameof(ExampleIndexes))]
    public void EveryExampleOfThePrompt_IsValidBlokScript_AndSolves(int index)
    {
        PromptExample example = DiagramPrompt.Examples[index];

        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(example.Script);

        Assert.True(parsed.IsSuccess, string.Join("; ", parsed.Errors.Select(error => $"{error.Line}: {error.Message}")));
        Assert.All(MasonSolver.SolveAll(parsed.Diagram!), result => Assert.NotNull(result.Result));
    }

    [Fact]
    public void ThePrompt_QuotesEveryExampleAndTheUncertainMarker()
    {
        string text = DiagramPrompt.Text;

        Assert.Contains("BlokScript", text, StringComparison.Ordinal);
        Assert.Contains(DiagramPrompt.UncertainMarker, text, StringComparison.Ordinal);
        Assert.All(DiagramPrompt.Examples, example => Assert.Contains(example.Script.TrimEnd('\n'), text, StringComparison.Ordinal));
        Assert.DoesNotContain("\r", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ThirdExample_CarriesAnUncertainComment_ThatTheParserIgnores()
    {
        string script = DiagramPrompt.Examples[2].Script;

        Assert.Contains(DiagramPrompt.UncertainMarker, script, StringComparison.Ordinal);
        Assert.True(BlokScriptParser.ParseWithDiagnostics(script).IsSuccess);
    }
}
