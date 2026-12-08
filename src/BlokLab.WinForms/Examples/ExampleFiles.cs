using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.WinForms.Examples;

/// <summary>
/// The example diagrams of the repository (<c>examples/*.blok</c>, linked into this assembly as resources, not copied),
/// the same ones the website lists under „Przykłady”.
/// </summary>
public static class ExampleFiles
{
    private const string Prefix = "examples/";

    /// <summary>The file names of the examples, in name order (01-…, 02-…).</summary>
    public static ImmutableArray<string> FileNames { get; } = [.. typeof(ExampleFiles).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(".blok", StringComparison.Ordinal))
        .Select(name => name[Prefix.Length..])
        .Order(StringComparer.Ordinal)];

    /// <summary>The BlokScript text of an example.</summary>
    public static string Source(string fileName)
    {
        using Stream stream = typeof(ExampleFiles).Assembly.GetManifestResourceStream(Prefix + fileName)
            ?? throw new ArgumentException($"There is no example {fileName}.", nameof(fileName));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>An example parsed and arranged with the auto-layout (as the website opens it).</summary>
    public static Diagram Load(string fileName) => AutoLayout.Arrange(BlokScriptParser.Parse(Source(fileName)));

    /// <summary>The title of an example (its „tytuł:” line), or the file name when it has none.</summary>
    public static string Title(string fileName)
    {
        string? title = BlokScriptParser.Parse(Source(fileName)).Title;
        return string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName) : title.Trim();
    }
}
