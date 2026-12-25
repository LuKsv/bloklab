// Biblioteki: tekst, JSON; potem przestrzenie nazw projektu.
using System.Text;
using System.Text.Json;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw plików.
namespace BlokLab.WinForms.Files;

/// <summary>
/// Reads and writes documents: <c>.json</c> keeps every version (the diagram format of docs/FORMAT.md), <c>.blok</c> is the
/// BlokScript text of the version being edited. Problems come back as Polish messages, never as exceptions.
/// </summary>
// Odczyt i zapis plików schematu (JSON albo BlokScript; klasa statyczna).
public static class DocumentFiles
{
    /// <summary>The extension of the JSON format.</summary>
    // Rozszerzenie JSON.
    public const string JsonExtension = ".json";

    /// <summary>The extension of BlokScript.</summary>
    // Rozszerzenie BlokScript.
    public const string ScriptExtension = ".blok";

    /// <summary>Whether <paramref name="path"/> is a BlokScript file.</summary>
    // Czy plik BlokScript.
    public static bool IsScript(string path) => string.Equals(Path.GetExtension(path), ScriptExtension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads the file; a missing, damaged, wrong or newer file gives a message.</summary>
    // Czyta plik.
    public static DocumentReadResult Read(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Próbujemy…
        try
        {
            // …tekst…
            string text = File.ReadAllText(path, Encoding.UTF8);
            // …BlokScript…
            if (IsScript(path))
            {
                // …parsujemy…
                BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(text);
                // …schemat (z układem) albo błąd.
                return parsed.Diagram is { } diagram
                    ? new DocumentReadResult(Document.Of(NeedsLayout(diagram) ? AutoLayout.Arrange(diagram) : diagram), null)
                    : new DocumentReadResult(null, string.Format(Ui.FileScriptErrors, parsed.Errors[0].Message));
            }

            // JSON.
            return new DocumentReadResult(DocumentJson.Deserialize(text), null);
        }
        // Zły zapis…
        catch (FormatException e)
        {
            // …komunikat.
            return new DocumentReadResult(null, e.Message);
        }
        // Zły format…
        catch (Exception e) when (e is JsonException or NotSupportedException or InvalidOperationException)
        {
            // …komunikat.
            return new DocumentReadResult(null, Ui.FileWrongFormat);
        }
        // Błąd odczytu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …komunikat.
            return new DocumentReadResult(null, Ui.FileCannotRead);
        }
    }

    // A script without positions leaves every element at the same point; then the program places them.
    private static bool NeedsLayout(Diagram diagram) =>
        diagram.Elements.Length > 1 && diagram.Elements.Select(element => element.Position).Distinct().Count() == 1;

    /// <summary>Writes the document; returns null on success or a message when the file cannot be written.</summary>
    // Zapisuje plik; zwraca błąd albo null.
    public static string? Write(string path, Document document)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Dokument nie może być null.
        ArgumentNullException.ThrowIfNull(document);
        // Próbujemy…
        try
        {
            // …tekst…
            string text = IsScript(path) ? BlokScriptPrinter.Print(document.Active.Diagram) : DocumentJson.Serialize(document);
            // …folder…
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            // …jest…
            if (!string.IsNullOrEmpty(directory))
            {
                // …tworzymy…
                Directory.CreateDirectory(directory);
            }

            // …zapis…
            File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            // …bez błędu.
            return null;
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // …komunikat.
            return Ui.FileCannotWrite;
        }
    }
}
