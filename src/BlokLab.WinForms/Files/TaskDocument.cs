// Biblioteki: kolekcje, liczby, atrybuty sprawdzania null i zapis zadań.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw plików.
namespace BlokLab.WinForms.Files;

/// <summary>
/// The tasks of the window „Transformata Laplace’a” as a document (LDZ-017): the <c>.zad</c> file they are kept in (or none),
/// whether they changed since the last save, and the window title with the file name and an asterisk. Reading and writing
/// go through <see cref="TaskFileFormat"/>, so the lines <c>oczekiwane: …</c> of a file survive a save.
/// </summary>
// Dokument zadań: plik, zmiany, tytuł.
public sealed class TaskDocument
{
    /// <summary>The extension of the files.</summary>
    // Rozszerzenie plików zadań.
    public const string Extension = ".zad";

    /// <summary>The file the tasks are kept in, or null for tasks never saved.</summary>
    // Ścieżka pliku (null: bez nazwy).
    public string? Path { get; private set; }

    /// <summary>Whether the tasks changed since they were opened or saved.</summary>
    // Czy są niezapisane zmiany.
    public bool IsModified { get; private set; }

    /// <summary>The file name shown in the title (without the folder), or „Bez nazwy”.</summary>
    // Nazwa do tytułu.
    public string Name => Path is { } path ? System.IO.Path.GetFileName(path) : Ui.LaplaceUntitled;

    /// <summary>
    /// The window title: the name, an asterisk when there are unsaved changes, then <paramref name="window"/>; just
    /// <paramref name="window"/> for new tasks with nothing typed yet.
    /// </summary>
    // Tytuł okna: nic jeszcze nie ma, to sam tytuł; inaczej nazwa, gwiazdka przy zmianach i tytuł okna.
    public string Title(string window) => Path is null && !IsModified ? window : string.Format(CultureInfo.CurrentCulture, Ui.LaplaceDocumentTitleFormat, Name, IsModified ? "*" : "", window);

    /// <summary>Marks a change of the tasks.</summary>
    // Zaznacza zmianę.
    public void Change() => IsModified = true;

    /// <summary>The tasks were opened from or saved to <paramref name="path"/> (null: new tasks): nothing unsaved.</summary>
    // Plik otwarty albo zapisany: bez zmian.
    public void Reset(string? path)
    {
        // Pełna ścieżka albo brak.
        Path = path is null ? null : System.IO.Path.GetFullPath(path);
        // Bez zmian.
        IsModified = false;
    }

    /// <summary>
    /// The text of a <c>.zad</c> file with <paramref name="tasks"/> numbered 1, 2, … in their order; each task keeps its
    /// expected results (<c>oczekiwane: …</c>) given by <paramref name="expected"/> at the same index (missing: none).
    /// </summary>
    // Tekst pliku .zad z zadań.
    public static string Write(IReadOnlyList<string> tasks, IReadOnlyList<ImmutableArray<string>> expected)
    {
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(tasks);
        // Oczekiwane też nie.
        ArgumentNullException.ThrowIfNull(expected);
        // Zadania pliku: numer, treść i oczekiwane wyniki.
        ImmutableArray<FileTask> items = [.. tasks.Select((text, i) => new FileTask(
            // Numer od 1, treść, bez pozycji, nagłówka i rodzaju.
            new SetTask(i + 1, text, 0, text.Length, null, TaskClassifier.Classify(text)),
            // Oczekiwane wyniki (jeśli są).
            i < expected.Count && !expected[i].IsDefault ? expected[i] : []))];
        // Zapis formatem .zad.
        return TaskFileFormat.Write(new TaskFile("", ImmutableSortedDictionary<string, string>.Empty, items));
    }

    /// <summary>
    /// Reads the tasks of a <c>.zad</c> text (none for an empty file); false with a Polish reason (without the file name)
    /// when the text is wrong.
    /// </summary>
    // Czyta zadania z tekstu .zad.
    public static bool TryRead(string text, [NotNullWhen(true)] out ImmutableArray<FileTask>? tasks, [NotNullWhen(false)] out string? error)
    {
        // Na razie brak.
        tasks = null;
        // Błędny plik…
        if (!TaskFileFormat.TryRead(text, out TaskFile? file, out var parseError))
        {
            // …powód.
            error = parseError.Message;
            // Porażka.
            return false;
        }

        // Zadania.
        tasks = file.Tasks;
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }
}
