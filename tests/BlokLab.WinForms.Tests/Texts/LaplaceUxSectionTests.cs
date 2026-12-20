using System.Reflection;
using System.Text.RegularExpressions;

namespace BlokLab.WinForms.Tests.Texts;

/// <summary>
/// docs/UX.md §12 describes the Laplace window with the texts of <c>Ui</c> (NAP-075): every constant it names exists, and a quoted
/// text right before the name is exactly the constant's text (without the menu ampersand).
/// </summary>
public sealed partial class LaplaceUxSectionTests
{
    [GeneratedRegex(@"`Ui\.(\w+)`")]
    private static partial Regex ConstantName();

    [GeneratedRegex(@"„([^”]+)” \(`Ui\.(\w+)`")]
    private static partial Regex QuotedConstant();

    private static string Section()
    {
        string text = File.ReadAllText(RepositoryFiles.PathOf("docs/UX.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int start = text.IndexOf("## 12. Okno działu Laplace’a", StringComparison.Ordinal);
        Assert.True(start >= 0, "docs/UX.md has no section on the Laplace window.");
        int end = text.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        return end < 0 ? text[start..] : text[start..end];
    }

    private static string? ValueOf(string name) =>
        typeof(Ui).GetField(name, BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string;

    [Fact]
    public void EveryNamedConstant_ExistsInUi()
    {
        string[] names = [.. ConstantName().Matches(Section()).Select(match => match.Groups[1].Value).Distinct()];

        Assert.True(names.Length >= 40, $"the section names only {names.Length} texts");
        Assert.All(names, name => Assert.True(ValueOf(name) is not null, $"Ui.{name} does not exist"));
    }

    [Fact]
    public void EveryQuotedText_IsTheTextOfTheWindow()
    {
        Match[] quoted = [.. QuotedConstant().Matches(Section()).Cast<Match>()];

        Assert.True(quoted.Length >= 25, $"only {quoted.Length} quoted texts");
        Assert.All(quoted, match => Assert.Equal(ValueOf(match.Groups[2].Value)?.Replace("&", string.Empty, StringComparison.Ordinal), match.Groups[1].Value));
    }

    [Theory]
    [InlineData(nameof(Ui.LaplaceToolboxLabel))]
    [InlineData(nameof(Ui.LaplaceConditionsLabel))]
    [InlineData(nameof(Ui.LaplaceMenuExamples))]
    [InlineData(nameof(Ui.LaplaceMenuShortcuts))]
    [InlineData(nameof(Ui.LaplaceSolveButton))]
    [InlineData(nameof(Ui.LaplaceToolGreekMore))]
    public void TheSection_DescribesThePartsOfTheWindow(string name) =>
        Assert.Contains($"`Ui.{name}`", Section(), StringComparison.Ordinal);

    [Theory]
    [InlineData("/")]
    [InlineData("^")]
    [InlineData("Ctrl+Z")]
    [InlineData("Shift+kółko myszy")]
    [InlineData("Enter, F5")]
    public void TheSection_ListsTheShortcuts(string keys) =>
        Assert.Contains(keys, Section(), StringComparison.Ordinal);
}
