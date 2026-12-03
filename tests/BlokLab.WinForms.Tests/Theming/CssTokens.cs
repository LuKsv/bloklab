using System.Globalization;
using System.Text.RegularExpressions;

namespace BlokLab.WinForms.Tests.Theming;

/// <summary>
/// The tokens of the website, read from <c>src/BlokLab.Web/wwwroot/css/app.css</c> (docs/UX.md §9.1):
/// colours <c>--bl-name: light-dark(#light, #dark);</c>, lengths <c>--bl-name: 4px;</c> and font lists.
/// </summary>
internal static partial class CssTokens
{
    private static readonly string Css = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.Web/wwwroot/css/app.css"));

    /// <summary>Light and dark colour of each colour token, by name without <c>--bl-</c>.</summary>
    public static IReadOnlyDictionary<string, (Color Light, Color Dark)> Colors { get; } = ColorPattern().Matches(Css).ToDictionary(
        m => m.Groups["name"].Value,
        m => (ColorTranslator.FromHtml(m.Groups["light"].Value), ColorTranslator.FromHtml(m.Groups["dark"].Value)));

    /// <summary>The value in pixels of a length token such as <c>space-1</c> or <c>wire</c>.</summary>
    public static float Pixels(string name)
    {
        Match m = Regex.Match(Css, $@"--bl-{Regex.Escape(name)}:\s*(?<value>[0-9.]+)px\s*;");
        Assert.True(m.Success, $"Token --bl-{name} (in px) not found in app.css.");
        return float.Parse(m.Groups["value"].Value, CultureInfo.InvariantCulture);
    }

    /// <summary>The raw value of a token, e.g. a font list.</summary>
    public static string Value(string name)
    {
        Match m = Regex.Match(Css, $@"--bl-{Regex.Escape(name)}:\s*(?<value>[^;]+);");
        Assert.True(m.Success, $"Token --bl-{name} not found in app.css.");
        return m.Groups["value"].Value;
    }

    /// <summary>WCAG 2 contrast ratio of two colours (1 to 21).</summary>
    public static double Contrast(Color first, Color second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color color)
    {
        static double Channel(byte value)
        {
            double c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }

    [GeneratedRegex(@"--bl-(?<name>[a-z0-9-]+):\s*light-dark\(\s*(?<light>#[0-9a-fA-F]{6})\s*,\s*(?<dark>#[0-9a-fA-F]{6})\s*\)\s*;")]
    private static partial Regex ColorPattern();
}
