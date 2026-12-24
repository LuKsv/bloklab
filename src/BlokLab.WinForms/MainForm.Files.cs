// Biblioteka z atrybutami dla projektanta.
using System.ComponentModel;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Files;

// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

// File → Open, Save, Save as, Recent files, the question about unsaved changes and the autosave (WIN-016).
public sealed partial class MainForm
{
    /// <summary>The delay between the last change and the autosave, in milliseconds.</summary>
    // Opóźnienie autozapisu po zmianie.
    public const int AutosaveMilliseconds = 1000;

    // Lista ostatnich plików.
    private RecentFilesStore? _recent;
    // Magazyn autozapisu.
    private AutosaveStore? _autosave;
    // Zegar autozapisu.
    private System.Windows.Forms.Timer? _autosaveTimer;

    // Przygotowuje obsługę plików.
    private void InitFiles(RecentFilesStore? recent, AutosaveStore? autosave)
    {
        // Zapamiętujemy listę ostatnich.
        _recent = recent;
        // Zapamiętujemy autozapis.
        _autosave = autosave;
        // Wypełniamy menu ostatnich plików.
        FillRecentMenu();
        // Bez autozapisu…
        if (autosave is null)
        {
            // …koniec.
            return;
        }

        // Zegar z opóźnieniem.
        _autosaveTimer = new System.Windows.Forms.Timer { Interval = AutosaveMilliseconds };
        // Po czasie: autozapis.
        _autosaveTimer.Tick += (_, _) => AutosaveNow();
        // Po każdej zmianie schematu…
        Editor.Changed += (_, _) =>
        {
            // …gdy są niezapisane zmiany…
            if (Editor.IsModified)
            {
                // Every change starts the second again, so a long drag is written once, after it.
                _autosaveTimer.Stop();
                // …uruchamiamy zegar.
                _autosaveTimer.Start();
            }
        };
    }

    /// <summary>The file the document is kept in, or null for a document that was never saved.</summary>
    // Atrybut: projektant nie pokazuje tej właściwości.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? CurrentPath { get; private set; }

    /// <summary>
    /// Asks what to do with unsaved changes: <see cref="DialogResult.Yes"/> saves them, <see cref="DialogResult.No"/> drops them,
    /// anything else cancels. Null (the default, e.g. in tests) means „drop without asking”; the program sets a dialog.
    /// </summary>
    // Atrybut: projektant nie pokazuje tej właściwości.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DialogResult>? ConfirmUnsaved { get; set; }

    /// <summary>The question dialog of the program: „Zapisać zmiany?” with Tak, Nie and Anuluj.</summary>
    // Pyta o niezapisane zmiany (Tak / Nie / Anuluj).
    public DialogResult AskAboutUnsavedChanges() =>
        MessageBox.Show(this, Ui.FileUnsavedQuestion, Ui.FileUnsavedTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

    /// <summary>
    /// Makes room for another document: true when nothing is lost (saved, dropped on purpose or nothing changed),
    /// false when the user cancelled or saving failed.
    /// </summary>
    // Czy można porzucić bieżący schemat.
    public bool ConfirmDiscard()
    {
        // Bez zmian albo bez pytania…
        if (!Editor.IsModified || ConfirmUnsaved is null)
        {
            // …można.
            return true;
        }

        // Odpowiedź użytkownika…
        return ConfirmUnsaved() switch
        {
            // …Tak: zapisz…
            DialogResult.Yes => SaveFile(),
            // …Nie: porzuć…
            DialogResult.No => true,
            // …Anuluj: zostań.
            _ => false,
        };
    }

    /// <summary>Opens the file in place of the document; returns a Polish message when it cannot be opened, otherwise null.</summary>
    // Otwiera plik; zwraca komunikat błędu albo null.
    public string? OpenFile(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Czytamy plik.
        DocumentReadResult result = DocumentFiles.Read(path);
        // Błąd…
        if (result.Document is not { } document)
        {
            // …usuwamy z ostatnich…
            _recent?.Remove(path);
            // …odświeżamy menu…
            FillRecentMenu();
            // …zwracamy komunikat.
            return result.Error;
        }

        // Wczytujemy dokument.
        Editor.LoadDocument(document);
        // Pełna ścieżka.
        CurrentPath = Path.GetFullPath(path);
        // Dodajemy do ostatnich.
        _recent?.Add(path);
        // Odświeżamy menu.
        FillRecentMenu();
        // Dopasowujemy widok.
        Canvas.FitToView();
        // Odświeżamy okno.
        UpdateFromEditor();
        // Komunikat.
        ShowNotice(string.Format(Ui.FileOpened, Path.GetFileName(path)));
        // Brak błędu.
        return null;
    }

    /// <summary>Writes the document to <paramref name="path"/> and makes it the current file; returns a message on failure, otherwise null.</summary>
    // Zapisuje pod podaną ścieżką.
    public string? SaveFileAs(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Zapisujemy dokument.
        string? error = DocumentFiles.Write(path, Editor.ToDocument());
        // Błąd…
        if (error is not null)
        {
            // …zwracamy go.
            return error;
        }

        // Pełna ścieżka.
        CurrentPath = Path.GetFullPath(path);
        // Stan zapisany.
        Editor.MarkSaved();
        // Dodajemy do ostatnich.
        _recent?.Add(path);
        // Odświeżamy menu.
        FillRecentMenu();
        // Autozapis niepotrzebny.
        _autosave?.Clear();
        // Odświeżamy okno.
        UpdateFromEditor();
        // Komunikat.
        ShowNotice(string.Format(Ui.FileSaved, Path.GetFileName(path)));
        // Brak błędu.
        return null;
    }

    /// <summary>Saves into the current file, or asks for a name when there is none; false when nothing was saved.</summary>
    // Ctrl+S: zapis pod bieżącą ścieżką albo z oknem wyboru.
    public bool SaveFile() => CurrentPath is { } path ? ReportError(SaveFileAs(path)) : SaveFileWithDialog();

    // Zapis z oknem wyboru pliku.
    private bool SaveFileWithDialog()
    {
        // Okno zapisu.
        using var dialog = new SaveFileDialog
        {
            Title = Ui.FileSaveTitle,
            Filter = Ui.FileFilter,
            DefaultExt = "json",
            AddExtension = true,
            // Proponowana nazwa.
            FileName = SuggestedFileName(),
            // Pytanie przed nadpisaniem pliku.
            OverwritePrompt = true,
        };
        // Wybrano plik: zapisujemy.
        return dialog.ShowDialog(this) == DialogResult.OK && ReportError(SaveFileAs(dialog.FileName));
    }

    // Proponowana nazwa pliku z tytułu schematu.
    private string SuggestedFileName()
    {
        // Tytuł.
        string title = Editor.Diagram.Title.Trim();
        // Znaki niedozwolone w nazwach plików.
        char[] bad = Path.GetInvalidFileNameChars();
        // „schemat” albo tytuł z podkreśleniami zamiast złych znaków.
        return title.Length == 0 ? "schemat" : new string([.. title.Select(c => Array.IndexOf(bad, c) >= 0 ? '_' : c)]);
    }

    // Shows a message from a failed file action; true when there was none.
    private bool ReportError(string? error)
    {
        // Brak błędu…
        if (error is null)
        {
            // …sukces.
            return true;
        }

        // Okno z komunikatem.
        MessageBox.Show(this, error, Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        // Porażka.
        return false;
    }

    // Menu „Otwórz”.
    private void openMenuItem_Click(object? sender, EventArgs e)
    {
        // Użytkownik nie porzuca zmian…
        if (!ConfirmDiscard())
        {
            // …koniec.
            return;
        }

        // Okno otwierania.
        using var dialog = new OpenFileDialog { Title = Ui.FileOpenTitle, Filter = Ui.FileFilter, CheckFileExists = true };
        // Wybrano plik…
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // …otwieramy.
            ReportError(OpenFile(dialog.FileName));
        }
    }

    // Menu „Zapisz”.
    private void saveMenuItem_Click(object? sender, EventArgs e) => SaveFile();

    // Menu „Zapisz jako”.
    private void saveAsMenuItem_Click(object? sender, EventArgs e) => SaveFileWithDialog();

    /// <summary>The menu items of File → Ostatnio otwierane (one per remembered file, or the „(brak)” line).</summary>
    // Pozycje menu ostatnich plików (do testów).
    internal IReadOnlyList<ToolStripMenuItem> RecentMenuItems => recentMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    // Wypełnia menu ostatnich plików.
    private void FillRecentMenu()
    {
        // Czyścimy.
        recentMenu.DropDownItems.Clear();
        // Lista.
        IReadOnlyList<string> items = _recent?.Items ?? [];
        // Pusta…
        if (items.Count == 0)
        {
            // …nieaktywna pozycja „brak”…
            recentMenu.DropDownItems.Add(new ToolStripMenuItem(Ui.MenuRecentEmpty) { Enabled = false });
            // …koniec.
            return;
        }

        // Dla każdej ścieżki…
        foreach (string path in items)
        {
            // …nazwa pliku (& podwojone, bo menu traktuje & jako skrót)…
            string text = Path.GetFileName(path).Replace("&", "&&", StringComparison.Ordinal);
            // …pozycja otwierająca plik…
            var item = new ToolStripMenuItem(text, image: null, (_, _) => OpenRecent(path)) { Tag = path, ToolTipText = path };
            // …dodajemy.
            recentMenu.DropDownItems.Add(item);
        }
    }

    // Otwiera ostatni plik.
    private void OpenRecent(string path)
    {
        // Można porzucić zmiany…
        if (ConfirmDiscard())
        {
            // …otwieramy.
            ReportError(OpenFile(path));
        }
    }

    /// <summary>Writes the autosave copy now (the timer does it a second after the last change); false without a store or an empty document.</summary>
    // Autozapis teraz.
    public bool AutosaveNow()
    {
        // Zatrzymujemy zegar.
        _autosaveTimer?.Stop();
        // Zapis, gdy są zmiany.
        return _autosave is not null && Editor.IsModified && _autosave.Save(Editor.ToDocument());
    }

    /// <summary>Puts back the work saved by the autosave (after a crash), if there is any; says so in the status bar.</summary>
    // Przywraca autozapis po awarii.
    public bool RestoreAutosave()
    {
        // Brak autozapisu…
        if (_autosave?.Load() is not { } document)
        {
            // …fałsz.
            return false;
        }

        // Wczytujemy.
        Editor.LoadDocument(document);
        // To niezapisane zmiany.
        Editor.MarkModified();
        // Bez ścieżki.
        CurrentPath = null;
        // Dopasowujemy widok.
        Canvas.FitToView();
        // Odświeżamy okno.
        UpdateFromEditor();
        // Komunikat.
        ShowNotice(Ui.AutosaveRestored);
        // Sukces.
        return true;
    }

    // Po pokazaniu okna…
    protected override void OnShown(EventArgs e)
    {
        // …metoda bazowa…
        base.OnShown(e);
        // …pusty schemat…
        if (Editor.Diagram.Elements.IsEmpty)
        {
            // …próbujemy przywrócić autozapis.
            RestoreAutosave();
        }
    }
}
