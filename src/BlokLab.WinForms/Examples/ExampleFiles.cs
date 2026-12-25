// Biblioteka kolekcji niezmiennych; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw przykładów.
namespace BlokLab.WinForms.Examples;

/// <summary>
/// The example diagrams of the repository (<c>examples/*.blok</c>, linked into this assembly as resources, not copied),
/// the same ones the website lists under „Przykłady”.
/// </summary>
// Przykłady wbudowane w program (klasa statyczna).
public static class ExampleFiles
{
    // Początek nazwy zasobu.
    private const string Prefix = "examples/";

    /// <summary>The file names of the examples, in name order (01-…, 02-…).</summary>
    // Nazwy plików przykładów w kolejności.
    public static ImmutableArray<string> FileNames { get; } = [.. typeof(ExampleFiles).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(".blok", StringComparison.Ordinal))
        .Select(name => name[Prefix.Length..])
        .Order(StringComparer.Ordinal)];

    /// <summary>The BlokScript text of an example.</summary>
    // Tekst przykładu.
    public static string Source(string fileName)
    {
        // Strumień zasobu (albo błąd).
        using Stream stream = typeof(ExampleFiles).Assembly.GetManifestResourceStream(Prefix + fileName)
            ?? throw new ArgumentException($"There is no example {fileName}.", nameof(fileName));
        // Czytnik.
        using var reader = new StreamReader(stream);
        // Tekst.
        return reader.ReadToEnd();
    }

    /// <summary>An example parsed and arranged with the auto-layout (as the website opens it).</summary>
    // Schemat przykładu z układem.
    public static Diagram Load(string fileName) => AutoLayout.Arrange(BlokScriptParser.Parse(Source(fileName)));

    /// <summary>The title of an example (its „tytuł:” line), or the file name when it has none.</summary>
    // Tytuł przykładu.
    public static string Title(string fileName)
    {
        // Tytuł z pliku.
        string? title = BlokScriptParser.Parse(Source(fileName)).Title;
        // Tytuł albo nazwa pliku.
        return string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName) : title.Trim();
    }
}
