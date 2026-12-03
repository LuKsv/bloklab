namespace BlokLab.Web.Tests.Texts;

public class UiTextTests
{
    public static TheoryData<string> RazorFiles()
    {
        var data = new TheoryData<string>();
        string web = RepositoryFiles.PathOf("src/BlokLab.Web");
        foreach (string file in Directory.EnumerateFiles(web, "*.razor", SearchOption.AllDirectories)
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                     .Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetRelativePath(web, file).Replace('\\', '/'));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(RazorFiles))]
    public void RazorFile_HasNoLiteralUiText(string file)
    {
        string source = File.ReadAllText(RepositoryFiles.PathOf($"src/BlokLab.Web/{file}"));

        Assert.Empty(RazorText.FindLiteralTexts(source));
    }

    [Fact]
    public void RazorFiles_AreFound()
    {
        Assert.Contains("Layout/MainLayout.razor", RazorFiles().Select(row => row.Data));
    }

    // The scanner itself: it must find what the rule forbids and skip what it allows.

    [Theory]
    [InlineData("<p>Witaj</p>", "Witaj")]
    [InlineData("<button>@Ui.Save i zamknij</button>", "i zamknij")]
    [InlineData("<a title=\"Otwórz plik\">@Ui.Open</a>", "Otwórz plik")]
    [InlineData("<img alt=\"Logo\" />", "Logo")]
    [InlineData("<input placeholder=\"np. 1/(s+1)\" />", "np. 1/(s+1)")]
    [InlineData("<span aria-label=\"Zamknij\">×</span>", "Zamknij")]
    [InlineData("<button @onclick=\"() => Go()\">Dalej</button>", "Dalej")]
    [InlineData("<p>@Ui.Text(1) więcej</p>", "więcej")]
    public void Scanner_FindsLiteralText(string source, string expected)
    {
        Assert.Contains(expected, RazorText.FindLiteralTexts(source));
    }

    [Theory]
    [InlineData("@page \"/wyrazenie\"\n<h1>@Ui.Heading</h1>")]
    [InlineData("<a title=\"@Ui.Title\" href=\"\">@Ui.Link</a>")]
    [InlineData("<span>@Ui.ThemeLabel: @ModeName</span>")]
    [InlineData("@if (Value is not null)\n{\n    <b>@Value</b>\n}\nelse\n{\n    <i>@(Count + 1)</i>\n}")]
    [InlineData("<svg viewBox=\"0 0 24 24\"><path d=\"M12 4a8 8 0 0 1 0 16z\" /></svg>")]
    [InlineData("<p>BlokLab</p>\n@* komentarz po polsku *@\n<!-- też komentarz -->")]
    [InlineData("<p>@Ui.Text</p>\n@code {\n    private string Name => \"tekst w kodzie\";\n}")]
    [InlineData("<code>@Before(position)<mark>@At(position)</mark>@After(position + 1)</code>")]
    [InlineData("<button type=\"button\" @onclick=\"() => Show(example)\">@example</button>")]
    [InlineData("<b>@items[0].Name</b>")]
    public void Scanner_AllowsCodeExpressionsCommentsAndProperNames(string source)
    {
        Assert.Empty(RazorText.FindLiteralTexts(source));
    }
}
