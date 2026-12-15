using System.Text.RegularExpressions;

namespace BlokLab.WinForms.Tests;

public partial class OopDocumentTests
{
    [GeneratedRegex(@"\]\((\.\./[^)#]+)\)")]
    private static partial Regex LinkPattern();

    [Fact]
    public void EveryFileLinkedInTheDocument_Exists()
    {
        string document = RepositoryFiles.PathOf("docs/OOP.md");
        string text = File.ReadAllText(document);
        string[] links = [.. LinkPattern().Matches(text).Select(match => match.Groups[1].Value)];

        Assert.True(links.Length >= 15, "The document should point at the code (found " + links.Length + " links).");
        foreach (string link in links)
        {
            string path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(document)!, link.Replace('/', Path.DirectorySeparatorChar)));
            Assert.True(File.Exists(path), $"docs/OOP.md points at {link}, which does not exist.");
        }
    }

    [Theory]
    [InlineData("docs/ARCHITECTURE.md")]
    [InlineData("README.md")]
    public void OtherDocuments_PointAtTheOopDocument(string file)
    {
        Assert.Contains("OOP.md", File.ReadAllText(RepositoryFiles.PathOf(file)));
    }

    [Fact]
    public void NamedTypes_ExistInTheAssemblies()
    {
        string text = File.ReadAllText(RepositoryFiles.PathOf("docs/OOP.md"));
        Type[] known = [.. typeof(MainForm).Assembly.GetTypes(), .. typeof(BlokLab.Editing.EditorState).Assembly.GetTypes()];
        foreach (string type in new[] { "MainForm", "LoginForm", "EditorState", "AccountStore", "FlatSplitContainer", "IThemed", "DiagramCanvas", "PaletteTool", "SplashForm", "SectionCard", "Animator", "SectionRegistry", "BrandMark", "StartForm", "ISection" })
        {
            Assert.Contains(type, text);
            Assert.Contains(known, t => t.Name == type);
        }
    }
}
