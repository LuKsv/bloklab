using System.Text.RegularExpressions;

namespace BlokLab.WinForms.Tests.Texts;

/// <summary>
/// Finds user-facing text written directly in Windows Forms code instead of taken from <c>Ui</c> (AGENTS.md §4):
/// string literals with Polish letters, and literals given to the properties and calls people read
/// (<c>Text</c>, <c>ToolTipText</c>, <c>AccessibleName</c>, <c>AccessibleDescription</c>, <c>MessageBox.Show</c>, <c>SetToolTip</c>).
/// Comments are skipped.
/// </summary>
internal static partial class CodeText
{
    /// <summary>The literal texts found in <paramref name="source"/>, in order.</summary>
    public static IReadOnlyList<string> FindLiteralTexts(string source)
    {
        string code = BlockComment().Replace(source, "");
        code = LineComment().Replace(code, "");

        var found = new SortedSet<(int Index, string Text)>();
        foreach (Match m in PolishLiteral().Matches(code))
        {
            found.Add((m.Index, m.Groups["text"].Value));
        }

        foreach (Match m in ReadableProperty().Matches(code))
        {
            Group text = m.Groups["text"];
            if (text.Value.Any(char.IsLetter))
            {
                found.Add((text.Index - 1, text.Value));
            }
        }

        return found.Select(f => f.Text).Distinct().ToList();
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    // A line comment; "//" inside a string such as "https://" is not one (the text before it must have closed quotes).
    [GeneratedRegex(@"(?<=^(?:[^""/\r\n]|""(?:[^""\\]|\\.)*""|/(?!/))*)//[^\r\n]*", RegexOptions.Multiline)]
    private static partial Regex LineComment();

    [GeneratedRegex(@"\$?@?""(?<text>(?:[^""\\]|\\.)*[ąćęłńóśźżĄĆĘŁŃÓŚŹŻ„”](?:[^""\\]|\\.)*)""")]
    private static partial Regex PolishLiteral();

    [GeneratedRegex(@"(?:\b(?:Text|ToolTipText|AccessibleName|AccessibleDescription)\s*=|\b(?:MessageBox\.Show|SetToolTip)\s*\([^""\r\n]*?)\s*\$?@?""(?<text>(?:[^""\\]|\\.)*)""")]
    private static partial Regex ReadableProperty();
}
