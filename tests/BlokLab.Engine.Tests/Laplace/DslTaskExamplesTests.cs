using System.Text.RegularExpressions;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The examples of docs/DSL.md §10 go through the parsers (LWE-015): every line of a block <c>zadanie</c> is a recognized
/// task, every block <c>zad</c> is a valid file, every line of a block <c>zadanie-błąd</c> gets a problem with a message.
/// </summary>
public sealed partial class DslTaskExamplesTests
{
    private static IEnumerable<string> Blocks(string language)
    {
        string text = File.ReadAllText(RepositoryFiles.PathOf("docs/DSL.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        return Fence().Matches(text).Where(match => match.Groups[1].Value == language).Select(match => match.Groups[2].Value);
    }

    private static IEnumerable<string> Lines(string language) =>
        Blocks(language).SelectMany(block => block.Split('\n')).Where(line => line.Trim().Length > 0);

    [Fact]
    public void EveryTaskExample_IsRecognized()
    {
        string[] lines = [.. Lines("zadanie")];

        Assert.True(lines.Length >= 10);
        Assert.All(lines, line => Assert.True(TaskClassifier.Classify(line).IsRecognized, $"{line}: {TaskClassifier.Classify(line).Message}"));
    }

    [Fact]
    public void EveryFileExample_IsAValidFile()
    {
        string[] blocks = [.. Blocks("zad")];

        Assert.NotEmpty(blocks);
        Assert.All(blocks, block => Assert.True(TaskFileFormat.TryRead(block, out TaskFile? file, out var error) && file.Tasks.Length > 0, error?.Message));
    }

    [Fact]
    public void EveryWrongExample_GetsAProblem()
    {
        string[] lines = [.. Lines("zadanie-błąd")];

        Assert.True(lines.Length >= 10);
        Assert.All(lines, line => Assert.False(string.IsNullOrWhiteSpace(TaskDiagnostics.Check(line)?.Message), line));
    }

    [GeneratedRegex(@"^```([^\n`]*)\n(.*?)^```", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Fence();
}
