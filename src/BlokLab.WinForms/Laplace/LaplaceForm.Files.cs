// Biblioteki: kolekcje, atrybuty projektanta, liczby, zapis zadań i pliki.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.WinForms.Files;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// File → New, Open, Save, Save as, Recent, the question about unsaved changes and the autosave every 30 s (LDZ-017).
public partial class LaplaceForm
{
    /// <summary>How often a copy of unsaved tasks is written, in milliseconds.</summary>
    // Co ile autozapis.
    public const int AutosaveMilliseconds = 30_000;

    // Dokument zadań (plik, zmiany).
    private readonly TaskDocument _document = new();
    // Lista ostatnich plików zadań.
    private RecentFilesStore? _recentTasks;
    // Kopia niezapisanych zadań.
    private TaskAutosave? _autosave;
    // Zegar autozapisu.
    private System.Windows.Forms.Timer? _autosaveTimer;
    // Czy tekst jest właśnie wpisywany przez program (to nie zmiana użytkownika).
    private bool _loadingDocument;
    // Oczekiwane wyniki każdego zadania z pliku (zostają przy zapisie).
    private List<ImmutableArray<string>> _setExpected = [];
    // Otwarte zadanie zestawu (−1: żadne).
    private int _openSetIndex = -1;
    // Czy otwarte zadanie zmieniono od otwarcia.
    private bool _openTaskEdited;

    /// <summary>The tasks as a document: their file, whether they changed, the window title.</summary>
    // Atrybut: projektant tego nie zapisuje (dokument zadań).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TaskDocument Document => _document;

    /// <summary>
    /// Asks what to do with unsaved changes: <see cref="DialogResult.Yes"/> saves them, <see cref="DialogResult.No"/> drops
    /// them, anything else cancels. Null (the default, e.g. in tests) means „drop without asking”.
    /// </summary>
    // Atrybut: projektant tego nie zapisuje (pytanie o zmiany).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DialogResult>? ConfirmUnsaved { get; set; }

    /// <summary>Asks whether to bring back the copy left after a crash; null (the default) means yes.</summary>
    // Atrybut: projektant tego nie zapisuje (pytanie o kopię).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<bool>? ConfirmRecover { get; set; }

    /// <summary>Picks a file to open (null: cancelled); the program sets a dialog, tests set a path.</summary>
    // Atrybut: projektant tego nie zapisuje (wybór pliku do otwarcia).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? PickOpenPath { get; set; }

    /// <summary>Picks a file to save to (null: cancelled); the program sets a dialog, tests set a path.</summary>
    // Atrybut: projektant tego nie zapisuje (wybór pliku do zapisu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? PickSavePath { get; set; }

    /// <summary>The recent files of tasks shown in File → Ostatnio otwierane (null: none are remembered).</summary>
    // Atrybut: projektant tego nie zapisuje (ostatnie pliki).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RecentFilesStore? RecentTasks => _recentTasks;

    /// <summary>The menu File → Ostatnio otwierane.</summary>
    // Atrybut: projektant tego nie zapisuje (podmenu ostatnich).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolStripMenuItem RecentMenu => recentTaskMenuItem;

    /// <summary>
    /// Turns on the recent files and the copy every <see cref="AutosaveMilliseconds"/> (both optional, e.g. in a temporary
    /// folder in tests); without this call nothing is written outside the files the user picks.
    /// </summary>
    // Włącza ostatnie pliki i autozapis.
    public void UseFiles(RecentFilesStore? recent, TaskAutosave? autosave)
    {
        // Ostatnie pliki.
        _recentTasks = recent;
        // Kopia.
        _autosave = autosave;
        // Menu ostatnich.
        FillRecentMenu();
        // Stary zegar…
        _autosaveTimer?.Dispose();
        // …bez kopii nie ma nowego.
        _autosaveTimer = null;
        // Kopia jest…
        if (autosave is not null)
        {
            // …zegar co 30 s…
            _autosaveTimer = new System.Windows.Forms.Timer { Interval = AutosaveMilliseconds };
            // …zapisuje kopię…
            _autosaveTimer.Tick += (_, _) => AutosaveNow();
            // …od razu działa.
            _autosaveTimer.Start();
        }
    }

    /// <summary>
    /// The files of the current Windows user (in <c>%AppData%\BlokLab</c>), the dialogs of the program, and the question
    /// about a copy left after a crash when the window is shown; returns this window.
    /// </summary>
    // Pliki i okna dialogowe programu.
    public LaplaceForm UseUserFiles()
    {
        // Folder programu w danych użytkownika.
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab");
        // Ostatnie pliki i kopia.
        UseFiles(new RecentFilesStore(Path.Combine(folder, "ostatnie-zadania.txt")), new TaskAutosave(folder));
        // Pytanie o zmiany.
        ConfirmUnsaved = () => MessageBox.Show(this, Ui.LaplaceUnsavedQuestion, Ui.FileUnsavedTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        // Pytanie o kopię.
        ConfirmRecover = () => MessageBox.Show(this, Ui.LaplaceRecoverQuestion, Ui.LaplaceRecoverTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        // Wybór pliku do otwarcia.
        PickOpenPath = PickWithDialog<OpenFileDialog>;
        // Wybór pliku do zapisu.
        PickSavePath = PickWithDialog<SaveFileDialog>;
        // Wybór pliku PDF.
        PickPdfPath = PickPdfWithDialog;
        // Pytanie o miejsce wstępu w PDF.
        AskIntroOnce = AskIntroWithDialog;
        // Po pokazaniu okna: powitanie działu (raz) i kopia po awarii.
        Shown += (_, _) =>
        {
            // Powitanie przy pierwszym otwarciu działu.
            OfferWelcome(new Help.WelcomeStore(Path.Combine(folder, "powitanie-laplace.txt")));
            // Kopia po awarii.
            RecoverAutosave();
        };
        // To okno.
        return this;
    }

    // Okno wyboru pliku .zad; null: anulowano.
    private string? PickWithDialog<T>()
        where T : FileDialog, new()
    {
        // Okno wyboru.
        using var dialog = new T { Filter = Ui.LaplaceFileFilter, DefaultExt = TaskDocument.Extension, FileName = _document.Path is null ? "" : Path.GetFileName(_document.Path) };
        // Wybrano: ścieżka, inaczej null.
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    /// <summary>The tasks as they are now: the tasks of the set (the open one as edited), or the one task typed, or none.</summary>
    // Bieżące zadania.
    public IReadOnlyList<string> CurrentTasks()
    {
        // Zmiany otwartego zadania do zestawu.
        StoreOpenTask();
        // Zestaw…
        if (_set.Count > 0)
        {
            // …jego zadania.
            return [.. _set.Select(task => task.Text)];
        }

        // Jedno zadanie.
        string text = TypedTask();
        // Puste: nic, inaczej to zadanie.
        return text.Length == 0 ? [] : [text];
    }

    // The equation with the values of the fields as ASCII conditions after commas, e.g. „x'' + x = 0, x(0+) = 1, x'(0+) = 0”.
    private string TypedTask()
    {
        // Równanie.
        string equation = equationEditor.Text.Trim();
        // Puste…
        if (equation.Length == 0)
        {
            // …nic.
            return "";
        }

        // Niewiadoma pól.
        string unknown = _conditionsUnknown.Length > 0 ? _conditionsUnknown : _unknown;
        // Wypełnione pola (numer pola to rząd pochodnej) jako „x'(0+) = wartość”.
        IEnumerable<string> conditions = _conditionBoxes.Select((box, k) => (k, Value: box.Text.Trim())).Where(item => item.Value.Length > 0).Select(item => string.Create(CultureInfo.InvariantCulture, $"{unknown}{new string('\'', item.k)}(0+) = {item.Value}"));
        // Razem po przecinkach.
        return string.Join(", ", conditions.Prepend(equation));
    }

    // Zmiany otwartego zadania zestawu zapisujemy w zestawie.
    private void StoreOpenTask()
    {
        // Nic nie zmieniono albo nic nie jest otwarte…
        if (!_openTaskEdited || _openSetIndex < 0 || _openSetIndex >= _set.Count)
        {
            // …nic.
            return;
        }

        // Nowy tekst.
        string text = TypedTask();
        // Zadanie z nowym tekstem i rodzajem.
        _set[_openSetIndex] = _set[_openSetIndex] with { Text = text, Length = text.Length, Classification = TaskClassifier.Classify(text) };
        // Stan od nowa.
        _setStates[_openSetIndex] = null;
        // Odświeżenie bez otwierania.
        _refreshingSet = true;
        // Nowy napis.
        setList.Items[_openSetIndex] = ItemText(_openSetIndex);
        // Koniec odświeżania.
        _refreshingSet = false;
        // Zapisane.
        _openTaskEdited = false;
    }

    // Zmiana zrobiona przez użytkownika: gwiazdka w tytule.
    private void MarkChanged()
    {
        // Wpisuje program…
        if (_loadingDocument)
        {
            // …to nie zmiana.
            return;
        }

        // Otwarte zadanie zmienione.
        _openTaskEdited = true;
        // Już zaznaczone…
        if (_document.IsModified)
        {
            // …nic więcej.
            return;
        }

        // Zmiana.
        _document.Change();
        // Tytuł z gwiazdką.
        UpdateTitle();
    }

    // Tytuł okna z nazwą pliku.
    private void UpdateTitle() => Text = _document.Title(Ui.LaplaceWindowTitle);

    // Wpisuje zadania przez program (bez gwiazdki).
    private void Loading(Action action)
    {
        // Poprzedni stan (wywołania mogą się zagnieżdżać).
        bool before = _loadingDocument;
        // Wpisuje program.
        _loadingDocument = true;
        // Próbujemy…
        try
        {
            // …wpisać.
            action();
        }
        // Zawsze…
        finally
        {
            // …stan sprzed wywołania.
            _loadingDocument = before;
        }
    }

    // Puts tasks into the window: two or more become the set on the left, one goes into the equation field, none clears it.
    private void ShowTasks(IReadOnlyList<SetTask> tasks, IReadOnlyList<ImmutableArray<string>> expected) => Loading(() =>
    {
        // Oczekiwane wyniki.
        _setExpected = [.. expected];
        // Zestaw…
        if (tasks.Count > 1)
        {
            // …na liście po lewej.
            ShowSet(tasks);
            // Koniec.
            return;
        }

        // Bez zestawu.
        HideSet();
        // Pole równania: zadanie albo puste.
        equationEditor.Text = tasks.Count == 1 ? tasks[0].Text : "";
        // Warunki do pól.
        MoveConditionsToFields();
    });

    // Chowa listę zestawu.
    private void HideSet()
    {
        // Bez zadań i stanów.
        (_set, _setStates, _openSetIndex) = ([], [], -1);
        // Czyścimy bez otwierania.
        _refreshingSet = true;
        // Pusta lista.
        setList.Items.Clear();
        // Koniec odświeżania.
        _refreshingSet = false;
        // Lewa część schowana.
        body.Panel1Collapsed = true;
    }

    /// <summary>Makes room for other tasks: true when nothing is lost, false when the user cancelled or saving failed.</summary>
    // Czy można porzucić bieżące zadania.
    public bool ConfirmDiscard()
    {
        // Bez zmian albo bez pytania…
        if (!_document.IsModified || ConfirmUnsaved is null)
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

    /// <summary>File → Nowe zadania: an empty window without a file (after the question about unsaved changes); false when cancelled.</summary>
    // Nowe zadania.
    public bool NewTasks()
    {
        // Anulowano…
        if (!ConfirmDiscard())
        {
            // …zostajemy.
            return false;
        }

        // Puste okno.
        // Bez oznaczeń niepewnych zadań ze zdjęcia.
        _uncertainTasks = [];
        // Zadania do okna.
        ShowTasks([], []);
        // Bez pliku i zmian.
        _document.Reset(null);
        // Kopia niepotrzebna.
        _autosave?.Clear();
        // Tytuł.
        UpdateTitle();
        // Gotowe.
        return true;
    }

    /// <summary>Opens a <c>.zad</c> file in place of the tasks; a Polish message when it cannot be opened, otherwise null.</summary>
    // Otwiera plik; zwraca komunikat albo null.
    public string? OpenFile(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Tekst pliku i zadania…
        string? error = null;
        // Zadania z pliku.
        ImmutableArray<FileTask>? tasks = null;
        // Próbujemy…
        try
        {
            // …przeczytać i rozłożyć.
            _ = TaskDocument.TryRead(File.ReadAllText(path), out tasks, out error);
        }
        // Brak pliku albo dostępu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …powód.
            error = e is FileNotFoundException or DirectoryNotFoundException ? Ui.LaplaceFileMissing : Ui.LaplaceFileDenied;
        }

        // Błąd…
        if (tasks is not { } read)
        {
            // …z ostatnich…
            _recentTasks?.Remove(path);
            // …menu…
            FillRecentMenu();
            // …komunikat.
            string message = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceOpenFailedFormat, path, error);
            // Pasek stanu.
            statusLabel.Text = message;
            // Zwracamy.
            return message;
        }

        // Zadania do okna.
        // Bez oznaczeń niepewnych zadań ze zdjęcia.
        _uncertainTasks = [];
        // Zadania do okna.
        ShowTasks([.. read.Select(item => item.Task)], [.. read.Select(item => item.Expected)]);
        // Plik bez zmian.
        _document.Reset(path);
        // Do ostatnich.
        RememberFile(path);
        // Pasek stanu.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusOpenedFormat, _document.Name);
        // Bez błędu.
        return null;
    }

    /// <summary>File → Zapisz zadania: to the current file, or asks for one; false when cancelled or not written.</summary>
    // Zapis.
    public bool SaveFile() => _document.Path is { } path ? SaveTo(path) : SaveFileAs();

    /// <summary>File → Zapisz zadania jako…: asks for a file and saves; false when cancelled or not written.</summary>
    // Zapis pod nową nazwą.
    public bool SaveFileAs() => PickSavePath?.Invoke() is { Length: > 0 } path && SaveTo(path);

    /// <summary>Writes the tasks to <paramref name="path"/> (expected results kept) and makes it the file of the window.</summary>
    // Zapis do pliku.
    public bool SaveTo(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Tekst pliku.
        string text = TaskDocument.Write(CurrentTasks(), _setExpected);
        // Próbujemy…
        try
        {
            // …zapisać.
            File.WriteAllText(path, text);
        }
        // Nie da się…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …komunikat.
            statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceSaveFailedFormat, path);
            // Porażka.
            return false;
        }

        // Plik bez zmian.
        _document.Reset(path);
        // Do ostatnich.
        RememberFile(path);
        // Kopia niepotrzebna.
        _autosave?.Clear();
        // Pasek stanu.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusSavedFormat, _document.Name);
        // Sukces.
        return true;
    }

    /// <summary>Writes the copy of unsaved tasks now (what the timer does every 30 s); false without changes or a copy.</summary>
    // Autozapis teraz.
    public bool AutosaveNow() => _document.IsModified && _autosave is { } autosave && autosave.Save(TaskDocument.Write(CurrentTasks(), _setExpected));

    /// <summary>
    /// Brings back the copy left after a crash (when <see cref="ConfirmRecover"/> agrees): the tasks are shown as unsaved
    /// changes without a file; false when there is no copy or it was refused.
    /// </summary>
    // Przywraca kopię po awarii.
    public bool RecoverAutosave()
    {
        // Bez kopii…
        if (_autosave is not { } autosave || !autosave.TryLoad(out string? text) || !TaskDocument.TryRead(text, out ImmutableArray<FileTask>? tasks, out _))
        {
            // …nic.
            return false;
        }

        // Odmowa…
        if (ConfirmRecover?.Invoke() == false)
        {
            // …kopia znika.
            autosave.Clear();
            // Nic.
            return false;
        }

        // Zadania do okna.
        // Bez oznaczeń niepewnych zadań ze zdjęcia.
        _uncertainTasks = [];
        // Zadania do okna.
        ShowTasks([.. tasks.Value.Select(item => item.Task)], [.. tasks.Value.Select(item => item.Expected)]);
        // Bez pliku, ale z niezapisanymi zmianami.
        _document.Reset(null);
        // Zmiana.
        _document.Change();
        // Tytuł z gwiazdką.
        UpdateTitle();
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusRecovered;
        // Sukces.
        return true;
    }

    // Zapamiętuje plik w ostatnich i odświeża tytuł.
    private void RememberFile(string path)
    {
        // Do ostatnich.
        _recentTasks?.Add(path);
        // Menu.
        FillRecentMenu();
        // Tytuł.
        UpdateTitle();
    }

    // Wypełnia podmenu ostatnich plików.
    private void FillRecentMenu()
    {
        // Stare pozycje…
        foreach (ToolStripItem old in recentTaskMenuItem.DropDownItems.Cast<ToolStripItem>().ToList())
        {
            // …usuwamy i zwalniamy.
            old.Dispose();
        }

        // Pliki (albo żadne).
        IReadOnlyList<string> files = _recentTasks?.Items ?? [];
        // Brak…
        if (files.Count == 0)
        {
            // …wyszarzona pozycja.
            recentTaskMenuItem.DropDownItems.Add(new ToolStripMenuItem(Ui.MenuRecentEmpty) { Enabled = false });
            // Koniec.
            return;
        }

        // Każdy plik…
        foreach ((string file, int i) in files.Select((file, i) => (file, i)))
        {
            // …pozycja z numerem i nazwą (pełna ścieżka w podpowiedzi).
            var item = new ToolStripMenuItem(string.Create(CultureInfo.InvariantCulture, $"&{i + 1} {Path.GetFileName(file)}")) { ToolTipText = file };
            // …kliknięcie otwiera.
            item.Click += (_, _) => OpenRecent(file);
            // …do podmenu.
            recentTaskMenuItem.DropDownItems.Add(item);
        }
    }

    // Otwiera plik z ostatnich (po pytaniu o zmiany).
    private void OpenRecent(string file)
    {
        // Anulowano…
        if (!ConfirmDiscard())
        {
            // …nic.
            return;
        }

        // Otwieramy; błąd w okienku, gdy program ma okna dialogowe.
        ShowFileError(OpenFile(file));
    }

    // Komunikat o pliku w okienku (tylko w programie; w testach zostaje pasek stanu).
    private void ShowFileError(string? message)
    {
        // Jest komunikat i okna dialogowe…
        if (message is not null && ConfirmUnsaved is not null)
        {
            // …okienko.
            MessageBox.Show(this, message, Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Picks the PDF file to write (null: cancelled); the program sets a dialog, tests set a path.</summary>
    // Atrybut: projektant tego nie zapisuje (wybór pliku PDF).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? PickPdfPath { get; set; }

    /// <summary>The tasks of the window as tasks of a set (their numbers kept), solved one by one as in the window (LDZ-018).</summary>
    // Bieżące zadania rozwiązane.
    public IReadOnlyList<SolvedSetTask> SolvedTasks()
    {
        // Teksty (zmiany otwartego zadania zapisane w zestawie).
        IReadOnlyList<string> texts = CurrentTasks();
        // Zadania: z zestawu albo jedno z numerem 1.
        IEnumerable<SetTask> tasks = _set.Count > 0 ? _set : texts.Select(text => new SetTask(1, text, 0, text.Length, null, TaskClassifier.Classify(text)));
        // Rozwiązane.
        return SetTaskSolver.SolveAll(tasks, Detail);
    }

    /// <summary>
    /// Writes the PDF of the tasks (File → Zapisz PDF, LDZ-018) to <paramref name="path"/>: every step and the plot, or only
    /// the results; false with a message in the status bar when there are no tasks, no fonts, or the file cannot be written.
    /// With „Wstęp teoretyczny” on, the full PDF has the introduction once at the beginning (<paramref name="introOnce"/>)
    /// or at every task (LDZ-033).
    /// </summary>
    // Zapisuje PDF zadań.
    public bool SavePdf(string path, bool resultsOnly, bool introOnce = true)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Rozwiązane zadania.
        IReadOnlyList<SolvedSetTask> tasks = SolvedTasks();
        // Brak…
        if (tasks.Count == 0)
        {
            // …komunikat.
            statusLabel.Text = Ui.LaplacePdfNothing;
            // Porażka.
            return false;
        }

        // Nazwa zestawu: plik bez rozszerzenia albo „Zestaw zadań”.
        string name = _document.Path is { } file ? Path.GetFileNameWithoutExtension(file) : Ui.LaplacePdfUntitled;
        // Plik PDF (jak w zeszycie, gdy w oknie wybrano zeszyt)…
        if (Printing.TaskSetPdfExporter.Render(name, tasks, resultsOnly, _notebook, _theoryIntro ? _theoryLevel : null, introOnce) is not { } pdf)
        {
            // …bez czcionek.
            statusLabel.Text = Ui.LaplacePdfNoFonts;
            // Porażka.
            return false;
        }

        // Próbujemy…
        try
        {
            // …zapisać.
            File.WriteAllBytes(path, pdf);
        }
        // Nie da się…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …komunikat.
            statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceSaveFailedFormat, path);
            // Porażka.
            return false;
        }

        // Pasek stanu.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusPdfSavedFormat, Path.GetFileName(path));
        // Sukces.
        return true;
    }

    // Wybór pliku i zapis PDF.
    private void SavePdfWithDialog(bool resultsOnly)
    {
        // Miejsce wstępu: pytanie tylko dla pełnego PDF ze wstępem (anulowano: koniec)…
        bool? once = _theoryIntro && !resultsOnly ? AskIntroOnce?.Invoke() : true;
        // …anulowano…
        if (once is not bool introOnce)
        {
            // …nic nie zapisujemy.
            return;
        }

        // Wybrano plik…
        if (PickPdfPath?.Invoke() is { Length: > 0 } path)
        {
            // …zapis.
            SavePdf(path, resultsOnly, introOnce);
        }
    }

    // Okno wyboru pliku PDF; null: anulowano.
    private string? PickPdfWithDialog()
    {
        // Okno zapisu.
        using var dialog = new SaveFileDialog { Filter = Ui.PdfFilter, DefaultExt = ".pdf", FileName = (_document.Path is { } file ? Path.GetFileNameWithoutExtension(file) : Ui.LaplacePdfUntitled) + ".pdf" };
        // Wybrano: ścieżka, inaczej null.
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    // Menu „Zapisz rozwiązanie jako PDF…”.
    private void savePdfMenuItem_Click(object? sender, EventArgs e) => SavePdfWithDialog(resultsOnly: false);

    // Menu „Zapisz PDF: tylko wyniki…”.
    private void savePdfResultsMenuItem_Click(object? sender, EventArgs e) => SavePdfWithDialog(resultsOnly: true);

    // Menu „Nowe zadania”.
    private void newTaskMenuItem_Click(object? sender, EventArgs e) => NewTasks();

    // Menu „Otwórz zadania…”.
    private void openTaskMenuItem_Click(object? sender, EventArgs e)
    {
        // Pytanie o zmiany i wybór pliku…
        if (ConfirmDiscard() && PickOpenPath?.Invoke() is { Length: > 0 } path)
        {
            // …otwieramy.
            ShowFileError(OpenFile(path));
        }
    }

    // Menu „Zapisz zadania”.
    private void saveTaskMenuItem_Click(object? sender, EventArgs e) => SaveFile();

    // Menu „Zapisz zadania jako…”.
    private void saveTaskAsMenuItem_Click(object? sender, EventArgs e) => SaveFileAs();
}
