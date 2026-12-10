using System.Text.Json;

namespace BlokLab.Engine.Tests.Diagrams.Script;

/// <summary>examples/index.json (EX-009): metadata of every example, consistent with the .blok files.</summary>
public sealed class ExampleIndexTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
    private static readonly string[] Levels = ["łatwy", "średni", "trudny"];

    private static JsonElement[] Entries()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Examples, "index.json")));
        return [.. document.RootElement.EnumerateArray().Select(entry => entry.Clone())];
    }

    [Fact]
    public void Index_ListsEveryExampleFileExactlyOnce()
    {
        string[] files = [.. Directory.EnumerateFiles(Examples, "*.blok").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

        string[] indexed = [.. Entries().Select(entry => entry.GetProperty("file").GetString()!)];

        Assert.Equal(files, indexed);
    }

    [Fact]
    public void Index_TitleMatchesTheFile_AndEveryEntryHasADescriptionLevelAndTags()
    {
        foreach (JsonElement entry in Entries())
        {
            string file = entry.GetProperty("file").GetString()!;
            string title = File.ReadLines(Path.Combine(Examples, file)).First().Trim();

            Assert.Equal("tytuł: " + entry.GetProperty("title").GetString(), title);
            Assert.False(string.IsNullOrWhiteSpace(entry.GetProperty("description").GetString()), file);
            Assert.Contains(entry.GetProperty("level").GetString(), Levels);
            JsonElement tags = entry.GetProperty("tags");
            Assert.True(tags.GetArrayLength() > 0, file);
            Assert.All(tags.EnumerateArray(), tag => Assert.False(string.IsNullOrWhiteSpace(tag.GetString()), file));
        }
    }
}
