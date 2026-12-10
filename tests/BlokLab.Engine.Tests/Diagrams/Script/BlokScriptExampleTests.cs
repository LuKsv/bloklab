using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public sealed class BlokScriptExampleTests
{
    [Fact]
    public void ParseWithDiagnostics_AllExamplesHaveValidMetadataAndDiagram()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string[] paths = Directory.EnumerateFiles(examples, "*.blok").Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(30, paths.Length);

        foreach (string path in paths)
        {
            string source = File.ReadAllText(path);
            BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(source);

            Assert.True(result.IsSuccess, $"{Path.GetFileName(path)}: {string.Join(" | ", result.Errors.Select(error => error.Message))}");
            Assert.Contains(source.Split(["\r\n", "\r", "\n"], StringSplitOptions.None), line => line.StartsWith("tytuł:", StringComparison.Ordinal));
            Assert.Contains(source.Split(["\r\n", "\r", "\n"], StringSplitOptions.None), line => line.StartsWith("# źródło:", StringComparison.Ordinal));
        }
    }
}
