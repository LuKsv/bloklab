// Biblioteka JSON.
using System.Text.Json;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>
/// Saves and reads a <see cref="Document"/> in the diagram JSON format with an optional <c>versions</c> field. The ordinary
/// fields hold the first version (the task), so older files load as one-version documents and <see cref="DiagramJson"/>
/// reads a file with versions as its task.
/// </summary>
// Zapis i odczyt dokumentu (z wersjami) w JSON; klasa statyczna.
public static class DocumentJson
{
    /// <summary>Writes the document; a one-version document gives exactly the same text as <see cref="DiagramJson.Serialize"/>.</summary>
    // Zapisuje dokument do tekstu JSON.
    public static string Serialize(Document document)
    {
        // Dokument nie może być null.
        ArgumentNullException.ThrowIfNull(document);
        // Pierwsza wersja to główny schemat pliku.
        DiagramDocument root = DiagramJson.ToDocument(document.Versions[0].Diagram);
        // Są dalsze wersje…
        if (document.Versions.Length > 1)
        {
            // …zapisujemy je…
            root.Versions = [.. document.Versions.Skip(1).Select(version => new VersionDto { Name = version.Name, Diagram = DiagramJson.ToDocument(version.Diagram) })];
            // …i numer aktywnej.
            root.ActiveVersion = document.ActiveIndex;
        }

        // Tekst JSON (generator źródeł).
        return JsonSerializer.Serialize(root, DiagramJsonContext.Default.DiagramDocument);
    }

    /// <summary>Reads a document, rejecting damaged files with a Polish message.</summary>
    /// <exception cref="FormatException">The file cannot be read.</exception>
    // Czyta dokument z tekstu JSON.
    public static Document Deserialize(string json)
    {
        // Główny schemat.
        DiagramDocument root = DiagramJson.ReadDocument(json);
        // Pierwsza wersja: zadanie.
        List<DocumentVersion> versions = [new DocumentVersion(Document.TaskName, DiagramJson.FromDocument(root))];
        // Dla każdej zapisanej wersji…
        foreach (VersionDto item in root.Versions ?? [])
        {
            // …uszkodzona…
            if (item is null || item.Diagram is null || string.IsNullOrWhiteSpace(item.Name))
            {
                // …błąd z komunikatem.
                throw new FormatException("Plik schematu ma uszkodzoną listę wersji. Zapisz schemat ponownie w BlokLab.");
            }

            // …dodajemy.
            versions.Add(new DocumentVersion(item.Name, DiagramJson.FromDocument(item.Diagram)));
        }

        // Numer aktywnej (domyślnie 0).
        int active = root.ActiveVersion ?? 0;
        // Dokument; zły numer zamieniamy na 0.
        return new Document(versions, active >= 0 && active < versions.Count ? active : 0);
    }
}
