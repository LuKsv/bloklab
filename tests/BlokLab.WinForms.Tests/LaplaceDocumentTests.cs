using System.Text.RegularExpressions;

namespace BlokLab.WinForms.Tests;

/// <summary>The documents describe the Laplace section and the equation editor, with links to files that exist (NAP-074).</summary>
public partial class LaplaceDocumentTests
{
    [GeneratedRegex(@"\]\((\.\./[^)#]+)\)")]
    private static partial Regex LinkPattern();

    [Theory]
    [InlineData("docs/OOP.md")]
    [InlineData("docs/ARCHITECTURE.md")]
    [InlineData("docs/GLOSSARY.md")]
    [InlineData("docs/TESTING.md")]
    public void TheDocument_HasASectionOnLaplace_WithLinksThatExist(string file)
    {
        string document = RepositoryFiles.PathOf(file);
        string text = File.ReadAllText(document);
        int start = text.IndexOf("Laplace’a i edytor wzorów", StringComparison.Ordinal);
        Assert.True(start >= 0, $"{file} has no section on the Laplace section and the equation editor.");
        string section = text[start..];

        string[] links = [.. LinkPattern().Matches(section).Select(match => match.Groups[1].Value)];
        Assert.True(links.Length >= 3, $"{file}: the section should point at the code (found {links.Length} links).");
        foreach (string link in links)
        {
            string path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(document)!, link.Replace('/', Path.DirectorySeparatorChar)));
            Assert.True(File.Exists(path) || Directory.Exists(path), $"{file} points at {link}, which does not exist.");
        }
    }

    [Fact]
    public void TheNamedTypes_Exist()
    {
        string text = File.ReadAllText(RepositoryFiles.PathOf("docs/OOP.md"));
        Type[] known =
        [
            .. typeof(MainForm).Assembly.GetTypes(),
            .. typeof(BlokLab.Editing.EditorState).Assembly.GetTypes(),
            .. typeof(BlokLab.Engine.Laplace.Equations.OdeParser).Assembly.GetTypes(),
            .. typeof(BlokLab.Algebra.Display.MathNode).Assembly.GetTypes(),
        ];
        foreach (string type in new[] { "EquationNode", "EquationSymbol", "EquationFraction", "EquationPower", "EquationRow", "EquationDocument", "EquationEditor", "IMathFont", "GdiMathFont", "LaplaceForm", "SectionShell", "OdeParser", "OdeSolver", "LaplaceStepCard", "PhotoReading", "TaskPhotoReading", "IDiagramRecognizer", "TaskDocument", "TaskAutosave", "SpokenFormatter" })
        {
            Assert.Contains(type, text);
            Assert.Contains(known, t => t.Name == type);
        }
    }

    [GeneratedRegex(@"\]\(((?:docs|src)/[^)#]+)\)")]
    private static partial Regex ReadmeLinkPattern();

    [Fact]
    public void TheReadme_DescribesTheSection_WithPicturesThatExist()
    {
        string text = File.ReadAllText(RepositoryFiles.PathOf("README.md"));
        int start = text.IndexOf("### Dział „Transformata Laplace’a”", StringComparison.Ordinal);
        Assert.True(start >= 0, "README.md has no section on the Laplace section.");
        string section = text[start..text.IndexOf("## ", start + 4, StringComparison.Ordinal)];

        string[] links = [.. ReadmeLinkPattern().Matches(section).Select(match => match.Groups[1].Value)];
        Assert.Contains(links, link => link.EndsWith(".png", StringComparison.Ordinal));
        Assert.All(links, link => Assert.True(File.Exists(RepositoryFiles.PathOf(link)), $"README.md points at {link}, which does not exist."));
    }
}
