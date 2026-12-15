using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;
using Microsoft.Win32;

namespace BlokLab.WinForms;

/// <summary>
/// The main window (WIN-004), laid out as the editor page of the website (docs/UX.md §1): menu and tool bar at the top,
/// palette on the left, canvas in the middle, solution on the right, status bar at the bottom; thin flat splitters
/// between the panels. It holds the one <see cref="EditorState"/> (WIN-002) and remembers its size, position, panel
/// widths and theme (docs/UX.md §9.3).
/// </summary>
public sealed partial class MainForm : SectionShell
{
    /// <summary>The palette width at 96 DPI when nothing is remembered.</summary>
    public const int DefaultPaletteWidth = 104;

    /// <summary>The solution panel width at 96 DPI when nothing is remembered.</summary>
    public const int DefaultSolutionWidth = 360;

    private static readonly Size DefaultClientSize = new(1024, 700);

    private string? _userName;
    private readonly Func<bool> _systemPrefersDark;
    private readonly WindowSettingsStore? _settings;
    private ThemeMode _themeMode = ThemeMode.System;

    /// <summary>A window that follows the Windows theme setting and remembers nothing.</summary>
    public MainForm()
        : this(Theme.SystemPrefersDark)
    {
    }

    /// <summary>
    /// A window with a custom source of the Windows theme setting (for tests); with <paramref name="settings"/> it starts
    /// as it was left and saves its layout when it closes.
    /// </summary>
    public MainForm(Func<bool> systemPrefersDark, WindowSettingsStore? settings = null, Files.RecentFilesStore? recent = null, Files.AutosaveStore? autosave = null)
    {
        _systemPrefersDark = systemPrefersDark;
        _settings = settings;
        Editor = new EditorState(Ui.EditorTexts);
        Font = new Font(Theme.UiFontFamily, 9F);

        // The layout of the window (menu, tool bar, panels, status bar) is in MainForm.Designer.cs, as made by the
        // Visual Studio designer; sizes there are at 96 DPI and Windows Forms scales them to the monitor (PerMonitorV2).
        InitializeComponent();
        SuspendLayout();
        Icon = AppIcon.Load();

        // What depends on the DPI, the theme or the editor is set here.
        foreach (ThemeMode mode in Enum.GetValues<ThemeMode>())
        {
            themeMenu.DropDownItems.Add(new ToolStripMenuItem(ThemeName(mode), image: null, (_, _) => ThemeMode = mode) { Tag = mode });
        }

        FillExamplesMenu();
        foreach ((SumStyle style, string name) in new[] { (SumStyle.Signs, Ui.SettingsSumSigns), (SumStyle.FilledField, Ui.SettingsSumFilled) })
        {
            sumStyleMenu.DropDownItems.Add(new ToolStripMenuItem(name, image: null, (_, _) => SumStyle = style) { Tag = style });
        }

        solveButton.Tag = ThemeRenderer.PrimaryItem;
        solveButton.Margin = new Padding(Theme.Space(2), 2, Theme.Space(2), 2);
        solveButton.Padding = new Padding(Theme.Space(3), Theme.Space(1), Theme.Space(3), Theme.Space(1));
        toolStrip.Padding = new Padding(Theme.Space(2), Theme.Space(1), Theme.Space(2), Theme.Space(1));
        palettePanel.Padding = new Padding(Theme.Space(2));
        FillPalette();

        // The canvas, the properties bar and the solution panel need the editor state, so they are made here.
        Canvas = new DiagramCanvas(Editor) { Dock = DockStyle.Fill };
        canvasArea.Controls.Add(Canvas);
        EmptyState = new EmptyStatePanel { Visible = false };
        canvasArea.Controls.Add(EmptyState);
        EmptyState.BringToFront();
        canvasArea.Resize += (_, _) => EmptyState.CenterIn(canvasArea.ClientSize);
        EmptyState.DrawRequested += (_, _) =>
        {
            Editor.SetTool(EditorTool.AddBlock);
            Canvas.Focus();
        };
        EmptyState.PhotoRequested += (_, _) => ShowPhotoWindow();
        EmptyState.ExampleRequested += (_, _) => ShowExampleChoice(EmptyState.ExampleButton);
        ScriptState = new ScriptViewState(Editor, Ui.EditorScriptHistoryDescription);
        ScriptView = new Scripting.ScriptPanel(ScriptState) { Dock = DockStyle.Bottom, Height = LogicalToDeviceUnits(200) };
        ScriptView.CloseRequested += (_, _) => ScriptVisible = false;
        canvasArea.Controls.Add(ScriptView);
        Properties = new PropertiesBar(Editor) { Dock = DockStyle.Bottom };
        canvasArea.Controls.Add(Properties);
        Solutions = new SolutionState(Editor, Ui.EditorTexts);
        StepChecks = new StepCheckState(Editor);
        CheckBar = new Checking.StepCheckBar(Editor, StepChecks) { Dock = DockStyle.Top };
        canvasArea.Controls.Add(CheckBar);
        _comparePicture = new PictureBox { Dock = DockStyle.Left, Width = LogicalToDeviceUnits(320), SizeMode = PictureBoxSizeMode.Zoom, Visible = false, AccessibleName = Ui.PhotoCompareSide };
        canvasArea.Controls.Add(_comparePicture);
        _compareOpacityBar = new TrackBar { Minimum = 0, Maximum = 100, Value = 40, TickFrequency = 10, Dock = DockStyle.Fill, AccessibleName = Ui.PhotoCompareOpacity };
        _compareOpacityBar.ValueChanged += (_, _) => CompareOpacity = _compareOpacityBar.Value / 100d;
        _compareBar = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(40), Visible = false, Padding = new Padding(Theme.Space(2)), AccessibleName = Ui.PhotoCompareOpacity };
        _compareBar.Controls.Add(_compareOpacityBar);
        _compareBar.Controls.Add(new Label { Text = Ui.PhotoCompareOpacity, Dock = DockStyle.Left, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, AccessibleName = Ui.PhotoCompareOpacity });
        canvasArea.Controls.Add(_compareBar);
        foreach ((Photo.PhotoCompareMode mode, string name) in new[] { (Photo.PhotoCompareMode.Off, Ui.PhotoCompareOff), (Photo.PhotoCompareMode.Overlay, Ui.PhotoCompareOverlay), (Photo.PhotoCompareMode.SideBySide, Ui.PhotoCompareSide) })
        {
            photoCompareMenu.DropDownItems.Add(new ToolStripMenuItem(name, image: null, (_, _) => CompareMode = mode) { Tag = mode, Checked = mode == Photo.PhotoCompareMode.Off });
        }

        Playback = new StepPlayback();
        Playback.Changed += (_, _) => CheckBar.Visible = !Playback.Active;
        StepPlayer = new Solving.StepPlayerPanel(Playback, WindowsClipboard.SetText) { Dock = DockStyle.Fill };
        canvasArea.Controls.Add(StepPlayer);
        StepPlayer.BringToFront();
        Solutions.Changed += (_, _) => CloseStalePlayback();
        Learning = new LearningMode();
        Learning.Changed += (_, _) => learningMenuItem.Checked = Learning.Enabled;
        SolutionPanel = new Solving.SolutionPanel(Editor, Solutions, WindowsClipboard.SetText, Playback, Learning) { Dock = DockStyle.Fill };
        SolutionPanel.StabilityRequested += (_, e) => ShowTasksWindow(e.Polynomial);
        SolutionPanel.SavePdfRequested += (_, _) => SaveSolutionPdf();
        SolutionPanel.PrintRequested += (_, _) => PrintSolution();
        workspace.Panel2.Controls.Add(SolutionPanel);
        SumStyle = SumStyle.Signs;
        ResumeLayout(performLayout: false);
        PerformLayout();

        // Panel sizes once the splitters have their real width (after DPI scaling of the window).
        Body.Panel1MinSize = LogicalToDeviceUnits(72);
        Workspace.Panel1MinSize = LogicalToDeviceUnits(160);
        Workspace.Panel2MinSize = LogicalToDeviceUnits(200);
        SetPaletteWidth(LogicalToDeviceUnits(DefaultPaletteWidth));
        SetSolutionWidth(LogicalToDeviceUnits(DefaultSolutionWidth));

        Shortcuts = CreateShortcuts();
        Toasts = new Toasts.ToastView();
        Toasts.Attach(this, () => StatusBar.Height);
        Canvas.Notice += (_, message) => ShowNotice(message);
        Canvas.ImagePasted += (_, image) => ShowPhotoWindow().LoadBitmap(image);
        AllowDrop = true;
        DragEnter += (_, e) => e.Effect = Photo.PhotoDrop.FirstFile(e.Data) is null ? DragDropEffects.None : DragDropEffects.Copy;
        DragDrop += (_, e) => DropPhoto(Photo.PhotoDrop.FirstFile(e.Data));
        Editor.Changed += OnEditorChanged;
        InitFiles(recent, autosave);
        UpdateFromEditor();
        if (_settings?.Load() is { } saved)
        {
            Restore(saved);
        }

        ApplyTheme();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    /// <summary>The state of the diagram editor (shared with the website through BlokLab.Editing); the window keeps exactly one.</summary>
    public EditorState Editor { get; }

    /// <summary>
    /// The keyboard shortcuts of the window, from the same registry as the website (<c>BlokLab.Editing</c>): the window
    /// dispatches Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z and Ctrl+Enter; the canvas handles its own keys, described here for the help.
    /// </summary>
    public ShortcutRegistry Shortcuts { get; }

    /// <summary>The last message shown in the status bar after a key could not do its job, or null.</summary>
    internal string? LastNotice { get; private set; }

    // The same ids, keys and descriptions as the website (MainLayout.razor, EditorPage.razor).
    private ShortcutRegistry CreateShortcuts()
    {
        var shortcuts = new ShortcutRegistry();
        shortcuts.Register("undo", "z", Ui.ShortcutUndo, () => Editor.Undo(), requiresControlOrMeta: true);
        shortcuts.Register("redo", "y", Ui.ShortcutRedo, () => Editor.Redo(), requiresControlOrMeta: true);
        shortcuts.Register("redo-shift", "z", Ui.ShortcutRedo, () => Editor.Redo(), requiresControlOrMeta: true, requiresShift: true);
        shortcuts.Register("help-shortcuts", Ui.ShortcutHelpKey, Ui.ShortcutHelp, ShowShortcutHelp, requiresShift: true, group: ShortcutGroup.Help);
        shortcuts.Register("editor-script", "e", Ui.ShortcutTextView, () => ScriptVisible = !ScriptVisible, requiresControlOrMeta: true, group: ShortcutGroup.View);
        shortcuts.Register("editor-solve", "Enter", Ui.ShortcutSolve, () =>
        {
            Solve();
        }, requiresControlOrMeta: true, group: ShortcutGroup.Solving);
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
        foreach ((string id, string keys, string description, ShortcutGroup group) in canvas)
        {
            shortcuts.Describe(id, keys, description, group);
        }

        return shortcuts;
    }

    /// <summary>
    /// Dispatches <paramref name="keyData"/> (key and modifiers) to <see cref="Shortcuts"/>; nothing happens while a text
    /// field has the focus (<paramref name="isTextInput"/>), so Ctrl+Z there undoes typing.
    /// </summary>
    internal bool HandleShortcut(Keys keyData, bool isTextInput)
    {
        bool shift = (keyData & Keys.Shift) != 0;
        return KeyNames.Of(keyData, shift) is string key
            && Shortcuts.Dispatch(key, (keyData & Keys.Control) != 0, metaKey: false, shift, isTextInput);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Ctrl+E also works inside the text view itself, where the other shortcuts are left to the text box.
        if (keyData == (Keys.Control | Keys.E))
        {
            ScriptVisible = !ScriptVisible;
            return true;
        }

        if (keyData == Keys.Escape && SolutionFullScreen && !Playback.Active)
        {
            SolutionFullScreen = false;
            return true;
        }

        if (HandlePlaybackKey(keyData, FocusedControl(this) is TextBoxBase or ComboBox))
        {
            return true;
        }

        if ((keyData & Keys.Alt) == 0 && HandleShortcut(keyData, FocusedControl(this) is TextBoxBase or ComboBox))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Left and Right change the step, Escape returns to editing, while the steps are played and no text is being typed.</summary>
    internal bool HandlePlaybackKey(Keys keyData, bool isTextInput)
    {
        if (!Playback.Active || isTextInput || (keyData & (Keys.Control | Keys.Alt | Keys.Shift)) != 0)
        {
            return false;
        }

        switch (keyData & Keys.KeyCode)
        {
            case Keys.Left:
                Playback.Previous();
                return true;
            case Keys.Right:
                Playback.Next();
                return true;
            case Keys.Escape:
                Playback.Close();
                return true;
            default:
                return false;
        }
    }

    // The steps played belong to a solution; when it is gone (the diagram changed) the player closes.
    private void CloseStalePlayback()
    {
        if (Playback.Active && !Solutions.Transfers.Any(transfer => ReferenceEquals(transfer.Reduction, Playback.Solution)))
        {
            Playback.Close();
        }
    }

    private static Control? FocusedControl(Control root)
    {
        if (root.Focused)
        {
            return root;
        }

        foreach (Control child in root.Controls)
        {
            if (child.ContainsFocus)
            {
                return FocusedControl(child);
            }
        }

        return null;
    }

    /// <summary>The short messages in the corner of the window (UX-023).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Toasts.ToastView Toasts { get; }

    private void ShowNotice(string message)
    {
        LastNotice = message;
        stateStatus.Text = message;
        Toasts.Show(message);
    }

    /// <summary>Raised after „Rozwiąż” (or Ctrl+Enter) has solved the diagram.</summary>
    public event EventHandler? SolveRequested;

    /// <summary>The chosen theme; changing it recolours the window at once.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemeMode ThemeMode
    {
        get => _themeMode;
        set
        {
            _themeMode = value;
            ApplyTheme();
        }
    }

    /// <summary>The colours in use now.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; } = Theme.Light;

    /// <summary>How summing junctions are drawn on the canvas (View → Summing junction style); remembered between runs.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        get => Canvas.SumStyle;
        set
        {
            Canvas.SumStyle = value;
            SolutionPanel.SumStyle = value;
            StepPlayer.SumStyle = value;
            foreach (ToolStripMenuItem item in SumStyleMenuItems)
            {
                item.Checked = item.Tag is SumStyle style && style == value;
            }
        }
    }

    /// <summary>The decimal separator of numbers in the Liczbowo tab: a comma or a dot.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public char DecimalSeparator
    {
        get => SolutionPanel.DecimalSeparator;
        set => SolutionPanel.DecimalSeparator = value == '.' ? '.' : ',';
    }

    /// <summary>Whether numbers of the Liczbowo tab are decimals (true) or fractions (false).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Decimals
    {
        get => SolutionPanel.Decimals;
        set => SolutionPanel.Decimals = value;
    }

    /// <summary>Whether the canvas shows the grid.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowGrid
    {
        get => Canvas.ShowGrid;
        set => Canvas.ShowGrid = value;
    }

    /// <summary>Whether the program animates (the Windows setting must allow it too).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Animations
    {
        get => Animation.AnimationPolicy.ProgramEnabled;
        set => Animation.AnimationPolicy.ProgramEnabled = value;
    }

    /// <summary>Puts every setting of the settings window back to its default.</summary>
    public void ResetSettings()
    {
        ThemeMode = ThemeMode.System;
        SumStyle = SumStyle.Signs;
        DecimalSeparator = ',';
        Decimals = false;
        ShowGrid = true;
        Animations = true;
    }

    private void settingsMenuItem_Click(object? sender, EventArgs e) => ShowSettings();

    /// <summary>Opens the settings window (Plik → Ustawienia); the changes apply at once.</summary>
    public void ShowSettings()
    {
        using var window = new Settings.SettingsForm(this);
        window.ShowDialog(this);
    }

    /// <summary>The menu items of View → Summing junction style, in the order Signs, FilledField.</summary>
    internal IReadOnlyList<ToolStripMenuItem> SumStyleMenuItems => sumStyleMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    /// <summary>The tool bar under the menu.</summary>
    public ToolStrip Toolbar => toolStrip;

    /// <summary>The logged-in user shown at the right end of the status bar; null hides it.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? UserName
    {
        get => _userName;
        set
        {
            _userName = value;
            userStatus.Text = value is null ? string.Empty : string.Format(Ui.AccountStatusFormat, value);
            userStatus.Visible = value is not null;
        }
    }

    /// <summary>The splitter between the palette and the rest.</summary>
    public FlatSplitContainer Body => body;

    /// <summary>The splitter between the canvas and the solution panel.</summary>
    public FlatSplitContainer Workspace => workspace;

    /// <summary>The palette with the element tools.</summary>
    public FlowLayoutPanel PalettePanel => palettePanel;

    /// <summary>The area of the canvas (the canvas itself comes in WIN-005).</summary>
    public Panel CanvasArea => canvasArea;

    /// <summary>The properties of the selected element, under the canvas.</summary>
    public PropertiesBar Properties { get; }

    /// <summary>The canvas with the diagram (WIN-005).</summary>
    public DiagramCanvas Canvas { get; }

    /// <summary>The solution panel on the right.</summary>
    public Solving.SolutionPanel SolutionPanel { get; }

    /// <summary>The student's own steps: versions, the check and the hint (the model behind <see cref="CheckBar"/>).</summary>
    public StepCheckState StepChecks { get; }

    /// <summary>The strip above the canvas with the version tabs, "Mój krok", "Podpowiedź" and "Sprawdź".</summary>
    public Checking.StepCheckBar CheckBar { get; }

    private bool _scriptVisible;

    /// <summary>The text of the diagram in BlokScript, kept in step with it (the model behind <see cref="ScriptView"/>).</summary>
    public ScriptViewState ScriptState { get; }

    /// <summary>The text view under the canvas; hidden until „Widok tekstowy” (Ctrl+E) is chosen.</summary>
    public Scripting.ScriptPanel ScriptView { get; }

    /// <summary>Whether the text view is shown; the menu item is ticked while it is.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ScriptVisible
    {
        get => _scriptVisible;
        set
        {
            _scriptVisible = value;
            ScriptView.Visible = value;
            scriptMenuItem.Checked = value;
            if (value)
            {
                ScriptView.TextBox.Focus();
            }
        }
    }

    /// <summary>Learning mode: the steps are shown one by one and the result waits for the last (Widok → Tryb nauki).</summary>
    public LearningMode Learning { get; }

    /// <summary>The playback of the steps (the model behind <see cref="StepPlayer"/>).</summary>
    public StepPlayback Playback { get; }

    /// <summary>The player that covers the canvas while the steps are played.</summary>
    public Solving.StepPlayerPanel StepPlayer { get; }

    /// <summary>The results of „Rozwiąż” (shared logic with the website).</summary>
    public SolutionState Solutions { get; }

    /// <summary>Solves the diagram when it can be solved (as „Rozwiąż” and Ctrl+Enter) and shows the solution panel.</summary>
    public bool Solve()
    {
        if (Editor.Diagram.Elements.IsEmpty || Solutions.BlockedReason(Editor.Diagram) is not null)
        {
            return false;
        }

        Solutions.Solve();
        SolutionCollapsed = false;
        SolveRequested?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>The tools of the palette, in the order of the website.</summary>
    public IReadOnlyList<PaletteTool> PaletteTools => [.. PalettePanel.Controls.OfType<PaletteTool>()];

    /// <summary>„Rozwiąż” in the tool bar.</summary>
    internal ToolStripButton SolveButton => solveButton;

    /// <summary>„Cofnij” in the tool bar.</summary>
    internal ToolStripButton UndoButton => undoButton;

    /// <summary>The menu items of View → Theme, in the order System, Light, Dark.</summary>
    internal IReadOnlyList<ToolStripMenuItem> ThemeMenuItems => themeMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    /// <summary>The texts of the status bar: properties and state.</summary>
    internal (string Properties, string State) StatusTexts => (propertiesStatus.Text ?? "", stateStatus.Text ?? "");

    /// <summary>The width of the palette in pixels.</summary>
    public int PaletteWidth => Body.SplitterDistance;

    /// <summary>The width of the solution panel in pixels.</summary>
    public int SolutionWidth => Workspace.Width - Workspace.SplitterDistance - Workspace.SplitterWidth;

    /// <summary>Whether the solution panel is hidden (View → Solution panel).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SolutionCollapsed
    {
        get => Workspace.Panel2Collapsed;
        set
        {
            Workspace.Panel2Collapsed = value;
            solutionPanelMenuItem.Checked = !value;
        }
    }

    /// <summary>
    /// Whether the solution fills the whole window (View → „Rozwiązanie na pełnym ekranie”, F11): the palette and the drawing are hidden,
    /// Esc or F11 brings them back with the sizes they had.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SolutionFullScreen
    {
        get => Workspace.Panel1Collapsed;
        set
        {
            if (value == SolutionFullScreen)
            {
                return;
            }

            if (value)
            {
                SolutionCollapsed = false;
            }

            if (value)
            {
                _lastSolutionWidth = SolutionWidth;
            }

            // The splitters keep their distances while a panel is collapsed, so leaving the mode restores the layout.
            Workspace.Panel1Collapsed = value;
            Body.Panel1Collapsed = value;
            solutionFullScreenMenuItem.Checked = value;
            ShowNotice(value ? Ui.SolutionFullScreenOn : Ui.SolutionFullScreenOff);
        }
    }

    private void solutionFullScreenMenuItem_Click(object? sender, EventArgs e) => SolutionFullScreen = !SolutionFullScreen;

    /// <summary>The name of a theme as shown in the menu and on the website.</summary>
    public static string ThemeName(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => Ui.ThemeLight,
        ThemeMode.Dark => Ui.ThemeDark,
        _ => Ui.ThemeSystem,
    };

    /// <summary>The id of the section opened at the start without the choice screen (Ustawienia, the start screen's box), or null.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? AlwaysSection { get; set; }

    /// <summary>True after Plik → „Zmień dział…”: the window closed so that the program shows the choice of a section again.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ChangeSectionRequested { get; private set; }

    /// <summary>Closes the window (asking about unsaved changes) and asks the program for the choice of a section (Plik → „Zmień dział…”).</summary>
    public void ChangeSection()
    {
        ChangeSectionRequested = true;
        Close();
        if (!IsDisposed && Visible)
        {
            ChangeSectionRequested = false;
        }
    }

    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    /// <summary>What the window would remember now.</summary>
    public WindowSettings CurrentSettings()
    {
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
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

    private int _lastSolutionWidth;

    /// <summary>Puts the window as <paramref name="saved"/> says; a position off every screen is ignored.</summary>
    public void Restore(WindowSettings saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        var bounds = new Rectangle(saved.Left, saved.Top, saved.Width, saved.Height);
        if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height
            && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
        }

        if (saved.Maximized)
        {
            WindowState = FormWindowState.Maximized;
        }

        SetPaletteWidth(LogicalToDeviceUnits(saved.PaletteWidth));
        SetSolutionWidth(LogicalToDeviceUnits(saved.SolutionWidth));
        SolutionCollapsed = saved.SolutionCollapsed;
        _themeMode = Enum.IsDefined(saved.Theme) ? saved.Theme : ThemeMode.System;
        SumStyle = Enum.IsDefined(saved.SumStyle) ? saved.SumStyle : SumStyle.Signs;
        DecimalSeparator = saved.DecimalSeparator == '.' ? '.' : ',';
        Decimals = saved.Decimals;
        ShowGrid = saved.ShowGrid;
        Animations = saved.Animations;
        AlwaysSection = saved.AlwaysSection;
    }

    /// <summary>Sets the palette width in pixels, kept within the window.</summary>
    public void SetPaletteWidth(int width)
    {
        int max = Math.Max(Body.Panel1MinSize, Body.Width - Body.Panel2MinSize - Body.SplitterWidth);
        Body.SplitterDistance = Math.Clamp(width, Body.Panel1MinSize, max);
    }

    /// <summary>Sets the solution panel width in pixels, kept within the window.</summary>
    public void SetSolutionWidth(int width)
    {
        int max = Math.Max(Workspace.Panel2MinSize, Workspace.Width - Workspace.Panel1MinSize - Workspace.SplitterWidth);
        int solution = Math.Clamp(width, Workspace.Panel2MinSize, max);
        Workspace.SplitterDistance = Math.Max(Workspace.Panel1MinSize, Workspace.Width - solution - Workspace.SplitterWidth);
        _lastSolutionWidth = SolutionWidth;
    }

    private int DeviceToLogical(int pixels) => (int)Math.Round(pixels * 96.0 / DeviceDpi);

    // The panel itself is in the designer; its heading and the tools are added here (they need the editor).
    private void FillPalette()
    {
        FlowLayoutPanel palette = palettePanel;
        palette.Controls.Add(new Label
        {
            Text = Ui.EditorPaletteLabel,
            AutoSize = true,
            Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold),
            Margin = new Padding(Theme.Space(1), 0, 0, Theme.Space(2)),
            AccessibleName = Ui.EditorPaletteLabel,
        });
        (EditorTool Tool, string Icon, string Label, string Shortcut, string Hint)[] tools =
        [
            (EditorTool.AddInput, "input", Ui.EditorToolInput, Ui.EditorToolInputShortcut, Ui.EditorToolInputHint),
            (EditorTool.AddOutput, "output", Ui.EditorToolOutput, Ui.EditorToolOutputShortcut, Ui.EditorToolOutputHint),
            (EditorTool.AddBlock, "block", Ui.EditorToolBlock, Ui.EditorToolBlockShortcut, Ui.EditorToolBlockHint),
            (EditorTool.AddSum, "sum", Ui.EditorToolSum, Ui.EditorToolSumShortcut, Ui.EditorToolSumHint),
            (EditorTool.AddBranch, "branch", Ui.EditorToolBranch, Ui.EditorToolBranchShortcut, Ui.EditorToolBranchHint),
        ];
        var tips = new ToolTip();
        Disposed += (_, _) => tips.Dispose();
        foreach ((EditorTool tool, string icon, string label, string shortcut, string hint) in tools)
        {
            var button = new PaletteTool(tool, icon, label, shortcut, hint)
            {
                // Made after the window was scaled, so the size is scaled to the screen here.
                Size = LogicalToDeviceUnits(new Size(88, 58)),
                Margin = new Padding(0, 0, 0, Theme.Space(2)),
            };
            button.Click += (_, _) => Editor.SetTool(Editor.Tool == tool ? EditorTool.Select : tool);
            button.DragStarting += (_, _) => Editor.SetTool(tool);
            tips.SetToolTip(button, hint);
            palette.Controls.Add(button);
        }
    }


    private void newMenuItem_Click(object? sender, EventArgs e) => NewDiagram();

    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    private void learningMenuItem_Click(object? sender, EventArgs e) => Learning.Toggle();

    private void scriptMenuItem_Click(object? sender, EventArgs e) => ScriptVisible = !ScriptVisible;

    private void textMenuItem_Click(object? sender, EventArgs e) => ShowTextWindow();

    private void tasksMenuItem_Click(object? sender, EventArgs e) => ShowTasksWindow();

    private void circuitsMenuItem_Click(object? sender, EventArgs e)
    {
        var window = new Pages.CircuitsForm(Palette);
        window.FormClosed += (_, _) => window.Dispose();
        window.Show(this);
    }

    private void practiceMenuItem_Click(object? sender, EventArgs e)
    {
        var window = new Pages.PracticeForm(Palette);
        window.FormClosed += (_, _) => window.Dispose();
        window.Show(this);
    }

    private void ShowTasksWindow(string? stabilityPolynomial = null)
    {
        var window = new Pages.TasksForm(Palette);
        if (stabilityPolynomial is not null)
        {
            window.Study(BlokLab.Engine.Tasks.TaskTypeRegistry.Default.Find("stabilnosc")!, stabilityPolynomial);
        }

        window.FormClosed += (_, _) => window.Dispose();
        window.Show(this);
    }

    private void ShowTextWindow()
    {
        var window = new Pages.TextForm(Palette);
        window.FormClosed += (_, _) => window.Dispose();
        window.Show(this);
    }

    private void printPreviewMenuItem_Click(object? sender, EventArgs e) => ShowPrintPreview();

    private void printMenuItem_Click(object? sender, EventArgs e) => PrintSolution();

    /// <summary>
    /// The printout of the solution of the diagram (title, diagram, result, steps with pictures, Mason, equations), or null when
    /// nothing is solved yet; the notice „Nie ma czego drukować” is shown then.
    /// </summary>
    public Printing.SolutionPrintDocument? CreatePrintDocument()
    {
        if (Solutions.SolvedDiagram is not Diagram solved || Solutions.Transfers.IsEmpty)
        {
            ShowNotice(Ui.PrintNothing);
            return null;
        }

        return new Printing.SolutionPrintDocument(solved, Solutions.Transfers);
    }

    private void ShowPrintPreview()
    {
        using Printing.SolutionPrintDocument? document = CreatePrintDocument();
        if (document is null)
        {
            return;
        }

        using var preview = new PrintPreviewDialog { Document = document, Text = Ui.PrintPreviewTitle, WindowState = FormWindowState.Maximized };
        preview.ShowDialog(this);
    }

    private void PrintSolution()
    {
        using Printing.SolutionPrintDocument? document = CreatePrintDocument();
        if (document is null)
        {
            return;
        }

        using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            document.Print();
        }
    }

    private void savePdfMenuItem_Click(object? sender, EventArgs e) => SaveSolutionPdf();

    /// <summary>Saves the solution (the same pages as the print preview) to a PDF chosen in a dialog; says so when nothing is solved.</summary>
    public void SaveSolutionPdf()
    {
        if (Solutions.SolvedDiagram is null || Solutions.Transfers.IsEmpty)
        {
            ShowNotice(Ui.PrintNothing);
            return;
        }

        using var dialog = new SaveFileDialog { Title = Ui.PdfTitle, Filter = Ui.PdfFilter, DefaultExt = "pdf", AddExtension = true, FileName = SuggestedFileName(), OverwritePrompt = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            SaveSolutionPdf(dialog.FileName);
        }
    }

    /// <summary>Writes the PDF of the solution to <paramref name="path"/>; true when it worked.</summary>
    public bool SaveSolutionPdf(string path)
    {
        if (Solutions.SolvedDiagram is not Diagram solved || Solutions.Transfers.IsEmpty)
        {
            ShowNotice(Ui.PrintNothing);
            return false;
        }

        try
        {
            File.WriteAllBytes(path, Printing.SolutionPdfExporter.Render(solved, Solutions.Transfers, Editor.Diagram.Title, Path.GetFileName(path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowNotice(Ui.PdfFailed);
            return false;
        }

        ShowNotice(Ui.PdfSaved);
        return true;
    }

    private void undo_Click(object? sender, EventArgs e) => Editor.Undo();

    private void redo_Click(object? sender, EventArgs e) => Editor.Redo();

    private void solveButton_Click(object? sender, EventArgs e) => Solve();

    private void solutionPanelMenuItem_Click(object? sender, EventArgs e) => SolutionCollapsed = !SolutionCollapsed;

    private void expressionMenuItem_Click(object? sender, EventArgs e) => ShowExpressionWindow();

    private void welcomeMenuItem_Click(object? sender, EventArgs e) => ShowWelcome();

    /// <summary>Shows the welcome slides again (Pomoc → Powitanie).</summary>
    public void ShowWelcome()
    {
        using var slides = new Help.WelcomeForm(Palette);
        _ = slides.ShowDialog(this);
    }

    private void shortcutsMenuItem_Click(object? sender, EventArgs e) => ShowShortcutHelp();

    /// <summary>Opens the „Skróty klawiszowe” window with the list of <see cref="Shortcuts"/> (Pomoc → Skróty klawiszowe, key „?”).</summary>
    public void ShowShortcutHelp()
    {
        if (_shortcutHelp is { IsDisposed: false } open)
        {
            open.Close();
            return;
        }

        var window = new Help.ShortcutHelpForm(Shortcuts, Palette);
        _shortcutHelp = window;
        window.FormClosed += (_, _) =>
        {
            _shortcutHelp = null;
            window.Dispose();
        };
        window.Show(this);
    }

    private Help.ShortcutHelpForm? _shortcutHelp;

    /// <summary>The „Skróty klawiszowe” window while it is open, otherwise null.</summary>
    internal Help.ShortcutHelpForm? ShortcutHelpWindow => _shortcutHelp;

    private void aboutMenuItem_Click(object? sender, EventArgs e) => MessageBox.Show(this, Ui.AboutLead, Ui.AboutHeading);

    private void reportProblemMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new Diagnostics.ProblemReportForm(Palette);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var dialog = new SaveFileDialog { Filter = Ui.ReportFileFilter, FileName = Ui.ReportFileName };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string? script = form.IncludeDiagram ? ScriptState.Text : null;
        bool saved = Diagnostics.ProblemReport.Save(dialog.FileName, form.Description, Diagnostics.ErrorLog.ForCurrentUser(), script);
        _ = MessageBox.Show(this, saved ? string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.ReportSaved, dialog.FileName) : Ui.ReportFailed, Ui.ReportTitle);
    }

    private void NewDiagram()
    {
        if (!ConfirmDiscard())
        {
            return;
        }

        CurrentPath = null;
        if (!Editor.Diagram.Elements.IsEmpty || !string.IsNullOrWhiteSpace(Editor.Diagram.Title))
        {
            Editor.Load(Diagram.Empty, Ui.EditorHistoryNewDescription);
        }
    }


    /// <summary>The invitation shown over an empty drawing (UX-029).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EmptyStatePanel EmptyState { get; }

    // „Otwórz przykład” of the empty state: the same examples as the File menu, in a small menu under the button.
    private void ShowExampleChoice(Control anchor)
    {
        var menu = new ContextMenuStrip();
        foreach (string file in ExampleFiles.FileNames)
        {
            menu.Items.Add(ExampleFiles.Title(file).Replace("&", "&&", StringComparison.Ordinal), image: null, (_, _) => OpenExample(file));
        }

        Theme.Apply(menu, Palette);
        menu.Closed += (_, _) => menu.BeginInvoke(menu.Dispose);
        menu.Show(anchor, new Point(0, anchor.Height));
    }
    // Plik → Przykłady: the examples of the website; opening one fits it into the canvas.
    private void FillExamplesMenu()
    {
        ToolStripMenuItem menu = examplesMenu;
        foreach (string file in ExampleFiles.FileNames)
        {
            string title = ExampleFiles.Title(file).Replace("&", "&&", StringComparison.Ordinal);
            menu.DropDownItems.Add(new ToolStripMenuItem(title, image: null, (_, _) => OpenExample(file)) { Tag = file });
        }
    }

    /// <summary>Opens the example <paramref name="fileName"/> (undoable, like „Otwórz przykład” on the website).</summary>
    public void OpenExample(string fileName)
    {
        Editor.Load(ExampleFiles.Load(fileName), string.Format(Ui.EditorHistoryOpenExample, ExampleFiles.Title(fileName)));
        Canvas.FitToView();
    }

    private Photo.PhotoForm? _photoWindow;

    private void photoMenuItem_Click(object? sender, EventArgs e) => ShowPhotoWindow();

    /// <summary>Opens the „Wczytaj ze zdjęcia” window (one at a time); a recognised diagram opens in this window as a new, editable diagram.</summary>
    public Photo.PhotoForm ShowPhotoWindow(Photo.PhotoSettingsStore? store = null, Func<string, BlokLab.Engine.Photo.IDiagramRecognizer>? recognizerFactory = null)
    {
        if (_photoWindow is { IsDisposed: false } open)
        {
            open.Activate();
            return open;
        }

        var window = new Photo.PhotoForm(Palette, store ?? Photo.PhotoSettingsStore.ForCurrentUser(), recognizerFactory);
        window.DiagramRecognized += (_, recognized) =>
        {
            if (OpenRecognized(recognized))
            {
                SetReference(window.SentPicture);
            }
        };
        window.UncertainSelected += (_, name) => SelectElementNamed(name);
        window.UncertainConfirmed += (_, name) => ConfirmUncertain(name ?? string.Empty);
        window.FormClosed += (_, _) =>
        {
            _photoWindow = null;
            window.Dispose();
        };
        _photoWindow = window;
        window.Show(this);
        return window;
    }

    /// <summary>Opens a diagram read from a photo in place of the document (after the question about unsaved changes); false when the user cancelled.</summary>
    public bool OpenRecognized(BlokLab.Engine.Photo.RecognizedDiagram recognized)
    {
        ArgumentNullException.ThrowIfNull(recognized);
        if (!ConfirmDiscard())
        {
            return false;
        }

        Diagram diagram = BlokLab.Engine.Diagrams.Layout.AutoLayout.Arrange(recognized.Diagram);
        Editor.Load(diagram.Title.Length == 0 ? diagram.WithTitle(Ui.PhotoTitle) : diagram, Ui.PhotoHistory);
        CurrentPath = null;
        Canvas.FitToView();
        UpdateFromEditor();
        MarkUncertain(recognized);
        ShowNotice(_uncertain.Count == 0 ? Ui.PhotoBanner : Ui.PhotoUncertainBanner);
        return true;
    }

    /// <summary>Opens the photo window with the dropped file loaded; a notice when there is no file.</summary>
    public void DropPhoto(string? path)
    {
        if (path is null)
        {
            ShowNotice(Ui.PhotoDropNothing);
            return;
        }

        ShowPhotoWindow().LoadImage(path);
    }

    private PictureBox _comparePicture = null!;
    private Panel _compareBar = null!;
    private TrackBar _compareOpacityBar = null!;
    private Bitmap? _reference;
    private Photo.PhotoCompareMode _compareMode;

    /// <summary>The photo the diagram was recognised from (what was sent), or null.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? Reference => _reference;

    /// <summary>Keeps the photo of a recognition for comparison (the window owns the copy); the comparison starts beside the diagram.</summary>
    public void SetReference(Bitmap? photo)
    {
        Bitmap? old = _reference;
        _reference = photo;
        Canvas.Backdrop = photo;
        _comparePicture.Image = photo;
        old?.Dispose();
        CompareMode = photo is null ? Photo.PhotoCompareMode.Off : Photo.PhotoCompareMode.SideBySide;
    }

    /// <summary>How the photo is shown: not at all, under the diagram or beside it; without a photo it stays off (and says why).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Photo.PhotoCompareMode CompareMode
    {
        get => _compareMode;
        set
        {
            if (value != Photo.PhotoCompareMode.Off && _reference is null)
            {
                ShowNotice(Ui.PhotoCompareNone);
                value = Photo.PhotoCompareMode.Off;
            }

            _compareMode = value;
            _comparePicture.Visible = value == Photo.PhotoCompareMode.SideBySide;
            _compareBar.Visible = value == Photo.PhotoCompareMode.Overlay;
            Canvas.BackdropOpacity = value == Photo.PhotoCompareMode.Overlay ? (float)CompareOpacity : 0F;
            foreach (ToolStripMenuItem item in photoCompareMenu.DropDownItems.OfType<ToolStripMenuItem>())
            {
                item.Checked = (Photo.PhotoCompareMode)item.Tag! == value;
            }
        }
    }

    /// <summary>How opaque the photo under the diagram is, 0 to 1.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double CompareOpacity
    {
        get => _compareOpacityBar.Value / 100d;
        set
        {
            _compareOpacityBar.Value = (int)Math.Round(Math.Clamp(value, 0, 1) * 100);
            if (_compareMode == Photo.PhotoCompareMode.Overlay)
            {
                Canvas.BackdropOpacity = (float)CompareOpacity;
            }
        }
    }

    private readonly Dictionary<string, string> _uncertain = [];   // element id -> its name when it was marked

    /// <summary>The names of the elements still marked „niepewne”, sorted.</summary>
    public IReadOnlyList<string> UncertainNames => [.. _uncertain.Values.Order(StringComparer.Ordinal)];

    // Marks the elements the model was unsure about (those whose name is in the diagram).
    private void MarkUncertain(BlokLab.Engine.Photo.RecognizedDiagram recognized)
    {
        _uncertain.Clear();
        foreach (BlokLab.Engine.Photo.UncertainPlace place in recognized.Uncertain)
        {
            if (place.ElementName is { } name && Editor.Diagram.FindByName(name) is { } element)
            {
                _uncertain[element.Id] = element.Name;
            }
        }

        Canvas.UncertainIds = new HashSet<string>(_uncertain.Keys);
    }

    /// <summary>Takes the „niepewne” mark off the element with this name; when it was the last one the banner says everything is confirmed.</summary>
    public bool ConfirmUncertain(string name)
    {
        string? id = _uncertain.FirstOrDefault(pair => pair.Value == name).Key;
        if (id is null)
        {
            return false;
        }

        _uncertain.Remove(id);
        Canvas.UncertainIds = new HashSet<string>(_uncertain.Keys);
        if (_uncertain.Count == 0)
        {
            ShowNotice(Ui.PhotoAllConfirmed);
        }

        return true;
    }

    // Forgets the marks of elements that were deleted or renamed (or of another document).
    private void PruneUncertain()
    {
        if (_uncertain.Count == 0)
        {
            return;
        }

        string[] gone = [.. _uncertain.Where(pair => Editor.Diagram.FindByName(pair.Value)?.Id != pair.Key).Select(pair => pair.Key)];
        foreach (string id in gone)
        {
            _uncertain.Remove(id);
        }

        if (gone.Length > 0)
        {
            Canvas.UncertainIds = new HashSet<string>(_uncertain.Keys);
        }
    }

    // Selects the element with this name (the uncertain list of the photo window); nothing when the name is not an element.
    private void SelectElementNamed(string? name)
    {
        if (name is not null && Editor.Diagram.FindByName(name) is { } element)
        {
            Editor.SelectElement(element.Id);
        }
    }

    private void ShowExpressionWindow()
    {
        var window = new Pages.ExpressionForm(Palette);
        window.FormClosed += (_, _) => window.Dispose();
        window.Show(this);
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        PruneUncertain();
        UpdateFromEditor();
    }

    // Title, tools, undo/redo, the solve button and the status bar follow the editor.
    private void UpdateFromEditor()
    {
        Diagram diagram = Editor.Diagram;
        string title = diagram.Title.Trim();
        string window = title.Length == 0 ? Ui.AppName : string.Format(Ui.WindowTitleWithDiagram, title);
        Text = CurrentPath is null ? window : string.Format(Ui.WindowTitleWithFile, Path.GetFileName(CurrentPath), window);

        foreach (PaletteTool tool in PaletteTools)
        {
            tool.Checked = tool.Tool == Editor.Tool;
        }

        bool empty = diagram.Elements.IsEmpty;
        EmptyState.Visible = empty;
        if (empty)
        {
            EmptyState.CenterIn(canvasArea.ClientSize);
        }

        undoButton.Enabled = undoMenuItem.Enabled = Editor.CanUndo;
        redoButton.Enabled = redoMenuItem.Enabled = Editor.CanRedo;
        undoButton.ToolTipText = Editor.CanUndo
            ? string.Format(Ui.EditorUndoTooltip, Editor.UndoDescription, Ui.EditorUndoShortcut)
            : string.Format(Ui.EditorUndoUnavailable, Ui.EditorUndoShortcut);
        redoButton.ToolTipText = Editor.CanRedo
            ? string.Format(Ui.EditorRedoTooltip, Editor.RedoDescription, Ui.EditorRedoShortcut, Ui.EditorRedoShiftShortcut)
            : string.Format(Ui.EditorRedoUnavailable, Ui.EditorRedoShortcut, Ui.EditorRedoShiftShortcut);

        int errors = diagram.Elements.IsEmpty ? 0 : DiagramValidator.Validate(diagram).Count(issue => issue.Severity == IssueSeverity.Error);
        bool canSolve = !diagram.Elements.IsEmpty && errors == 0;
        solveButton.Enabled = canSolve;
        solveButton.ToolTipText = diagram.Elements.IsEmpty
            ? Ui.EditorSolveNeedsDiagram
            : canSolve ? Ui.EditorSolveShortcut : string.Format(Ui.EditorIssuesCount, errors);
        UpdateToolIcons();

        string selected = Editor.Selection.Count == 0
            ? Ui.EditorNothingSelected
            : string.Join(", ", diagram.Elements.Where(element => Editor.Selection.Contains(element.Id)).Select(element => element.Name));
        string state = diagram.Elements.IsEmpty ? Ui.EditorStatusEmpty
            : errors > 0 ? string.Format(Ui.EditorIssuesCount, errors)
            : Ui.EditorStatusOk;
        propertiesStatus.Text = string.Format(Ui.StatusLine, Ui.EditorPropertiesLabel, selected);
        stateStatus.Text = string.Format(Ui.StatusLine, Ui.EditorStatusLabel, state);
    }

    private void ApplyTheme()
    {
        Palette = Theme.Resolve(_themeMode, _systemPrefersDark());
        foreach (ToolStripMenuItem item in ThemeMenuItems)
        {
            item.Checked = item.Tag is ThemeMode mode && mode == _themeMode;
        }

        Theme.Apply(this, Palette);
        UpdateToolIcons();
    }

    // The toolbar pictures follow the colours of the theme and the state of the button (UX-022).
    private void UpdateToolIcons()
    {
        int size = Math.Max(16, (int)Math.Round(18 * DeviceDpi / 96.0));
        toolStrip.ImageScalingSize = new Size(size, size);
        (ToolStripButton Button, ToolIcon Icon)[] icons =
        [
            (newButton, ToolIcon.New), (openButton, ToolIcon.Open), (saveButton, ToolIcon.Save),
            (undoButton, ToolIcon.Undo), (redoButton, ToolIcon.Redo), (photoButton, ToolIcon.Photo), (solveButton, ToolIcon.Solve),
        ];
        foreach ((ToolStripButton button, ToolIcon icon) in icons)
        {
            Color ink = !button.Enabled ? Palette.TextMuted : button.Tag == ThemeRenderer.PrimaryItem ? Palette.AccentText : Palette.Text;
            Image? old = button.Image;
            button.Image = ToolIcons.Render(icon, size, ink);
            old?.Dispose();
        }
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Accessibility or UserPreferenceCategory.Color && !IsDisposed && (_themeMode == ThemeMode.System || SystemInformation.HighContrast || Palette.HighContrast))
        {
            BeginInvoke(ApplyTheme);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel && !ConfirmDiscard())
        {
            e.Cancel = true;
        }

        if (!e.Cancel)
        {
            _settings?.Save(CurrentSettings());
            _autosave?.Clear();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            Editor.Changed -= OnEditorChanged;
            _autosaveTimer?.Dispose();
            _reference?.Dispose();
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
