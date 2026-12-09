using System.Text.Json;

namespace BlokLab.Engine.Diagrams;

/// <summary>
/// Saves and reads a <see cref="Document"/> in the diagram JSON format with an optional <c>versions</c> field. The ordinary
/// fields hold the first version (the task), so older files load as one-version documents and <see cref="DiagramJson"/>
/// reads a file with versions as its task.
/// </summary>
public static class DocumentJson
{
    /// <summary>Writes the document; a one-version document gives exactly the same text as <see cref="DiagramJson.Serialize"/>.</summary>
    public static string Serialize(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        DiagramDocument root = DiagramJson.ToDocument(document.Versions[0].Diagram);
        if (document.Versions.Length > 1)
        {
            root.Versions = [.. document.Versions.Skip(1).Select(version => new VersionDto { Name = version.Name, Diagram = DiagramJson.ToDocument(version.Diagram) })];
            root.ActiveVersion = document.ActiveIndex;
        }

        return JsonSerializer.Serialize(root, DiagramJsonContext.Default.DiagramDocument);
    }

    /// <summary>Reads a document, rejecting damaged files with a Polish message.</summary>
    /// <exception cref="FormatException">The file cannot be read.</exception>
    public static Document Deserialize(string json)
    {
        DiagramDocument root = DiagramJson.ReadDocument(json);
        List<DocumentVersion> versions = [new DocumentVersion(Document.TaskName, DiagramJson.FromDocument(root))];
        foreach (VersionDto item in root.Versions ?? [])
        {
            if (item is null || item.Diagram is null || string.IsNullOrWhiteSpace(item.Name))
            {
                throw new FormatException("Plik schematu ma uszkodzoną listę wersji. Zapisz schemat ponownie w BlokLab.");
            }

            versions.Add(new DocumentVersion(item.Name, DiagramJson.FromDocument(item.Diagram)));
        }

        int active = root.ActiveVersion ?? 0;
        return new Document(versions, active >= 0 && active < versions.Count ? active : 0);
    }
}
