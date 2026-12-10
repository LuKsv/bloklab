using System.ComponentModel;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Files;

namespace BlokLab.WinForms;

// File → Open, Save, Save as, Recent files, the question about unsaved changes and the autosave (WIN-016).
public sealed partial class MainForm
{
    /// <summary>The delay between the last change and the autosave, in milliseconds.</summary>
    public const int AutosaveMilliseconds = 1000;

    private RecentFilesStore? _recent;
    private AutosaveStore? _autosave;
    private System.Windows.Forms.Timer? _autosaveTimer;

    private void InitFiles(RecentFilesStore? recent, AutosaveStore? autosave)
    {
        _recent = recent;
        _autosave = autosave;
        FillRecentMenu();
        if (autosave is null)
        {
            return;
        }

        _autosaveTimer = new System.Windows.Forms.Timer { Interval = AutosaveMilliseconds };
        _autosaveTimer.Tick += (_, _) => AutosaveNow();
        Editor.Changed += (_, _) =>
        {
            if (Editor.IsModified)
            {
                // Every change starts the second again, so a long drag is written once, after it.
                _autosaveTimer.Stop();
                _autosaveTimer.Start();
            }
        };
    }

    /// <summary>The file the document is kept in, or null for a document that was never saved.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? CurrentPath { get; private set; }

    /// <summary>
    /// Asks what to do with unsaved changes: <see cref="DialogResult.Yes"/> saves them, <see cref="DialogResult.No"/> drops them,
    /// anything else cancels. Null (the default, e.g. in tests) means „drop without asking”; the program sets a dialog.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DialogResult>? ConfirmUnsaved { get; set; }

    /// <summary>The question dialog of the program: „Zapisać zmiany?” with Tak, Nie and Anuluj.</summary>
    public DialogResult AskAboutUnsavedChanges() =>
        MessageBox.Show(this, Ui.FileUnsavedQuestion, Ui.FileUnsavedTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

    /// <summary>
    /// Makes room for another document: true when nothing is lost (saved, dropped on purpose or nothing changed),
    /// false when the user cancelled or saving failed.
    /// </summary>
    public bool ConfirmDiscard()
    {
        if (!Editor.IsModified || ConfirmUnsaved is null)
        {
            return true;
        }

        return ConfirmUnsaved() switch
        {
            DialogResult.Yes => SaveFile(),
            DialogResult.No => true,
            _ => false,
        };
    }

    /// <summary>Opens the file in place of the document; returns a Polish message when it cannot be opened, otherwise null.</summary>
    public string? OpenFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        DocumentReadResult result = DocumentFiles.Read(path);
        if (result.Document is not { } document)
        {
            _recent?.Remove(path);
            FillRecentMenu();
            return result.Error;
        }

        Editor.LoadDocument(document);
        CurrentPath = Path.GetFullPath(path);
        _recent?.Add(path);
        FillRecentMenu();
        Canvas.FitToView();
        UpdateFromEditor();
        ShowNotice(string.Format(Ui.FileOpened, Path.GetFileName(path)));
        return null;
    }

    /// <summary>Writes the document to <paramref name="path"/> and makes it the current file; returns a message on failure, otherwise null.</summary>
    public string? SaveFileAs(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string? error = DocumentFiles.Write(path, Editor.ToDocument());
        if (error is not null)
        {
            return error;
        }

        CurrentPath = Path.GetFullPath(path);
        Editor.MarkSaved();
        _recent?.Add(path);
        FillRecentMenu();
        _autosave?.Clear();
        UpdateFromEditor();
        ShowNotice(string.Format(Ui.FileSaved, Path.GetFileName(path)));
        return null;
    }

    /// <summary>Saves into the current file, or asks for a name when there is none; false when nothing was saved.</summary>
    public bool SaveFile() => CurrentPath is { } path ? ReportError(SaveFileAs(path)) : SaveFileWithDialog();

    private bool SaveFileWithDialog()
    {
        using var dialog = new SaveFileDialog
        {
            Title = Ui.FileSaveTitle,
            Filter = Ui.FileFilter,
            DefaultExt = "json",
            AddExtension = true,
            FileName = SuggestedFileName(),
            OverwritePrompt = true,
        };
        return dialog.ShowDialog(this) == DialogResult.OK && ReportError(SaveFileAs(dialog.FileName));
    }

    private string SuggestedFileName()
    {
        string title = Editor.Diagram.Title.Trim();
        char[] bad = Path.GetInvalidFileNameChars();
        return title.Length == 0 ? "schemat" : new string([.. title.Select(c => Array.IndexOf(bad, c) >= 0 ? '_' : c)]);
    }

    // Shows a message from a failed file action; true when there was none.
    private bool ReportError(string? error)
    {
        if (error is null)
        {
            return true;
        }

        MessageBox.Show(this, error, Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }

    private void openMenuItem_Click(object? sender, EventArgs e)
    {
        if (!ConfirmDiscard())
        {
            return;
        }

        using var dialog = new OpenFileDialog { Title = Ui.FileOpenTitle, Filter = Ui.FileFilter, CheckFileExists = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ReportError(OpenFile(dialog.FileName));
        }
    }

    private void saveMenuItem_Click(object? sender, EventArgs e) => SaveFile();

    private void saveAsMenuItem_Click(object? sender, EventArgs e) => SaveFileWithDialog();

    /// <summary>The menu items of File → Ostatnio otwierane (one per remembered file, or the „(brak)” line).</summary>
    internal IReadOnlyList<ToolStripMenuItem> RecentMenuItems => recentMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    private void FillRecentMenu()
    {
        recentMenu.DropDownItems.Clear();
        IReadOnlyList<string> items = _recent?.Items ?? [];
        if (items.Count == 0)
        {
            recentMenu.DropDownItems.Add(new ToolStripMenuItem(Ui.MenuRecentEmpty) { Enabled = false });
            return;
        }

        foreach (string path in items)
        {
            string text = Path.GetFileName(path).Replace("&", "&&", StringComparison.Ordinal);
            var item = new ToolStripMenuItem(text, image: null, (_, _) => OpenRecent(path)) { Tag = path, ToolTipText = path };
            recentMenu.DropDownItems.Add(item);
        }
    }

    private void OpenRecent(string path)
    {
        if (ConfirmDiscard())
        {
            ReportError(OpenFile(path));
        }
    }

    /// <summary>Writes the autosave copy now (the timer does it a second after the last change); false without a store or an empty document.</summary>
    public bool AutosaveNow()
    {
        _autosaveTimer?.Stop();
        return _autosave is not null && Editor.IsModified && _autosave.Save(Editor.ToDocument());
    }

    /// <summary>Puts back the work saved by the autosave (after a crash), if there is any; says so in the status bar.</summary>
    public bool RestoreAutosave()
    {
        if (_autosave?.Load() is not { } document)
        {
            return false;
        }

        Editor.LoadDocument(document);
        Editor.MarkModified();
        CurrentPath = null;
        Canvas.FitToView();
        UpdateFromEditor();
        ShowNotice(Ui.AutosaveRestored);
        return true;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Editor.Diagram.Elements.IsEmpty)
        {
            RestoreAutosave();
        }
    }
}
