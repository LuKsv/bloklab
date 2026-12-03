using System.Text.RegularExpressions;

namespace BlokLab.Web.Tests.Texts;

/// <summary>
/// Finds user-facing text written directly in a <c>.razor</c> file instead of taken from <c>Ui</c> (AGENTS.md §4):
/// letters in text between tags and literal values of the attributes people read (<c>title</c>, <c>aria-label</c>,
/// <c>alt</c>, <c>placeholder</c>). Code (<c>@code</c>, directives, control flow, <c>@expressions</c>) and comments are
/// skipped. Proper names may stay literal (<see cref="ProperNames"/>).
/// </summary>
internal static partial class RazorText
{
    /// <summary>Names that are not translated and may appear literally.</summary>
    public static readonly IReadOnlySet<string> ProperNames = new HashSet<string>(StringComparer.Ordinal) { "BlokLab", "GitHub", "BlokScript" };

    /// <summary>The literal texts found in <paramref name="source"/>, in order.</summary>
    public static IReadOnlyList<string> FindLiteralTexts(string source)
    {
        string text = RazorComment().Replace(source, "");
        text = HtmlComment().Replace(text, "");
        text = CodeBlock().Replace(text, "");
        text = CodeLine().Replace(text, "");

        var found = new List<string>();
        found.AddRange(ReadableAttribute().Matches(text).Select(m => m.Groups["value"].Value));

        text = Tag().Replace(text, "\n");
        text = ExplicitExpression().Replace(text, " ");
        text = ImplicitExpression().Replace(text, " ");
        foreach (string piece in text.Split('\n').Select(p => p.Trim()))
        {
            string withoutNames = ProperNames.Aggregate(piece, (current, name) => current.Replace(name, "", StringComparison.Ordinal));
            if (withoutNames.Any(char.IsLetter))
            {
                found.Add(piece);
            }
        }

        return found;
    }

    [GeneratedRegex(@"@\*.*?\*@", RegexOptions.Singleline)]
    private static partial Regex RazorComment();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    // The @code block runs to the end of the file.
    [GeneratedRegex(@"^\s*@code\b.*", RegexOptions.Singleline | RegexOptions.Multiline)]
    private static partial Regex CodeBlock();

    // Directives, control flow and lone braces.
    [GeneratedRegex(@"^\s*(@(page|using|inherits|layout|inject|implements|attribute|namespace|typeparam|rendermode|if|foreach|for|while|switch|else)\b.*|\}?\s*else\b.*|[{}]\s*)$", RegexOptions.Multiline)]
    private static partial Regex CodeLine();

    [GeneratedRegex(@"\b(title|aria-label|alt|placeholder)\s*=\s*""(?<value>(?!@)[^""]*\p{L}[^""]*)""")]
    private static partial Regex ReadableAttribute();

    // A tag; quoted attribute values may contain '>' (e.g. @onclick="() => Show(x)").
    [GeneratedRegex(@"<(?:[^>""']|""[^""]*""|'[^']*')*>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"@\((?>[^()]+|\((?<depth>)|\)(?<-depth>))*(?(depth)(?!))\)")]
    private static partial Regex ExplicitExpression();

    // @name with member access, calls and indexers: @Ui.Text, @Before(position), @items[0].Name.
    [GeneratedRegex(@"@[A-Za-z_]\w*(?:\.[A-Za-z_]\w*|\((?>[^()]+|\((?<depth>)|\)(?<-depth>))*(?(depth)(?!))\)|\[[^\]]*\])*")]
    private static partial Regex ImplicitExpression();
}
