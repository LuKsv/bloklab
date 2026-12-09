using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>
/// A document: a list of versions of a diagram (the task, then the student's steps) and the active one
/// (docs/UX.md §5). Immutable; every change returns a new document.
/// </summary>
public sealed record Document
{
    /// <summary>The name of the first version.</summary>
    public const string TaskName = "Zadanie";

    /// <summary>Creates a document from its versions.</summary>
    /// <param name="versions">At least one version; the first is the task.</param>
    /// <param name="activeIndex">Index of the active version.</param>
    /// <exception cref="ArgumentException">No versions or the index is outside the list.</exception>
    public Document(IEnumerable<DocumentVersion> versions, int activeIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(versions);
        Versions = [.. versions];
        if (Versions.IsEmpty || Versions.Any(version => version is null))
        {
            throw new ArgumentException("Dokument musi mieć co najmniej jedną wersję.", nameof(versions));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(activeIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(activeIndex, Versions.Length);
        ActiveIndex = activeIndex;
    }

    /// <summary>All versions in tab order.</summary>
    public ImmutableArray<DocumentVersion> Versions { get; }

    /// <summary>Index of the active version.</summary>
    public int ActiveIndex { get; }

    /// <summary>The active version.</summary>
    public DocumentVersion Active => Versions[ActiveIndex];

    /// <summary>A document with one version, the task.</summary>
    public static Document Of(Diagram diagram) => new([new DocumentVersion(TaskName, diagram)]);

    /// <summary>The name for the next step version: "Krok 1", "Krok 2", … (the first name not used yet).</summary>
    public string NextStepName()
    {
        int number = 1;
        while (Versions.Any(version => version.Name == $"Krok {number}"))
        {
            number++;
        }

        return $"Krok {number}";
    }

    /// <summary>Adds a version at the end and makes it active.</summary>
    public Document WithVersion(string name, Diagram diagram)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(diagram);
        return new Document([.. Versions, new DocumentVersion(name, diagram)], Versions.Length);
    }

    /// <summary>Makes another version active.</summary>
    public Document WithActive(int index) => new(Versions, index);

    /// <summary>Replaces the diagram of the active version.</summary>
    public Document WithActiveDiagram(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return new Document(Versions.SetItem(ActiveIndex, Active with { Diagram = diagram }), ActiveIndex);
    }
}
