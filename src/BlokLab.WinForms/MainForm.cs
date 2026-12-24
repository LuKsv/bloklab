// Biblioteka z atrybutami dla projektanta.
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;
using Microsoft.Win32;

// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

/// <summary>
/// The main window (WIN-004), laid out as the editor page of the website (docs/UX.md §1): menu and tool bar at the top,
/// palette on the left, canvas in the middle, solution on the right, status bar at the bottom; thin flat splitters
/// between the panels. It holds the one <see cref="EditorState"/> (WIN-002) and remembers its size, position, panel
/// widths and theme (docs/UX.md §9.3).
/// </summary>
// Okno główne edytora schematów; klasa częściowa (reszta w MainForm.Designer.cs, .Files.cs, .Export.cs), dziedziczy po SectionShell i realizuje interfejs ISettingsHost.
public sealed partial class MainForm : SectionShell, Settings.ISettingsHost
{
    /// <summary>The palette width at 96 DPI when nothing is remembered.</summary>
    // Domyślna szerokość palety.
    public const int DefaultPaletteWidth = 104;

    /// <summary>The solution panel width at 96 DPI when nothing is remembered.</summary>
    // Domyślna szerokość panelu rozwiązania.
    public const int DefaultSolutionWidth = 360;

    // Domyślny rozmiar okna.
    private static readonly Size DefaultClientSize = new(1024, 700);

    // Nazwa zalogowanego użytkownika.
    private string? _userName;
    // Funkcja: czy system woli ciemny motyw.
    private readonly Func<bool> _systemPrefersDark;
    // Magazyn ustawień okna.
    private readonly WindowSettingsStore? _settings;
    // Wybrany tryb motywu.
    private ThemeMode _themeMode = ThemeMode.System;

    /// <summary>A window that follows the Windows theme setting and remembers nothing.</summary>
    // Konstruktor bez parametrów (dla projektanta Visual Studio).
    public MainForm()
        : this(Theme.SystemPrefersDark)
    {
    }

    /// <summary>
    /// A window with a custom source of the Windows theme setting (for tests); with <paramref name="settings"/> it starts
    /// as it was left and saves its layout when it closes.
    /// </summary>
    // Główny konstruktor z zależnościami (ułatwia testy).
    public MainForm(Func<bool> systemPrefersDark, WindowSettingsStore? settings = null, Files.RecentFilesStore? recent = null, Files.AutosaveStore? autosave = null)
    {
        // Zapamiętujemy funkcję motywu.
        _systemPrefersDark = systemPrefersDark;
        // Zapamiętujemy ustawienia.
        _settings = settings;
        // Stan edytora z napisami.
        Editor = new EditorState(Ui.EditorTexts);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);

        // The layout of the window (menu, tool bar, panels, status bar) is in MainForm.Designer.cs, as made by the
        // Visual Studio designer; sizes there are at 96 DPI and Windows Forms scales them to the monitor (PerMonitorV2).
        InitializeComponent();
        // Wstrzymujemy układ na czas budowy.
        SuspendLayout();
        // Ikona okna.
        Icon = AppIcon.Load();

        // What depends on the DPI, the theme or the editor is set here.
        foreach (ThemeMode mode in Enum.GetValues<ThemeMode>())
        {
            // Pozycja menu motywu.
            themeMenu.DropDownItems.Add(new ToolStripMenuItem(ThemeName(mode), image: null, (_, _) => ThemeMode = mode) { Tag = mode });
        }

        // Menu przykładów.
        FillExamplesMenu();
        // Dla każdego stylu sumatora…
        foreach ((SumStyle style, string name) in new[] { (SumStyle.Signs, Ui.SettingsSumSigns), (SumStyle.FilledField, Ui.SettingsSumFilled) })
        {
            // …pozycja menu.
            sumStyleMenu.DropDownItems.Add(new ToolStripMenuItem(name, image: null, (_, _) => SumStyle = style) { Tag = style });
        }

        // Przycisk „Rozwiąż” wyróżniony.
        solveButton.Tag = ThemeRenderer.PrimaryItem;
        // Marginesy przycisku.
        solveButton.Margin = new Padding(Theme.Space(2), 2, Theme.Space(2), 2);
        // Wypełnienie przycisku.
        solveButton.Padding = new Padding(Theme.Space(3), Theme.Space(1), Theme.Space(3), Theme.Space(1));
        // Wypełnienie paska narzędzi.
        toolStrip.Padding = new Padding(Theme.Space(2), Theme.Space(1), Theme.Space(2), Theme.Space(1));
        // Wypełnienie palety.
        palettePanel.Padding = new Padding(Theme.Space(2));
        // Przyciski palety.
        FillPalette();

        // The canvas, the properties bar and the solution panel need the editor state, so they are made here.
        Canvas = new DiagramCanvas(Editor) { Dock = DockStyle.Fill };
        // Płótno w obszarze roboczym.
        canvasArea.Controls.Add(Canvas);
        // Stan widoku tekstu schematu.
        ScriptState = new ScriptViewState(Editor, Ui.EditorScriptHistoryDescription);
        // Panel tekstu schematu na dole.
        ScriptView = new Scripting.ScriptPanel(ScriptState) { Dock = DockStyle.Bottom, Height = LogicalToDeviceUnits(200) };
        // Zamknięcie panelu chowa go.
        ScriptView.CloseRequested += (_, _) => ScriptVisible = false;
        // Dodajemy panel.
        canvasArea.Controls.Add(ScriptView);
        // Pasek właściwości na dole.
        Properties = new PropertiesBar(Editor) { Dock = DockStyle.Bottom };
        // Dodajemy go.
        canvasArea.Controls.Add(Properties);
        // Stan rozwiązania.
        Solutions = new SolutionState(Editor, Ui.EditorTexts);
        // Stan sprawdzania kroków.
        StepChecks = new StepCheckState(Editor);
        // Pasek wersji i sprawdzania na górze.
        CheckBar = new Checking.StepCheckBar(Editor, StepChecks) { Dock = DockStyle.Top };
        // Dodajemy go.
        canvasArea.Controls.Add(CheckBar);
        // Obrazek zdjęcia do porównania.
        _comparePicture = new PictureBox { Dock = DockStyle.Left, Width = LogicalToDeviceUnits(320), SizeMode = PictureBoxSizeMode.Zoom, Visible = false, AccessibleName = Ui.PhotoCompareSide };
        // Dodajemy go.
        canvasArea.Controls.Add(_comparePicture);
        // Suwak przezroczystości.
        _compareOpacityBar = new TrackBar { Minimum = 0, Maximum = 100, Value = 40, TickFrequency = 10, Dock = DockStyle.Fill, AccessibleName = Ui.PhotoCompareOpacity };
        // Zmiana suwaka zmienia przezroczystość.
        _compareOpacityBar.ValueChanged += (_, _) => CompareOpacity = _compareOpacityBar.Value / 100d;
        // Pasek porównania.
        _compareBar = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(40), Visible = false, Padding = new Padding(Theme.Space(2)), AccessibleName = Ui.PhotoCompareOpacity };
        // Suwak na pasku.
        _compareBar.Controls.Add(_compareOpacityBar);
        // Etykieta suwaka.
        _compareBar.Controls.Add(new Label { Text = Ui.PhotoCompareOpacity, Dock = DockStyle.Left, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, AccessibleName = Ui.PhotoCompareOpacity });
        // Dodajemy pasek.
        canvasArea.Controls.Add(_compareBar);
        // Tryby porównania ze zdjęciem…
        foreach ((Photo.PhotoCompareMode mode, string name) in new[] { (Photo.PhotoCompareMode.Off, Ui.PhotoCompareOff), (Photo.PhotoCompareMode.Overlay, Ui.PhotoCompareOverlay), (Photo.PhotoCompareMode.SideBySide, Ui.PhotoCompareSide) })
        {
            // …pozycje menu.
            photoCompareMenu.DropDownItems.Add(new ToolStripMenuItem(name, image: null, (_, _) => CompareMode = mode) { Tag = mode, Checked = mode == Photo.PhotoCompareMode.Off });
        }

        // Odtwarzanie kroków.
        Playback = new StepPlayback();
        // Podczas odtwarzania pasek wersji znika.
        Playback.Changed += (_, _) => CheckBar.Visible = !Playback.Active;
        // Panel odtwarzania.
        StepPlayer = new Solving.StepPlayerPanel(Playback, WindowsClipboard.SetText) { Dock = DockStyle.Fill };
        // Dodajemy go.
        canvasArea.Controls.Add(StepPlayer);
        // Na wierzch.
        StepPlayer.BringToFront();
        // Nowe rozwiązanie zamyka nieaktualne odtwarzanie.
        Solutions.Changed += (_, _) => CloseStalePlayback();
        // Tryb nauki.
        Learning = new LearningMode();
        // Zaznaczenie w menu odpowiada trybowi.
        Learning.Changed += (_, _) => learningMenuItem.Checked = Learning.Enabled;
        // Panel rozwiązania.
        SolutionPanel = new Solving.SolutionPanel(Editor, Solutions, WindowsClipboard.SetText, Playback, Learning) { Dock = DockStyle.Fill };
        // Prośba o badanie stabilności otwiera okno zadań.
        SolutionPanel.StabilityRequested += (_, e) => ShowTasksWindow(e.Polynomial);
        // Prośba o PDF.
        SolutionPanel.SavePdfRequested += (_, _) => SaveSolutionPdf();
        // Prośba o druk.
        SolutionPanel.PrintRequested += (_, _) => PrintSolution();
        // Panel w prawej części.
        workspace.Panel2.Controls.Add(SolutionPanel);
        // Styl sumatora.
        SumStyle = SumStyle.Signs;
        // Wznawiamy układ.
        ResumeLayout(performLayout: false);
        // Układamy kontrolki.
        PerformLayout();

        // Panel sizes once the splitters have their real width (after DPI scaling of the window).
        Body.Panel1MinSize = LogicalToDeviceUnits(72);
        // Najmniejsza szerokość lewej części.
        Workspace.Panel1MinSize = LogicalToDeviceUnits(160);
        // Najmniejsza szerokość prawej części.
        Workspace.Panel2MinSize = LogicalToDeviceUnits(200);
        // Szerokość palety.
        SetPaletteWidth(LogicalToDeviceUnits(DefaultPaletteWidth));
        // Szerokość panelu rozwiązania.
        SetSolutionWidth(LogicalToDeviceUnits(DefaultSolutionWidth));

        // Skróty klawiszowe.
        Shortcuts = CreateShortcuts();
        // Dymki z komunikatami.
        Toasts = new Toasts.ToastView();
        // Dymki nad paskiem stanu.
        Toasts.Attach(this, () => StatusBar.Height);
        // Komunikat płótna pokazujemy.
        Canvas.Notice += (_, message) => ShowNotice(message);
        // Wklejony obraz otwiera okno zdjęcia.
        Canvas.ImagePasted += (_, image) => ShowPhotoWindow().LoadBitmap(image);
        // Przeciąganie plików, gdy dostępne.
        AllowDrop = DropSupport.Available;
        // Najechanie plikiem: kopiuj albo nic.
        DragEnter += (_, e) => e.Effect = Photo.PhotoDrop.FirstFile(e.Data) is null ? DragDropEffects.None : DragDropEffects.Copy;
        // Upuszczenie pliku: zdjęcie.
        DragDrop += (_, e) => DropPhoto(Photo.PhotoDrop.FirstFile(e.Data));
        // Nasłuchujemy zmian edytora.
        Editor.Changed += OnEditorChanged;
        // Obsługa plików.
        InitFiles(recent, autosave);
        // Odświeżamy okno.
        UpdateFromEditor();
        // Zapisane ustawienia okna…
        if (_settings?.Load() is { } saved)
        {
            // …przywracamy.
            Restore(saved);
        }

        // Motyw.
        ApplyTheme();
        // Zmiana ustawień systemu (np. motywu).
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    /// <summary>The state of the diagram editor (shared with the website through BlokLab.Editing); the window keeps exactly one.</summary>
    // Stan edytora.
    public EditorState Editor { get; }

    /// <summary>
    /// The keyboard shortcuts of the window, from the same registry as the website (<c>BlokLab.Editing</c>): the window
    /// dispatches Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z and Ctrl+Enter; the canvas handles its own keys, described here for the help.
    /// </summary>
    // Rejestr skrótów.
    public ShortcutRegistry Shortcuts { get; }

    /// <summary>The last message shown in the status bar after a key could not do its job, or null.</summary>
    // Ostatni komunikat (do testów).
    internal string? LastNotice { get; private set; }

    // The same ids, keys and descriptions as the website (MainLayout.razor, EditorPage.razor).
    private ShortcutRegistry CreateShortcuts()
    {
        // Nowy rejestr.
        var shortcuts = new ShortcutRegistry();
        // Ctrl+Z: cofnij.
        shortcuts.Register("undo", "z", Ui.ShortcutUndo, () => Editor.Undo(), requiresControlOrMeta: true);
        // Ctrl+Y: ponów.
        shortcuts.Register("redo", "y", Ui.ShortcutRedo, () => Editor.Redo(), requiresControlOrMeta: true);
        // Ctrl+Shift+Z: ponów.
        shortcuts.Register("redo-shift", "z", Ui.ShortcutRedo, () => Editor.Redo(), requiresControlOrMeta: true, requiresShift: true);
        // Shift+?: pomoc skrótów.
        shortcuts.Register("help-shortcuts", Ui.ShortcutHelpKey, Ui.ShortcutHelp, ShowShortcutHelp, requiresShift: true, group: ShortcutGroup.Help);
        // Ctrl+E: tekst schematu.
        shortcuts.Register("editor-script", "e", Ui.ShortcutTextView, () => ScriptVisible = !ScriptVisible, requiresControlOrMeta: true, group: ShortcutGroup.View);
        // Enter: rozwiąż.
        shortcuts.Register("editor-solve", "Enter", Ui.ShortcutSolve, () =>
        {
            Solve();
        }, requiresControlOrMeta: true, group: ShortcutGroup.Solving);
        // Skróty płótna (obsługuje je płótno, tu tylko opis do pomocy).
        (string Id, string Keys, string Description, ShortcutGroup Group)[] canvas =
        [
            ("canvas-add-input", Ui.EditorToolInputShortcut, Ui.ShortcutAddInput, ShortcutGroup.Elements),
            ("canvas-add-output", Ui.EditorToolOutputShortcut, Ui.ShortcutAddOutput, ShortcutGroup.Elements),
            ("canvas-add-block", Ui.EditorToolBlockShortcut, Ui.ShortcutAddBlock, ShortcutGroup.Elements),
            ("canvas-add-sum", Ui.EditorToolSumShortcut, Ui.ShortcutAddSum, ShortcutGroup.Elements),
            ("canvas-feedback", Ui.EditorToolBranchShortcut, Ui.ShortcutAddFeedback, ShortcutGroup.Elements),
            ("canvas-edit", Ui.ShortcutKeysEdit, Ui.ShortcutEditBlock, ShortcutGroup.Editing),
            ("canvas-flip", Ui.ShortcutKeysFlip, Ui.ShortcutFlip, ShortcutGroup.Editing),
            ("canvas-move", Ui.ShortcutKeysMove, Ui.ShortcutMove, ShortcutGroup.Editing),
            ("canvas-next", Ui.ShortcutKeysNext, Ui.ShortcutNextElement, ShortcutGroup.Editing),
            ("canvas-delete", Ui.ShortcutKeysDelete, Ui.ShortcutDelete, ShortcutGroup.Editing),
            ("canvas-copy", Ui.ShortcutKeysCopy, Ui.ShortcutCopy, ShortcutGroup.Editing),
            ("canvas-paste", Ui.ShortcutKeysPaste, Ui.ShortcutPaste, ShortcutGroup.Editing),
            ("canvas-duplicate", Ui.ShortcutKeysDuplicate, Ui.ShortcutDuplicate, ShortcutGroup.Editing),
            ("canvas-cancel", Ui.ShortcutKeysCancel, Ui.ShortcutCancel, ShortcutGroup.Editing),
            ("canvas-fit", Ui.ShortcutKeysFit, Ui.ShortcutFit, ShortcutGroup.View),
            ("canvas-zoom", Ui.ShortcutKeysZoom, Ui.ShortcutZoom, ShortcutGroup.View),
        ];
        // Dla każdego skrótu płótna…
        foreach ((string id, string keys, string description, ShortcutGroup group) in canvas)
        {
            // …dodajemy opis.
            shortcuts.Describe(id, keys, description, group);
        }

        // Rejestr.
        return shortcuts;
    }

    /// <summary>
    /// Dispatches <paramref name="keyData"/> (key and modifiers) to <see cref="Shortcuts"/>; nothing happens while a text
    /// field has the focus (<paramref name="isTextInput"/>), so Ctrl+Z there undoes typing.
    /// </summary>
    // Obsługuje skrót z klawiatury.
    internal bool HandleShortcut(Keys keyData, bool isTextInput)
    {
        // Czy wciśnięto Shift.
        bool shift = (keyData & Keys.Shift) != 0;
        // Nazwa klawisza i wywołanie.
        return KeyNames.Of(keyData, shift) is string key
            && Shortcuts.Dispatch(key, (keyData & Keys.Control) != 0, metaKey: false, shift, isTextInput);
    }

    // Klawisze przed kontrolkami (nadpisanie metody bazowej).
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Ctrl+E also works inside the text view itself, where the other shortcuts are left to the text box.
        if (keyData == (Keys.Control | Keys.E))
        {
            // Przełączamy panel tekstu.
            ScriptVisible = !ScriptVisible;
            // Obsłużono.
            return true;
        }

        // Esc w trybie pełnoekranowym…
        if (keyData == Keys.Escape && SolutionFullScreen && !Playback.Active)
        {
            // …wychodzimy…
            SolutionFullScreen = false;
            // …obsłużono.
            return true;
        }

        // Klawisze odtwarzania…
        if (HandlePlaybackKey(keyData, FocusedControl(this) is TextBoxBase or ComboBox))
        {
            // …obsłużono.
            return true;
        }

        // Skróty bez Alt…
        if ((keyData & Keys.Alt) == 0 && HandleShortcut(keyData, FocusedControl(this) is TextBoxBase or ComboBox))
        {
            // …obsłużono.
            return true;
        }

        // Reszta jak zwykle.
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Left and Right change the step, Escape returns to editing, while the steps are played and no text is being typed.</summary>
    // Klawisze odtwarzania: strzałki i Esc.
    internal bool HandlePlaybackKey(Keys keyData, bool isTextInput)
    {
        // Brak odtwarzania, pole tekstowe albo modyfikator…
        if (!Playback.Active || isTextInput || (keyData & (Keys.Control | Keys.Alt | Keys.Shift)) != 0)
        {
            // …nie obsługujemy.
            return false;
        }

        // Według klawisza…
        switch (keyData & Keys.KeyCode)
        {
            // Strzałka w lewo…
            case Keys.Left:
                // …poprzedni krok…
                Playback.Previous();
                // …obsłużono.
                return true;
            // Strzałka w prawo…
            case Keys.Right:
                // …następny krok…
                Playback.Next();
                // …obsłużono.
                return true;
            // Esc…
            case Keys.Escape:
                // …koniec odtwarzania…
                Playback.Close();
                // …obsłużono.
                return true;
            // Inne…
            default:
                // …nie.
                return false;
        }
    }

    // The steps played belong to a solution; when it is gone (the diagram changed) the player closes.
    private void CloseStalePlayback()
    {
        // Odtwarzane rozwiązanie już nie istnieje…
        if (Playback.Active && !Solutions.Transfers.Any(transfer => ReferenceEquals(transfer.Reduction, Playback.Solution)))
        {
            // …zamykamy odtwarzanie.
            Playback.Close();
        }
    }

    // Kontrolka z fokusem (rekurencyjnie).
    private static Control? FocusedControl(Control root)
    {
        // Ta kontrolka ma fokus…
        if (root.Focused)
        {
            // …zwracamy ją.
            return root;
        }

        // Dla każdego dziecka…
        foreach (Control child in root.Controls)
        {
            // …zawiera fokus…
            if (child.ContainsFocus)
            {
                // …szukamy w nim.
                return FocusedControl(child);
            }
        }

        // Brak.
        return null;
    }

    /// <summary>The short messages in the corner of the window (UX-023).</summary>
    // Atrybut: projektant nie pokazuje tej właściwości.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Toasts.ToastView Toasts { get; }

    // Pokazuje komunikat.
    private void ShowNotice(string message)
    {
        // Zapamiętujemy.
        LastNotice = message;
        // W pasku stanu.
        stateStatus.Text = message;
        // W dymku.
        Toasts.Show(message);
    }

    /// <summary>Raised after „Rozwiąż” (or Ctrl+Enter) has solved the diagram.</summary>
    // Zdarzenie: poproszono o rozwiązanie.
    public event EventHandler? SolveRequested;

    /// <summary>The chosen theme; changing it recolours the window at once.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemeMode ThemeMode
    {
        // Odczyt.
        get => _themeMode;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _themeMode = value;
            // …i stosujemy motyw.
            ApplyTheme();
        }
    }

    /// <summary>The colours in use now.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; } = Theme.Light;

    /// <summary>How summing junctions are drawn on the canvas (View → Summing junction style); remembered between runs.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        // Odczyt z płótna.
        get => Canvas.SumStyle;
        // Zapis…
        set
        {
            // …płótno…
            Canvas.SumStyle = value;
            // …panel rozwiązania…
            SolutionPanel.SumStyle = value;
            // …odtwarzanie…
            StepPlayer.SumStyle = value;
            // …zaznaczenie w menu…
            foreach (ToolStripMenuItem item in SumStyleMenuItems)
            {
                // …przy właściwym stylu.
                item.Checked = item.Tag is SumStyle style && style == value;
            }
        }
    }

    /// <summary>The decimal separator of numbers in the Liczbowo tab: a comma or a dot.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public char DecimalSeparator
    {
        // Odczyt.
        get => SolutionPanel.DecimalSeparator;
        // Zapis: kropka albo przecinek.
        set => SolutionPanel.DecimalSeparator = value == '.' ? '.' : ',';
    }

    /// <summary>Whether numbers of the Liczbowo tab are decimals (true) or fractions (false).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Decimals
    {
        // Odczyt.
        get => SolutionPanel.Decimals;
        // Zapis.
        set => SolutionPanel.Decimals = value;
    }

    /// <summary>Whether the canvas shows the grid.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowGrid
    {
        // Odczyt.
        get => Canvas.ShowGrid;
        // Zapis.
        set => Canvas.ShowGrid = value;
    }

    /// <summary>Whether the program animates (the Windows setting must allow it too).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Animations
    {
        // Odczyt.
        get => Animation.AnimationPolicy.ProgramEnabled;
        // Zapis.
        set => Animation.AnimationPolicy.ProgramEnabled = value;
    }

    // Dział tego okna (jawna implementacja interfejsu).
    Start.StartSection Settings.ISettingsHost.Section => Start.StartSection.Blocks;

    /// <summary>Puts every setting of the settings window back to its default.</summary>
    // Przywraca ustawienia domyślne.
    public void ResetSettings()
    {
        // Motyw systemowy.
        ThemeMode = ThemeMode.System;
        // Znaki przy sumatorze.
        SumStyle = SumStyle.Signs;
        // Przecinek dziesiętny.
        DecimalSeparator = ',';
        // Ułamki zwykłe.
        Decimals = false;
        // Siatka widoczna.
        ShowGrid = true;
        // Animacje włączone.
        Animations = true;
    }

    // Menu „Ustawienia”.
    private void settingsMenuItem_Click(object? sender, EventArgs e) => ShowSettings();

    /// <summary>Opens the settings window (Plik → Ustawienia); the changes apply at once.</summary>
    // Pokazuje okno ustawień.
    public void ShowSettings()
    {
        // Okno ustawień.
        using var window = new Settings.SettingsForm(this);
        // Modalnie.
        window.ShowDialog(this);
    }

    /// <summary>The menu items of View → Summing junction style, in the order Signs, FilledField.</summary>
    // Pozycje menu stylu sumatora (do testów).
    internal IReadOnlyList<ToolStripMenuItem> SumStyleMenuItems => sumStyleMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    /// <summary>The tool bar under the menu.</summary>
    // Pasek narzędzi.
    public ToolStrip Toolbar => toolStrip;

    /// <summary>The logged-in user shown at the right end of the status bar; null hides it.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? UserName
    {
        // Odczyt.
        get => _userName;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _userName = value;
            // …tekst w pasku stanu…
            userStatus.Text = value is null ? string.Empty : string.Format(Ui.AccountStatusFormat, value);
            // …widoczny, gdy jest nazwa.
            userStatus.Visible = value is not null;
        }
    }

    /// <summary>The splitter between the palette and the rest.</summary>
    // Główny podział okna.
    public FlatSplitContainer Body => body;

    /// <summary>The splitter between the canvas and the solution panel.</summary>
    // Podział płótno / rozwiązanie.
    public FlatSplitContainer Workspace => workspace;

    /// <summary>The palette with the element tools.</summary>
    // Paleta.
    public FlowLayoutPanel PalettePanel => palettePanel;

    /// <summary>The area of the canvas (the canvas itself comes in WIN-005).</summary>
    // Obszar płótna.
    public Panel CanvasArea => canvasArea;

    /// <summary>The properties of the selected element, under the canvas.</summary>
    // Pasek właściwości.
    public PropertiesBar Properties { get; }

    /// <summary>The canvas with the diagram (WIN-005).</summary>
    // Płótno schematu.
    public DiagramCanvas Canvas { get; }

    /// <summary>The solution panel on the right.</summary>
    // Panel rozwiązania.
    public Solving.SolutionPanel SolutionPanel { get; }

    /// <summary>The student's own steps: versions, the check and the hint (the model behind <see cref="CheckBar"/>).</summary>
    // Stan sprawdzania kroków.
    public StepCheckState StepChecks { get; }

    /// <summary>The strip above the canvas with the version tabs, "Mój krok", "Podpowiedź" and "Sprawdź".</summary>
    // Pasek wersji.
    public Checking.StepCheckBar CheckBar { get; }

    // Czy panel tekstu jest widoczny.
    private bool _scriptVisible;

    /// <summary>The text of the diagram in BlokScript, kept in step with it (the model behind <see cref="ScriptView"/>).</summary>
    // Stan tekstu schematu.
    public ScriptViewState ScriptState { get; }

    /// <summary>The text view under the canvas; hidden until „Widok tekstowy” (Ctrl+E) is chosen.</summary>
    // Panel tekstu schematu.
    public Scripting.ScriptPanel ScriptView { get; }

    /// <summary>Whether the text view is shown; the menu item is ticked while it is.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ScriptVisible
    {
        // Odczyt.
        get => _scriptVisible;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _scriptVisible = value;
            // …pokazujemy albo chowamy…
            ScriptView.Visible = value;
            // …zaznaczenie w menu…
            scriptMenuItem.Checked = value;
            // …przy pokazaniu…
            if (value)
            {
                // …fokus w polu tekstu.
                ScriptView.TextBox.Focus();
            }
        }
    }

    /// <summary>Learning mode: the steps are shown one by one and the result waits for the last (Widok → Tryb nauki).</summary>
    // Tryb nauki.
    public LearningMode Learning { get; }

    /// <summary>The playback of the steps (the model behind <see cref="StepPlayer"/>).</summary>
    // Odtwarzanie kroków.
    public StepPlayback Playback { get; }

    /// <summary>The player that covers the canvas while the steps are played.</summary>
    // Panel odtwarzania.
    public Solving.StepPlayerPanel StepPlayer { get; }

    /// <summary>The results of „Rozwiąż” (shared logic with the website).</summary>
    // Stan rozwiązania.
    public SolutionState Solutions { get; }

    /// <summary>Solves the diagram when it can be solved (as „Rozwiąż” and Ctrl+Enter) and shows the solution panel.</summary>
    // Rozwiązuje schemat.
    public bool Solve()
    {
        // Pusty albo z błędami…
        if (Editor.Diagram.Elements.IsEmpty || Solutions.BlockedReason(Editor.Diagram) is not null)
        {
            // …fałsz.
            return false;
        }

        // Rozwiązujemy.
        Solutions.Solve();
        // Pokazujemy panel.
        SolutionCollapsed = false;
        // Zdarzenie.
        SolveRequested?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <summary>The tools of the palette, in the order of the website.</summary>
    // Przyciski palety.
    public IReadOnlyList<PaletteTool> PaletteTools => [.. PalettePanel.Controls.OfType<PaletteTool>()];

    /// <summary>„Rozwiąż” in the tool bar.</summary>
    // Przycisk „Rozwiąż” (do testów).
    internal ToolStripButton SolveButton => solveButton;

    /// <summary>„Cofnij” in the tool bar.</summary>
    // Przycisk „Cofnij” (do testów).
    internal ToolStripButton UndoButton => undoButton;

    /// <summary>The menu items of View → Theme, in the order System, Light, Dark.</summary>
    // Pozycje menu motywu (do testów).
    internal IReadOnlyList<ToolStripMenuItem> ThemeMenuItems => themeMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    /// <summary>The texts of the status bar: properties and state.</summary>
    // Teksty paska stanu (do testów).
    internal (string Properties, string State) StatusTexts => (propertiesStatus.Text ?? "", stateStatus.Text ?? "");

    /// <summary>The width of the palette in pixels.</summary>
    // Szerokość palety.
    public int PaletteWidth => Body.SplitterDistance;

    /// <summary>The width of the solution panel in pixels.</summary>
    // Szerokość panelu rozwiązania.
    public int SolutionWidth => Workspace.Width - Workspace.SplitterDistance - Workspace.SplitterWidth;

    /// <summary>Whether the solution panel is hidden (View → Solution panel).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SolutionCollapsed
    {
        // Odczyt.
        get => Workspace.Panel2Collapsed;
        // Zapis…
        set
        {
            // …chowamy panel…
            Workspace.Panel2Collapsed = value;
            // …zaznaczenie w menu.
            solutionPanelMenuItem.Checked = !value;
        }
    }

    /// <summary>
    /// Whether the solution fills the whole window (View → „Rozwiązanie na pełnym ekranie”, F11): the palette and the drawing are hidden,
    /// Esc or F11 brings them back with the sizes they had.
    /// </summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SolutionFullScreen
    {
        // Odczyt.
        get => Workspace.Panel1Collapsed;
        // Zapis…
        set
        {
            // …bez zmian…
            if (value == SolutionFullScreen)
            {
                // …koniec.
                return;
            }

            // …włączenie…
            if (value)
            {
                // …panel rozwiązania musi być widoczny.
                SolutionCollapsed = false;
            }

            // Włączenie…
            if (value)
            {
                // …zapamiętujemy szerokość.
                _lastSolutionWidth = SolutionWidth;
            }

            // The splitters keep their distances while a panel is collapsed, so leaving the mode restores the layout.
            Workspace.Panel1Collapsed = value;
            // Chowamy lewą część (paletę i płótno).
            Body.Panel1Collapsed = value;
            // Zaznaczenie w menu.
            solutionFullScreenMenuItem.Checked = value;
            // Komunikat.
            ShowNotice(value ? Ui.SolutionFullScreenOn : Ui.SolutionFullScreenOff);
        }
    }

    // Menu „Pełny ekran rozwiązania”.
    private void solutionFullScreenMenuItem_Click(object? sender, EventArgs e) => SolutionFullScreen = !SolutionFullScreen;

    /// <summary>The name of a theme as shown in the menu and on the website.</summary>
    // Nazwa trybu motywu.
    public static string ThemeName(ThemeMode mode) => mode switch
    {
        // Jasny.
        ThemeMode.Light => Ui.ThemeLight,
        // Ciemny.
        ThemeMode.Dark => Ui.ThemeDark,
        // Systemowy.
        _ => Ui.ThemeSystem,
    };

    /// <summary>The id of the section opened at the start without the choice screen (Ustawienia, the start screen's box), or null.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? AlwaysSection { get; set; }

    // Menu „Zmień dział”.
    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    /// <summary>What the window would remember now.</summary>
    // Bieżące ustawienia okna do zapisu.
    public WindowSettings CurrentSettings()
    {
        // Położenie okna (przy maksymalizacji: zwykłe położenie).
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        // Rekord ustawień.
        return new WindowSettings(
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height,
            WindowState == FormWindowState.Maximized,
            DeviceToLogical(PaletteWidth),
            DeviceToLogical(SolutionCollapsed || SolutionFullScreen ? _lastSolutionWidth : SolutionWidth),
            SolutionCollapsed,
            _themeMode,
            SumStyle,
            DecimalSeparator,
            Decimals,
            ShowGrid,
            Animations,
            AlwaysSection);
    }

    // Ostatnia szerokość panelu rozwiązania.
    private int _lastSolutionWidth;

    /// <summary>Puts the window as <paramref name="saved"/> says; a position off every screen is ignored.</summary>
    // Przywraca zapisane ustawienia okna.
    public void Restore(WindowSettings saved)
    {
        // Ustawienia nie mogą być null.
        ArgumentNullException.ThrowIfNull(saved);
        // Zapisane położenie.
        var bounds = new Rectangle(saved.Left, saved.Top, saved.Width, saved.Height);
        // Rozmiar poprawny i okno na ekranie…
        if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height
            && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
        {
            // …ręczne położenie…
            StartPosition = FormStartPosition.Manual;
            // …ustawiamy.
            Bounds = bounds;
        }

        // Okno było zmaksymalizowane…
        if (saved.Maximized)
        {
            // …maksymalizujemy.
            WindowState = FormWindowState.Maximized;
        }

        // Szerokość palety.
        SetPaletteWidth(LogicalToDeviceUnits(saved.PaletteWidth));
        // Szerokość panelu rozwiązania.
        SetSolutionWidth(LogicalToDeviceUnits(saved.SolutionWidth));
        // Panel schowany albo nie.
        SolutionCollapsed = saved.SolutionCollapsed;
        // Motyw (nieznany: systemowy).
        _themeMode = Enum.IsDefined(saved.Theme) ? saved.Theme : ThemeMode.System;
        // Styl sumatora.
        SumStyle = Enum.IsDefined(saved.SumStyle) ? saved.SumStyle : SumStyle.Signs;
        // Separator dziesiętny.
        DecimalSeparator = saved.DecimalSeparator == '.' ? '.' : ',';
        // Ułamki dziesiętne.
        Decimals = saved.Decimals;
        // Siatka.
        ShowGrid = saved.ShowGrid;
        // Animacje.
        Animations = saved.Animations;
        // Zawsze ten dział na starcie.
        AlwaysSection = saved.AlwaysSection;
    }

    /// <summary>Sets the palette width in pixels, kept within the window.</summary>
    // Ustawia szerokość palety.
    public void SetPaletteWidth(int width)
    {
        // Największa możliwa.
        int max = Math.Max(Body.Panel1MinSize, Body.Width - Body.Panel2MinSize - Body.SplitterWidth);
        // W granicach.
        Body.SplitterDistance = Math.Clamp(width, Body.Panel1MinSize, max);
    }

    /// <summary>Sets the solution panel width in pixels, kept within the window.</summary>
    // Ustawia szerokość panelu rozwiązania.
    public void SetSolutionWidth(int width)
    {
        // Największa możliwa.
        int max = Math.Max(Workspace.Panel2MinSize, Workspace.Width - Workspace.Panel1MinSize - Workspace.SplitterWidth);
        // W granicach.
        int solution = Math.Clamp(width, Workspace.Panel2MinSize, max);
        // Położenie podziału.
        Workspace.SplitterDistance = Math.Max(Workspace.Panel1MinSize, Workspace.Width - solution - Workspace.SplitterWidth);
        // Zapamiętujemy.
        _lastSolutionWidth = SolutionWidth;
    }

    // Piksele ekranu → piksele przy 96 DPI.
    private int DeviceToLogical(int pixels) => (int)Math.Round(pixels * 96.0 / DeviceDpi);

    // The panel itself is in the designer; its heading and the tools are added here (they need the editor).
    private void FillPalette()
    {
        // Panel palety.
        FlowLayoutPanel palette = palettePanel;
        // Nagłówek palety.
        palette.Controls.Add(new Label
        {
            Text = Ui.EditorPaletteLabel,
            AutoSize = true,
            Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold),
            Margin = new Padding(Theme.Space(1), 0, 0, Theme.Space(2)),
            AccessibleName = Ui.EditorPaletteLabel,
        });
        // Narzędzia: rodzaj, ikona, nazwa, skrót i podpowiedź.
        (EditorTool Tool, string Icon, string Label, string Shortcut, string Hint)[] tools =
        [
            (EditorTool.AddInput, "input", Ui.EditorToolInput, Ui.EditorToolInputShortcut, Ui.EditorToolInputHint),
            (EditorTool.AddOutput, "output", Ui.EditorToolOutput, Ui.EditorToolOutputShortcut, Ui.EditorToolOutputHint),
            (EditorTool.AddBlock, "block", Ui.EditorToolBlock, Ui.EditorToolBlockShortcut, Ui.EditorToolBlockHint),
            (EditorTool.AddSum, "sum", Ui.EditorToolSum, Ui.EditorToolSumShortcut, Ui.EditorToolSumHint),
            (EditorTool.AddBranch, "branch", Ui.EditorToolBranch, Ui.EditorToolBranchShortcut, Ui.EditorToolBranchHint),
        ];
        // Dymki podpowiedzi.
        var tips = new ToolTip();
        // Zwalniamy je z oknem.
        Disposed += (_, _) => tips.Dispose();
        // Dla każdego narzędzia…
        foreach ((EditorTool tool, string icon, string label, string shortcut, string hint) in tools)
        {
            // …przycisk palety…
            var button = new PaletteTool(tool, icon, label, shortcut, hint)
            {
                // Made after the window was scaled, so the size is scaled to the screen here.
                Size = LogicalToDeviceUnits(new Size(88, 58)),
                // …odstęp pod przyciskiem…
                Margin = new Padding(0, 0, 0, Theme.Space(2)),
            };
            // …klik włącza albo wyłącza narzędzie…
            button.Click += (_, _) => Editor.SetTool(Editor.Tool == tool ? EditorTool.Select : tool);
            // …przeciąganie włącza narzędzie…
            button.DragStarting += (_, _) => Editor.SetTool(tool);
            // …dymek…
            tips.SetToolTip(button, hint);
            // …dodajemy.
            palette.Controls.Add(button);
        }
    }


    // Menu „Nowy”.
    private void newMenuItem_Click(object? sender, EventArgs e) => NewDiagram();

    // Menu „Zakończ”.
    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    // Menu „Tryb nauki”.
    private void learningMenuItem_Click(object? sender, EventArgs e) => Learning.Toggle();

    // Menu „Tekst schematu”.
    private void scriptMenuItem_Click(object? sender, EventArgs e) => ScriptVisible = !ScriptVisible;

    // Menu „Tekst zadania”.
    private void textMenuItem_Click(object? sender, EventArgs e) => ShowTextWindow();

    // Menu „Zadania”.
    private void tasksMenuItem_Click(object? sender, EventArgs e) => ShowTasksWindow();

    // Menu „Obwody”.
    private void circuitsMenuItem_Click(object? sender, EventArgs e)
    {
        // Okno obwodów.
        var window = new Pages.CircuitsForm(Palette);
        // Zwalniamy po zamknięciu.
        window.FormClosed += (_, _) => window.Dispose();
        // Pokazujemy.
        window.Show(this);
    }

    // Menu „Ćwiczenia”.
    private void practiceMenuItem_Click(object? sender, EventArgs e)
    {
        // Okno ćwiczeń.
        var window = new Pages.PracticeForm(Palette);
        // Zwalniamy po zamknięciu.
        window.FormClosed += (_, _) => window.Dispose();
        // Pokazujemy.
        window.Show(this);
    }

    // Okno zadań (opcjonalnie od razu badanie stabilności).
    private void ShowTasksWindow(string? stabilityPolynomial = null)
    {
        // Okno zadań.
        var window = new Pages.TasksForm(Palette);
        // Podano wielomian…
        if (stabilityPolynomial is not null)
        {
            // …badanie stabilności.
            window.Study(BlokLab.Engine.Tasks.TaskTypeRegistry.Default.Find("stabilnosc")!, stabilityPolynomial);
        }

        // Zwalniamy po zamknięciu.
        window.FormClosed += (_, _) => window.Dispose();
        // Pokazujemy.
        window.Show(this);
    }

    // Okno tekstu zadania.
    private void ShowTextWindow()
    {
        // Okno.
        var window = new Pages.TextForm(Palette);
        // Zwalniamy po zamknięciu.
        window.FormClosed += (_, _) => window.Dispose();
        // Pokazujemy.
        window.Show(this);
    }

    // Menu „Podgląd wydruku”.
    private void printPreviewMenuItem_Click(object? sender, EventArgs e) => ShowPrintPreview();

    // Menu „Drukuj”.
    private void printMenuItem_Click(object? sender, EventArgs e) => PrintSolution();

    /// <summary>
    /// The printout of the solution of the diagram (title, diagram, result, steps with pictures, Mason, equations), or null when
    /// nothing is solved yet; the notice „Nie ma czego drukować” is shown then.
    /// </summary>
    // Dokument wydruku rozwiązania albo null.
    public Printing.SolutionPrintDocument? CreatePrintDocument()
    {
        // Brak rozwiązania…
        if (Solutions.SolvedDiagram is not Diagram solved || Solutions.Transfers.IsEmpty)
        {
            // …komunikat…
            ShowNotice(Ui.PrintNothing);
            // …null.
            return null;
        }

        // Dokument.
        return new Printing.SolutionPrintDocument(solved, Solutions.Transfers);
    }

    // Podgląd wydruku.
    private void ShowPrintPreview()
    {
        // Dokument (using zwolni go).
        using Printing.SolutionPrintDocument? document = CreatePrintDocument();
        // Brak…
        if (document is null)
        {
            // …koniec.
            return;
        }

        // Okno podglądu.
        using var preview = new PrintPreviewDialog { Document = document, Text = Ui.PrintPreviewTitle, WindowState = FormWindowState.Maximized };
        // Pokazujemy.
        preview.ShowDialog(this);
    }

    // Drukowanie.
    private void PrintSolution()
    {
        // Dokument.
        using Printing.SolutionPrintDocument? document = CreatePrintDocument();
        // Brak…
        if (document is null)
        {
            // …koniec.
            return;
        }

        // Okno drukarki.
        using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
        // Zatwierdzono…
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // …drukujemy.
            document.Print();
        }
    }

    // Menu „Zapisz PDF”.
    private void savePdfMenuItem_Click(object? sender, EventArgs e) => SaveSolutionPdf();

    /// <summary>Saves the solution (the same pages as the print preview) to a PDF chosen in a dialog; says so when nothing is solved.</summary>
    // Zapis PDF z oknem wyboru.
    public void SaveSolutionPdf()
    {
        // Brak rozwiązania…
        if (Solutions.SolvedDiagram is null || Solutions.Transfers.IsEmpty)
        {
            // …komunikat…
            ShowNotice(Ui.PrintNothing);
            // …koniec.
            return;
        }

        // Okno zapisu.
        using var dialog = new SaveFileDialog { Title = Ui.PdfTitle, Filter = Ui.PdfFilter, DefaultExt = "pdf", AddExtension = true, FileName = SuggestedFileName(), OverwritePrompt = true };
        // Wybrano plik…
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // …zapisujemy.
            SaveSolutionPdf(dialog.FileName);
        }
    }

    /// <summary>Writes the PDF of the solution to <paramref name="path"/>; true when it worked.</summary>
    // Zapisuje rozwiązanie jako PDF.
    public bool SaveSolutionPdf(string path)
    {
        // Brak rozwiązania…
        if (Solutions.SolvedDiagram is not Diagram solved || Solutions.Transfers.IsEmpty)
        {
            // …komunikat…
            ShowNotice(Ui.PrintNothing);
            // …fałsz.
            return false;
        }

        // Próbujemy…
        try
        {
            // …zapisać bajty PDF.
            File.WriteAllBytes(path, Printing.SolutionPdfExporter.Render(solved, Solutions.Transfers, Editor.Diagram.Title, Path.GetFileName(path)));
        }
        // Błąd zapisu…
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // …komunikat…
            ShowNotice(Ui.PdfFailed);
            // …fałsz.
            return false;
        }

        // Komunikat.
        ShowNotice(Ui.PdfSaved);
        // Sukces.
        return true;
    }

    // Przycisk „Cofnij”.
    private void undo_Click(object? sender, EventArgs e) => Editor.Undo();

    // Przycisk „Ponów”.
    private void redo_Click(object? sender, EventArgs e) => Editor.Redo();

    // Przycisk „Rozwiąż”.
    private void solveButton_Click(object? sender, EventArgs e) => Solve();

    // Menu „Panel rozwiązania”.
    private void solutionPanelMenuItem_Click(object? sender, EventArgs e) => SolutionCollapsed = !SolutionCollapsed;

    // Menu „Wzór”.
    private void expressionMenuItem_Click(object? sender, EventArgs e) => ShowExpressionWindow();

    // Menu „Powitanie”.
    private void welcomeMenuItem_Click(object? sender, EventArgs e) => ShowWelcome();

    /// <summary>Shows the welcome slides again (Pomoc → Powitanie).</summary>
    // Pokazuje slajdy powitalne.
    public void ShowWelcome()
    {
        // Okno powitania.
        using var slides = new Help.WelcomeForm(Palette);
        // Modalnie.
        _ = slides.ShowDialog(this);
    }

    // Menu „Skróty klawiszowe”.
    private void shortcutsMenuItem_Click(object? sender, EventArgs e) => ShowShortcutHelp();

    /// <summary>Opens the „Skróty klawiszowe” window with the list of <see cref="Shortcuts"/> (Pomoc → Skróty klawiszowe, key „?”).</summary>
    // Pokazuje albo zamyka okno skrótów.
    public void ShowShortcutHelp()
    {
        // Okno już otwarte…
        if (_shortcutHelp is { IsDisposed: false } open)
        {
            // …zamykamy…
            open.Close();
            // …koniec.
            return;
        }

        // Nowe okno.
        var window = new Help.ShortcutHelpForm(Shortcuts, Palette);
        // Zapamiętujemy.
        _shortcutHelp = window;
        // Po zamknięciu…
        window.FormClosed += (_, _) =>
        {
            // …zapominamy…
            _shortcutHelp = null;
            // …zwalniamy.
            window.Dispose();
        };
        // Pokazujemy.
        window.Show(this);
    }

    // Otwarte okno skrótów.
    private Help.ShortcutHelpForm? _shortcutHelp;

    /// <summary>The „Skróty klawiszowe” window while it is open, otherwise null.</summary>
    // Okno skrótów (do testów).
    internal Help.ShortcutHelpForm? ShortcutHelpWindow => _shortcutHelp;

    // Menu „O programie”.
    private void aboutMenuItem_Click(object? sender, EventArgs e)
    {
        // Okno.
        using var window = new Help.AboutForm(Palette);
        // Modalnie.
        window.ShowDialog(this);
    }

    // Menu „Zgłoś problem”.
    private void reportProblemMenuItem_Click(object? sender, EventArgs e)
    {
        // Formularz zgłoszenia.
        using var form = new Diagnostics.ProblemReportForm(Palette);
        // Anulowano…
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            // …koniec.
            return;
        }

        // Okno zapisu zgłoszenia.
        using var dialog = new SaveFileDialog { Filter = Ui.ReportFileFilter, FileName = Ui.ReportFileName };
        // Anulowano…
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            // …koniec.
            return;
        }

        // Tekst schematu, gdy użytkownik się zgodził.
        string? script = form.IncludeDiagram ? ScriptState.Text : null;
        // Zapis zgłoszenia.
        bool saved = Diagnostics.ProblemReport.Save(dialog.FileName, form.Description, Diagnostics.ErrorLog.ForCurrentUser(), script);
        // Komunikat o wyniku.
        _ = MessageBox.Show(this, saved ? string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.ReportSaved, dialog.FileName) : Ui.ReportFailed, Ui.ReportTitle);
    }

    // Nowy schemat.
    private void NewDiagram()
    {
        // Użytkownik nie porzuca zmian…
        if (!ConfirmDiscard())
        {
            // …koniec.
            return;
        }

        // Bez ścieżki.
        CurrentPath = null;
        // Schemat niepusty…
        if (!Editor.Diagram.Elements.IsEmpty || !string.IsNullOrWhiteSpace(Editor.Diagram.Title))
        {
            // …czyścimy (z historią).
            Editor.Load(Diagram.Empty, Ui.EditorHistoryNewDescription);
        }
    }


    // Plik → Przykłady: the examples of the website; opening one fits it into the canvas.
    private void FillExamplesMenu()
    {
        // Menu przykładów.
        ToolStripMenuItem menu = examplesMenu;
        // Dla każdego przykładu…
        foreach (string file in ExampleFiles.FileNames)
        {
            // …tytuł…
            string title = ExampleFiles.Title(file).Replace("&", "&&", StringComparison.Ordinal);
            // …pozycja menu.
            menu.DropDownItems.Add(new ToolStripMenuItem(title, image: null, (_, _) => OpenExample(file)) { Tag = file });
        }
    }

    /// <summary>Opens the example <paramref name="fileName"/> (undoable, like „Otwórz przykład” on the website).</summary>
    // Otwiera przykład.
    public void OpenExample(string fileName)
    {
        // Wczytujemy z historią.
        Editor.Load(ExampleFiles.Load(fileName), string.Format(Ui.EditorHistoryOpenExample, ExampleFiles.Title(fileName)));
        // Dopasowujemy widok.
        Canvas.FitToView();
    }

    // Okno zdjęcia.
    private Photo.PhotoForm? _photoWindow;

    // Menu „Zdjęcie”.
    private void photoMenuItem_Click(object? sender, EventArgs e) => ShowPhotoWindow();

    /// <summary>Opens the „Wczytaj ze zdjęcia” window (one at a time); a recognised diagram opens in this window as a new, editable diagram.</summary>
    // Pokazuje okno zdjęcia (zależności do testów).
    public Photo.PhotoForm ShowPhotoWindow(Photo.PhotoSettingsStore? store = null, Func<string, BlokLab.Engine.Photo.IDiagramRecognizer>? recognizerFactory = null)
    {
        // Już otwarte…
        if (_photoWindow is { IsDisposed: false } open)
        {
            // …na wierzch…
            open.Activate();
            // …zwracamy.
            return open;
        }

        // Nowe okno.
        var window = new Photo.PhotoForm(Palette, store ?? Photo.PhotoSettingsStore.ForCurrentUser(), recognizerFactory);
        // Rozpoznano schemat…
        window.DiagramRecognized += (_, recognized) =>
        {
            // …otwarty…
            if (OpenRecognized(recognized))
            {
                // …zdjęcie jako tło do porównania.
                SetReference(window.SentPicture);
            }
        };
        // Wybór niepewnego elementu zaznacza go.
        window.UncertainSelected += (_, name) => SelectElementNamed(name);
        // Potwierdzenie niepewnego elementu.
        window.UncertainConfirmed += (_, name) => ConfirmUncertain(name ?? string.Empty);
        // Po zamknięciu…
        window.FormClosed += (_, _) =>
        {
            // …zapominamy…
            _photoWindow = null;
            // …zwalniamy.
            window.Dispose();
        };
        // Zapamiętujemy.
        _photoWindow = window;
        // Pokazujemy.
        window.Show(this);
        // Zwracamy.
        return window;
    }

    /// <summary>Opens a diagram read from a photo in place of the document (after the question about unsaved changes); false when the user cancelled.</summary>
    // Otwiera schemat rozpoznany ze zdjęcia.
    public bool OpenRecognized(BlokLab.Engine.Photo.RecognizedDiagram recognized)
    {
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(recognized);
        // Użytkownik nie porzuca zmian…
        if (!ConfirmDiscard())
        {
            // …fałsz.
            return false;
        }

        // Układ automatyczny.
        Diagram diagram = BlokLab.Engine.Diagrams.Layout.AutoLayout.Arrange(recognized.Diagram);
        // Wczytujemy z tytułem.
        Editor.Load(diagram.Title.Length == 0 ? diagram.WithTitle(Ui.PhotoTitle) : diagram, Ui.PhotoHistory);
        // Bez ścieżki.
        CurrentPath = null;
        // Dopasowujemy widok.
        Canvas.FitToView();
        // Odświeżamy.
        UpdateFromEditor();
        // Oznaczamy niepewne elementy.
        MarkUncertain(recognized);
        // Komunikat.
        ShowNotice(_uncertain.Count == 0 ? Ui.PhotoBanner : Ui.PhotoUncertainBanner);
        // Sukces.
        return true;
    }

    /// <summary>Opens the photo window with the dropped file loaded; a notice when there is no file.</summary>
    // Upuszczone zdjęcie.
    public void DropPhoto(string? path)
    {
        // Brak pliku…
        if (path is null)
        {
            // …komunikat…
            ShowNotice(Ui.PhotoDropNothing);
            // …koniec.
            return;
        }

        // Okno zdjęcia z obrazem.
        ShowPhotoWindow().LoadImage(path);
    }

    // Obrazek porównania.
    private PictureBox _comparePicture = null!;
    // Pasek porównania.
    private Panel _compareBar = null!;
    // Suwak przezroczystości.
    private TrackBar _compareOpacityBar = null!;
    // Zdjęcie odniesienia.
    private Bitmap? _reference;
    // Tryb porównania.
    private Photo.PhotoCompareMode _compareMode;

    /// <summary>The photo the diagram was recognised from (what was sent), or null.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? Reference => _reference;

    /// <summary>Keeps the photo of a recognition for comparison (the window owns the copy); the comparison starts beside the diagram.</summary>
    // Ustawia zdjęcie odniesienia.
    public void SetReference(Bitmap? photo)
    {
        // Stare zdjęcie.
        Bitmap? old = _reference;
        // Nowe.
        _reference = photo;
        // Tło płótna.
        Canvas.Backdrop = photo;
        // Obrazek porównania.
        _comparePicture.Image = photo;
        // Zwalniamy stare.
        old?.Dispose();
        // Tryb: obok siebie albo wyłączony.
        CompareMode = photo is null ? Photo.PhotoCompareMode.Off : Photo.PhotoCompareMode.SideBySide;
    }

    /// <summary>How the photo is shown: not at all, under the diagram or beside it; without a photo it stays off (and says why).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Photo.PhotoCompareMode CompareMode
    {
        // Odczyt.
        get => _compareMode;
        // Zapis…
        set
        {
            // …porównanie bez zdjęcia…
            if (value != Photo.PhotoCompareMode.Off && _reference is null)
            {
                // …komunikat…
                ShowNotice(Ui.PhotoCompareNone);
                // …wyłączamy.
                value = Photo.PhotoCompareMode.Off;
            }

            // Zapamiętujemy.
            _compareMode = value;
            // Obrazek obok płótna.
            _comparePicture.Visible = value == Photo.PhotoCompareMode.SideBySide;
            // Pasek przezroczystości przy nakładaniu.
            _compareBar.Visible = value == Photo.PhotoCompareMode.Overlay;
            // Przezroczystość tła płótna.
            Canvas.BackdropOpacity = value == Photo.PhotoCompareMode.Overlay ? (float)CompareOpacity : 0F;
            // Zaznaczenie w menu…
            foreach (ToolStripMenuItem item in photoCompareMenu.DropDownItems.OfType<ToolStripMenuItem>())
            {
                // …przy właściwym trybie.
                item.Checked = (Photo.PhotoCompareMode)item.Tag! == value;
            }
        }
    }

    /// <summary>How opaque the photo under the diagram is, 0 to 1.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double CompareOpacity
    {
        // Odczyt z suwaka.
        get => _compareOpacityBar.Value / 100d;
        // Zapis…
        set
        {
            // …suwak (0–100)…
            _compareOpacityBar.Value = (int)Math.Round(Math.Clamp(value, 0, 1) * 100);
            // …przy nakładaniu…
            if (_compareMode == Photo.PhotoCompareMode.Overlay)
            {
                // …tło płótna.
                Canvas.BackdropOpacity = (float)CompareOpacity;
            }
        }
    }

    private readonly Dictionary<string, string> _uncertain = [];   // element id -> its name when it was marked

    /// <summary>The names of the elements still marked „niepewne”, sorted.</summary>
    // Nazwy niepewnych elementów (posortowane).
    public IReadOnlyList<string> UncertainNames => [.. _uncertain.Values.Order(StringComparer.Ordinal)];

    // Marks the elements the model was unsure about (those whose name is in the diagram).
    private void MarkUncertain(BlokLab.Engine.Photo.RecognizedDiagram recognized)
    {
        // Czyścimy.
        _uncertain.Clear();
        // Dla każdego niepewnego miejsca…
        foreach (BlokLab.Engine.Photo.UncertainPlace place in recognized.Uncertain)
        {
            // …element o tej nazwie istnieje…
            if (place.ElementName is { } name && Editor.Diagram.FindByName(name) is { } element)
            {
                // …zapamiętujemy.
                _uncertain[element.Id] = element.Name;
            }
        }

        // Płótno je wyróżnia.
        Canvas.UncertainIds = new HashSet<string>(_uncertain.Keys);
    }

    /// <summary>Takes the „niepewne” mark off the element with this name; when it was the last one the banner says everything is confirmed.</summary>
    // Potwierdza niepewny element.
    public bool ConfirmUncertain(string name)
    {
        // Id elementu o tej nazwie.
        string? id = _uncertain.FirstOrDefault(pair => pair.Value == name).Key;
        // Brak…
        if (id is null)
        {
            // …fałsz.
            return false;
        }

        // Usuwamy z niepewnych.
        _uncertain.Remove(id);
        // Płótno odświeża wyróżnienie.
        Canvas.UncertainIds = new HashSet<string>(_uncertain.Keys);
        // Wszystko potwierdzone…
        if (_uncertain.Count == 0)
        {
            // …komunikat.
            ShowNotice(Ui.PhotoAllConfirmed);
        }

        // Sukces.
        return true;
    }

    // Forgets the marks of elements that were deleted or renamed (or of another document).
    private void PruneUncertain()
    {
        // Brak niepewnych…
        if (_uncertain.Count == 0)
        {
            // …koniec.
            return;
        }

        // Elementy, których już nie ma albo zmieniły nazwę.
        string[] gone = [.. _uncertain.Where(pair => Editor.Diagram.FindByName(pair.Value)?.Id != pair.Key).Select(pair => pair.Key)];
        // Dla każdego…
        foreach (string id in gone)
        {
            // …usuwamy.
            _uncertain.Remove(id);
        }

        // Coś usunięto…
        if (gone.Length > 0)
        {
            // …płótno odświeża wyróżnienie.
            Canvas.UncertainIds = new HashSet<string>(_uncertain.Keys);
        }
    }

    // Selects the element with this name (the uncertain list of the photo window); nothing when the name is not an element.
    private void SelectElementNamed(string? name)
    {
        // Element o tej nazwie istnieje…
        if (name is not null && Editor.Diagram.FindByName(name) is { } element)
        {
            // …zaznaczamy go.
            Editor.SelectElement(element.Id);
        }
    }

    // Okno wzoru.
    private void ShowExpressionWindow()
    {
        // Okno.
        var window = new Pages.ExpressionForm(Palette);
        // Zwalniamy po zamknięciu.
        window.FormClosed += (_, _) => window.Dispose();
        // Pokazujemy.
        window.Show(this);
    }

    // Reakcja na zmianę schematu.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Aktualizujemy niepewne elementy.
        PruneUncertain();
        // Odświeżamy okno.
        UpdateFromEditor();
    }

    // Title, tools, undo/redo, the solve button and the status bar follow the editor.
    private void UpdateFromEditor()
    {
        // Schemat.
        Diagram diagram = Editor.Diagram;
        // Tytuł.
        string title = diagram.Title.Trim();
        // Tytuł okna.
        string window = title.Length == 0 ? Ui.AppName : string.Format(Ui.WindowTitleWithDiagram, title);
        // Z nazwą pliku, gdy jest.
        Text = CurrentPath is null ? window : string.Format(Ui.WindowTitleWithFile, Path.GetFileName(CurrentPath), window);

        // Dla każdego przycisku palety…
        foreach (PaletteTool tool in PaletteTools)
        {
            // …zaznaczony, gdy to wybrane narzędzie.
            tool.Checked = tool.Tool == Editor.Tool;
        }

        // Cofnij aktywne, gdy jest historia.
        undoButton.Enabled = undoMenuItem.Enabled = Editor.CanUndo;
        // Ponów aktywne, gdy jest historia.
        redoButton.Enabled = redoMenuItem.Enabled = Editor.CanRedo;
        // Podpowiedź cofania z opisem zmiany.
        undoButton.ToolTipText = Editor.CanUndo
            ? string.Format(Ui.EditorUndoTooltip, Editor.UndoDescription, Ui.EditorUndoShortcut)
            : string.Format(Ui.EditorUndoUnavailable, Ui.EditorUndoShortcut);
        // Podpowiedź ponawiania.
        redoButton.ToolTipText = Editor.CanRedo
            ? string.Format(Ui.EditorRedoTooltip, Editor.RedoDescription, Ui.EditorRedoShortcut, Ui.EditorRedoShiftShortcut)
            : string.Format(Ui.EditorRedoUnavailable, Ui.EditorRedoShortcut, Ui.EditorRedoShiftShortcut);

        // Liczba błędów schematu.
        int errors = diagram.Elements.IsEmpty ? 0 : DiagramValidator.Validate(diagram).Count(issue => issue.Severity == IssueSeverity.Error);
        // Czy można rozwiązać.
        bool canSolve = !diagram.Elements.IsEmpty && errors == 0;
        // Przycisk „Rozwiąż”.
        solveButton.Enabled = canSolve;
        // Jego podpowiedź.
        solveButton.ToolTipText = diagram.Elements.IsEmpty
            ? Ui.EditorSolveNeedsDiagram
            : canSolve ? Ui.EditorSolveShortcut : string.Format(Ui.EditorIssuesCount, errors);
        // Ikony paska narzędzi.
        UpdateToolIcons();

        // Opis zaznaczenia.
        string selected = Editor.Selection.Count == 0
            ? Ui.EditorNothingSelected
            : string.Join(", ", diagram.Elements.Where(element => Editor.Selection.Contains(element.Id)).Select(element => element.Name));
        // Stan schematu.
        string state = diagram.Elements.IsEmpty ? Ui.EditorStatusEmpty
            : errors > 0 ? string.Format(Ui.EditorIssuesCount, errors)
            : Ui.EditorStatusOk;
        // Pasek stanu: właściwości.
        propertiesStatus.Text = string.Format(Ui.StatusLine, Ui.EditorPropertiesLabel, selected);
        // Pasek stanu: stan.
        stateStatus.Text = string.Format(Ui.StatusLine, Ui.EditorStatusLabel, state);
    }

    // Stosuje motyw.
    private void ApplyTheme()
    {
        // Paleta kolorów.
        Palette = Theme.Resolve(_themeMode, _systemPrefersDark());
        // Zaznaczenie w menu motywu…
        foreach (ToolStripMenuItem item in ThemeMenuItems)
        {
            // …przy wybranym trybie.
            item.Checked = item.Tag is ThemeMode mode && mode == _themeMode;
        }

        // Kolory kontrolek.
        Theme.Apply(this, Palette);
        // Ikony.
        UpdateToolIcons();
    }

    // The toolbar pictures follow the colours of the theme and the state of the button (UX-022).
    private void UpdateToolIcons()
    {
        // Rozmiar ikon według DPI.
        int size = Math.Max(16, (int)Math.Round(18 * DeviceDpi / 96.0));
        // Rozmiar obrazków paska.
        toolStrip.ImageScalingSize = new Size(size, size);
        // Przyciski z ikonami.
        (ToolStripButton Button, ToolIcon Icon)[] icons =
        [
            (newButton, ToolIcon.New), (openButton, ToolIcon.Open), (saveButton, ToolIcon.Save),
            (undoButton, ToolIcon.Undo), (redoButton, ToolIcon.Redo), (photoButton, ToolIcon.Photo), (solveButton, ToolIcon.Solve),
        ];
        // Dla każdego…
        foreach ((ToolStripButton button, ToolIcon icon) in icons)
        {
            // …kolor: wyszarzony, wyróżniony albo zwykły…
            Color ink = !button.Enabled ? Palette.TextMuted : button.Tag == ThemeRenderer.PrimaryItem ? Palette.AccentText : Palette.Text;
            // …stary obrazek…
            Image? old = button.Image;
            // …nowy…
            button.Image = ToolIcons.Render(icon, size, ink);
            // …zwalniamy stary.
            old?.Dispose();
        }
    }

    // Zmiana ustawień systemu.
    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        // Zmiana wyglądu…
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Accessibility or UserPreferenceCategory.Color && !IsDisposed && (_themeMode == ThemeMode.System || SystemInformation.HighContrast || Palette.HighContrast))
        {
            // …motyw na nowo (w wątku okna).
            BeginInvoke(ApplyTheme);
        }
    }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …kolory (także ramki okna).
        Theme.Apply(this, Palette);
    }

    // Przed zamknięciem…
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // …metoda bazowa…
        base.OnFormClosing(e);
        // …niezapisane zmiany i anulowano…
        if (!e.Cancel && !ConfirmDiscard())
        {
            // …nie zamykamy.
            e.Cancel = true;
        }

        // Zamykamy…
        if (!e.Cancel)
        {
            // …zapisujemy ustawienia…
            _settings?.Save(CurrentSettings());
            // …autozapis niepotrzebny.
            _autosave?.Clear();
        }
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przestajemy słuchać systemu…
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            // …i edytora…
            Editor.Changed -= OnEditorChanged;
            // …zegar…
            _autosaveTimer?.Dispose();
            // …zdjęcie…
            _reference?.Dispose();
            // …ikona.
            Icon?.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
