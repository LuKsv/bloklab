using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Web.Services;

/// <summary>Built-in examples (the repository's <c>examples/*.blok</c>, embedded in the application).</summary>
public sealed class ExampleLibrary
{
    private const string ResourcePrefix = "examples/";
    private readonly Assembly _assembly = typeof(ExampleLibrary).Assembly;
    private ImmutableArray<ExampleInfo>? _examples;

    /// <summary>All examples ordered by file name.</summary>
    public ImmutableArray<ExampleInfo> Examples => _examples ??= [.. _assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal) && name.EndsWith(".blok", StringComparison.Ordinal))
        .Select(name => name[ResourcePrefix.Length..])
        .Order(StringComparer.Ordinal)
        .Select(fileName => new ExampleInfo(fileName, fileName.Split('-')[0], TitleOf(Source(fileName), fileName)))];

    /// <summary>The BlokScript text of an example.</summary>
    public string Source(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        using Stream stream = _assembly.GetManifestResourceStream(ResourcePrefix + fileName)
            ?? throw new ArgumentException($"Nie ma przykładu „{fileName}”.", nameof(fileName));
        using StreamReader reader = new(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>Parses an example and arranges it with the auto-layout.</summary>
    public Diagram Load(string fileName) => AutoLayout.Arrange(BlokScriptParser.Parse(Source(fileName)));

    private static string TitleOf(string source, string fileName)
    {
        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(source);
        return result.Diagram is { Title: { Length: > 0 } title } ? title : fileName;
    }
}
