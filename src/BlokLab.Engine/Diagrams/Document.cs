// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>
/// A document: a list of versions of a diagram (the task, then the student's steps) and the active one
/// (docs/UX.md §5). Immutable; every change returns a new document.
/// </summary>
// Dokument: lista wersji schematu (zadanie i kroki) i wersja aktywna; rekord niezmienny.
public sealed record Document
{
    /// <summary>The name of the first version.</summary>
    // Nazwa pierwszej wersji.
    public const string TaskName = "Zadanie";

    /// <summary>Creates a document from its versions.</summary>
    /// <param name="versions">At least one version; the first is the task.</param>
    /// <param name="activeIndex">Index of the active version.</param>
    /// <exception cref="ArgumentException">No versions or the index is outside the list.</exception>
    // Konstruktor: wersje i numer aktywnej.
    public Document(IEnumerable<DocumentVersion> versions, int activeIndex = 0)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(versions);
        // Kopiujemy do listy niezmiennej.
        Versions = [.. versions];
        // Brak wersji albo pusta wersja…
        if (Versions.IsEmpty || Versions.Any(version => version is null))
        {
            // …błąd z komunikatem.
            throw new ArgumentException("Dokument musi mieć co najmniej jedną wersję.", nameof(versions));
        }

        // Numer nie może być ujemny…
        ArgumentOutOfRangeException.ThrowIfNegative(activeIndex);
        // …ani poza listą.
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(activeIndex, Versions.Length);
        // Zapamiętujemy.
        ActiveIndex = activeIndex;
    }

    /// <summary>All versions in tab order.</summary>
    // Wszystkie wersje.
    public ImmutableArray<DocumentVersion> Versions { get; }

    /// <summary>Index of the active version.</summary>
    // Numer aktywnej wersji.
    public int ActiveIndex { get; }

    /// <summary>The active version.</summary>
    // Aktywna wersja.
    public DocumentVersion Active => Versions[ActiveIndex];

    /// <summary>A document with one version, the task.</summary>
    // Dokument z jednym schematem (zadaniem).
    public static Document Of(Diagram diagram) => new([new DocumentVersion(TaskName, diagram)]);

    /// <summary>The name for the next step version: "Krok 1", "Krok 2", … (the first name not used yet).</summary>
    // Nazwa następnego kroku („Krok 1”, „Krok 2”…).
    public string NextStepName()
    {
        // Zaczynamy od 1.
        int number = 1;
        // Dopóki nazwa zajęta…
        while (Versions.Any(version => version.Name == $"Krok {number}"))
        {
            // …następny numer.
            number++;
        }

        // Wolna nazwa.
        return $"Krok {number}";
    }

    /// <summary>Adds a version at the end and makes it active.</summary>
    // Nowy dokument z dopisaną wersją (staje się aktywna).
    public Document WithVersion(string name, Diagram diagram)
    {
        // Nazwa nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Dopisujemy na końcu.
        return new Document([.. Versions, new DocumentVersion(name, diagram)], Versions.Length);
    }

    /// <summary>Makes another version active.</summary>
    // Nowy dokument z inną aktywną wersją.
    public Document WithActive(int index) => new(Versions, index);

    /// <summary>Replaces the diagram of the active version.</summary>
    // Nowy dokument z podmienionym schematem aktywnej wersji.
    public Document WithActiveDiagram(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Podmieniamy aktywną wersję.
        return new Document(Versions.SetItem(ActiveIndex, Active with { Diagram = diagram }), ActiveIndex);
    }
}
