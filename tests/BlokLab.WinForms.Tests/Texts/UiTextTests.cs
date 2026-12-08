namespace BlokLab.WinForms.Tests.Texts;

public class UiTextTests
{
    public static TheoryData<string> CodeFiles()
    {
        var data = new TheoryData<string>();
        string app = RepositoryFiles.PathOf("src/BlokLab.WinForms");
        foreach (string file in Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
                     .Select(f => Path.GetRelativePath(app, f).Replace('\\', '/'))
                     .Where(f => !f.StartsWith("obj/", StringComparison.Ordinal) && !f.StartsWith("bin/", StringComparison.Ordinal))
                     .Where(f => f != "Ui.cs")
                     .Order(StringComparer.Ordinal))
        {
            data.Add(file);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CodeFiles))]
    public void CodeFile_HasNoLiteralUiText(string file)
    {
        string source = File.ReadAllText(RepositoryFiles.PathOf($"src/BlokLab.WinForms/{file}"));

        Assert.Empty(CodeText.FindLiteralTexts(source));
    }

    [Fact]
    public void CodeFiles_AreFound()
    {
        Assert.Contains("MainForm.cs", CodeFiles().Select(row => row.Data));
    }

    // The scanner itself: it must find what the rule forbids and skip what it allows.

    [Theory]
    [InlineData("Text = \"Wyrażenie\";", "Wyrażenie")]
    [InlineData("button.Text = \"Dalej\";", "Dalej")]
    [InlineData("item.ToolTipText = \"Open\";", "Open")]
    [InlineData("AccessibleName = $\"Blok {name}\";", "Blok {name}")]
    [InlineData("MessageBox.Show(this, \"Nie można otworzyć pliku\");", "Nie można otworzyć pliku")]
    [InlineData("tips.SetToolTip(button, \"Kopiuj\");", "Kopiuj")]
    [InlineData("var hint = \"Wpisz wzór, np. 1/(s+1)\";", "Wpisz wzór, np. 1/(s+1)")]
    public void Scanner_FindsLiteralText(string source, string expected)
    {
        Assert.Contains(expected, CodeText.FindLiteralTexts(source));
    }

    [Theory]
    [InlineData("Text = Ui.AppName;")]
    [InlineData("Text = \"\";")]
    [InlineData("const string Name = \"BlokLab.WinForms.app.ico\";")]
    [InlineData("// Okno główne: tytuł z Ui.\nText = Ui.AppName;")]
    [InlineData("/* komentarz po polsku: żółw */ int x = 1;")]
    [InlineData("throw new InvalidOperationException($\"Missing embedded resource {name}.\");")]
    [InlineData("var url = \"https://github.com\"; // adres")]
    [InlineData("MessageBox.Show(this, Ui.AboutLead);\nshortcuts.Register(\"undo\", \"z\");")]
    public void Scanner_AllowsCodeCommentsAndTechnicalStrings(string source)
    {
        Assert.Empty(CodeText.FindLiteralTexts(source));
    }
}
