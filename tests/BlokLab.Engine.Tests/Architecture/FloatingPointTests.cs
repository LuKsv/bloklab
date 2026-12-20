using System.Text.RegularExpressions;

namespace BlokLab.Engine.Tests.Architecture;

/// <summary>
/// The symbolic part is exact (AGENTS.md §4): <c>double</c> and <c>float</c> appear in Algebra and Engine only in the numeric
/// namespaces and in the exceptions of docs/DECISIONS.md D27, each with its reason (NAP-073).
/// </summary>
public sealed partial class FloatingPointTests
{
    /// <summary>Namespaces that compute in numbers on purpose (plots, screen and page geometry, numeric second methods).</summary>
    private static readonly string[] NumericNamespaces =
    [
        "BlokLab.Algebra.Numeric",
        "BlokLab.Engine.Numeric",
        "BlokLab.Engine.Frequency",
        "BlokLab.Engine.Criteria",
        "BlokLab.Engine.Pdf",
    ];

    /// <summary>Single files of exact namespaces with one numeric member: a conversion for drawing, never used for a decision.</summary>
    private static readonly string[] NumericFiles =
    [
        "src/BlokLab.Algebra/BigRational.cs",
        "src/BlokLab.Algebra/ExactComplex.cs",
        "src/BlokLab.Algebra/QuadraticSurd.cs",
        "src/BlokLab.Engine/Diagrams/Layout/ViewportTransform.cs",
    ];

    [Fact]
    public void DoubleAndFloat_AppearOnlyInTheNumericPlaces()
    {
        var offenders = new List<string>();
        int checkedFiles = 0;
        foreach (string project in new[] { "src/BlokLab.Algebra", "src/BlokLab.Engine" })
        {
            string root = RepositoryFiles.PathOf(project);
            foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                string relative = Path.GetRelativePath(RepositoryFiles.Root, file).Replace('\\', '/');
                if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal) || NumericFiles.Contains(relative))
                {
                    continue;
                }

                string code = WithoutCommentsAndStrings(File.ReadAllText(file));
                string space = NamespaceOf(code);
                if (NumericNamespaces.Any(allowed => space == allowed || space.StartsWith(allowed + ".", StringComparison.Ordinal)))
                {
                    continue;
                }

                checkedFiles++;
                if (FloatingType().IsMatch(code))
                {
                    offenders.Add($"{relative} ({space})");
                }
            }
        }

        Assert.True(checkedFiles > 200, $"only {checkedFiles} files were checked");
        Assert.True(offenders.Count == 0, "double or float outside the numeric places (move the code to Numeric or add a reason to D27):\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void EveryException_IsExplainedInTheDecisions()
    {
        string decisions = File.ReadAllText(RepositoryFiles.PathOf("docs/DECISIONS.md"));
        int start = decisions.IndexOf("## D27", StringComparison.Ordinal);
        Assert.True(start >= 0, "docs/DECISIONS.md has no D27.");
        int end = decisions.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        string d27 = end < 0 ? decisions[start..] : decisions[start..end];

        foreach (string place in NumericNamespaces.Concat(NumericFiles.Select(Path.GetFileNameWithoutExtension)).OfType<string>())
        {
            Assert.Contains(place, d27, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("double x = 1;", true)]
    [InlineData("// a double root\nint x;", false)]
    [InlineData("/// <see cref=\"double\"/>\nint x;", false)]
    [InlineData("string s = \"double\";", false)]
    [InlineData("/* float */ int x;", false)]
    [InlineData("float[] a;", true)]
    public void TheCheck_SeesTheTypes_ButNotCommentsOrTexts(string code, bool found) =>
        Assert.Equal(found, FloatingType().IsMatch(WithoutCommentsAndStrings(code)));

    private static string NamespaceOf(string code) => NamespaceLine().Match(code) is { Success: true } match ? match.Groups[1].Value : string.Empty;

    // Comments, verbatim and ordinary strings and characters replaced by spaces.
    private static string WithoutCommentsAndStrings(string code) =>
        CommentOrString().Replace(code, match => new string(' ', match.Length));

    [GeneratedRegex(@"\b(double|float)\b")]
    private static partial Regex FloatingType();

    [GeneratedRegex(@"^namespace\s+([\w.]+)\s*;", RegexOptions.Multiline)]
    private static partial Regex NamespaceLine();

    [GeneratedRegex(@"//[^\n]*|/\*.*?\*/|@""(?:[^""]|"""")*""|\$?""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])'", RegexOptions.Singleline)]
    private static partial Regex CommentOrString();
}
