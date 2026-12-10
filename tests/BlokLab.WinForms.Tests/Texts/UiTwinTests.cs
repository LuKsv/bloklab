using System.Reflection;
using System.Text.RegularExpressions;

namespace BlokLab.WinForms.Tests.Texts;

/// <summary>
/// The same words in both versions (docs/UX.md §9.2): every text in the Windows Forms <c>Ui</c> whose name also exists in
/// the website's <c>Ui</c> (read from <c>src/BlokLab.Web/Ui.cs</c>) has the same value.
/// </summary>
public partial class UiTwinTests
{
    private static readonly string WebSource = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.Web/Ui.cs"));

    private static Dictionary<string, string> WebConstants() =>
        WebConstant().Matches(WebSource).ToDictionary(m => m.Groups["name"].Value, m => Regex.Unescape(m.Groups["value"].Value));

    private static Dictionary<string, string> FormsConstants() =>
        typeof(Ui).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!);

    // Texts the twin windows must share; more are added with every twin step.
    public static TheoryData<string> SharedNames() =>
    [
        nameof(Ui.AppName),
        nameof(Ui.ThemeLabel), nameof(Ui.ThemeSystem), nameof(Ui.ThemeLight), nameof(Ui.ThemeDark),
        nameof(Ui.CopyAsText), nameof(Ui.CopyAsLatex), nameof(Ui.Copied),
        nameof(Ui.SolutionResultTitle), nameof(Ui.SolutionWarningsTitle), nameof(Ui.SolutionVerifiedByTitle),
        nameof(Ui.MenuText), nameof(Ui.TextPageTitle), nameof(Ui.TextHeading), nameof(Ui.TextLead),
        nameof(Ui.TextScriptLabel), nameof(Ui.TextResolve), nameof(Ui.TextParseErrorsTitle),
        nameof(Ui.TextTransferTitle), nameof(Ui.TextStarterScript),
        nameof(Ui.ExpressionHeading), nameof(Ui.ExpressionLead), nameof(Ui.ExpressionInputLabel), nameof(Ui.ExpressionHint),
        nameof(Ui.ExpressionExamplesLabel), nameof(Ui.ExpressionAsTyped), nameof(Ui.ExpressionSimplified),
        nameof(Ui.MenuSettings), nameof(Ui.SettingsHeading), nameof(Ui.SettingsSumStyle), nameof(Ui.SettingsSumSigns), nameof(Ui.SettingsSumFilled),
        nameof(Ui.SettingsSeparator), nameof(Ui.SettingsSeparatorComma), nameof(Ui.SettingsSeparatorDot), nameof(Ui.SettingsNumbers),
        nameof(Ui.SettingsGrid), nameof(Ui.SettingsGridShow), nameof(Ui.SettingsReset),
        nameof(Ui.ExpressionErrorAt), nameof(Ui.ExpressionDivideByZero),
    ];

    [Theory]
    [MemberData(nameof(SharedNames))]
    public void SharedText_ExistsInBoth_WithTheSameValue(string name)
    {
        Dictionary<string, string> web = WebConstants();

        Assert.True(web.ContainsKey(name), $"The website has no Ui.{name}.");
        Assert.Equal(web[name], FormsConstants()[name]);
    }

    [Fact]
    public void EveryTextWithAWebsiteName_HasTheWebsiteValue()
    {
        Dictionary<string, string> web = WebConstants();
        Assert.True(web.Count > 20, "The website texts were not read.");

        foreach ((string name, string value) in FormsConstants().Where(c => web.ContainsKey(c.Key)))
        {
            Assert.True(web[name] == value, $"Ui.{name}: website „{web[name]}”, Windows Forms „{value}”.");
        }
    }

    [Fact]
    public void Examples_AreTheSame()
    {
        Match list = Regex.Match(WebSource, @"ExpressionExamples\s*=\s*\[(?<items>[^\]]*)\]");
        Assert.True(list.Success, "ExpressionExamples not found in the website's Ui.cs.");
        string[] web = [.. Literal().Matches(list.Groups["items"].Value).Select(m => Regex.Unescape(m.Groups["value"].Value))];

        Assert.Equal(web, Ui.ExpressionExamples);
    }

    [GeneratedRegex(@"public const string (?<name>\w+)\s*=\s*""(?<value>(?:[^""\\]|\\.)*)""\s*;")]
    private static partial Regex WebConstant();

    [GeneratedRegex(@"""(?<value>(?:[^""\\]|\\.)*)""")]
    private static partial Regex Literal();
}
