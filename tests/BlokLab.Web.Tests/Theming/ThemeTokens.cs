using System.Globalization;
using System.Text.RegularExpressions;

namespace BlokLab.Web.Tests.Theming;

/// <summary>
/// Reads the colour tokens of <c>src/BlokLab.Web/wwwroot/css/app.css</c>: every <c>--bl-name: light-dark(#light, #dark);</c>
/// (docs/UX.md §9.1). Also computes WCAG contrast ratios.
/// </summary>
internal static partial class ThemeTokens
{
    /// <summary>Light and dark colour of each token, by name without <c>--bl-</c>.</summary>
    public static IReadOnlyDictionary<string, (string Light, string Dark)> Colors { get; } = Load();

    /// <summary>WCAG 2 contrast ratio of two <c>#rrggbb</c> colours (1 to 21).</summary>
    public static double Contrast(string first, string second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static Dictionary<string, (string, string)> Load()
    {
        string css = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "BlokLab.Web", "wwwroot", "css", "app.css"));
        return TokenPattern().Matches(css).ToDictionary(
            m => m.Groups["name"].Value,
            m => (m.Groups["light"].Value.ToLowerInvariant(), m.Groups["dark"].Value.ToLowerInvariant()));
    }

    private static string RepositoryRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BlokLab.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("BlokLab.slnx not found above the test directory.");
    }

    private static double Luminance(string hex)
    {
        double Channel(int start)
        {
            double c = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }

    [GeneratedRegex(@"--bl-(?<name>[a-z0-9-]+):\s*light-dark\(\s*(?<light>#[0-9a-fA-F]{6})\s*,\s*(?<dark>#[0-9a-fA-F]{6})\s*\)\s*;")]
    private static partial Regex TokenPattern();
}
