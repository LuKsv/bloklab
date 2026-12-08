using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.WinForms.Theming;
using Microsoft.Win32;

namespace BlokLab.WinForms;

/// <summary>The main window: title, logo, View menu with the theme, the „Wyrażenie” view (WIN-020, WIN-021, WIN-023) and the one editor state (WIN-002).</summary>
public sealed class MainForm : Form
{
    private readonly MenuStrip _menu;
    private readonly ToolStripMenuItem _themeMenu;
    private ThemeMode _themeMode = ThemeMode.System;
    private readonly Func<bool> _systemPrefersDark;

    /// <summary>A window that follows the Windows theme setting.</summary>
    public MainForm()
        : this(Theme.SystemPrefersDark)
    {
    }

    /// <summary>A window with a custom source of the Windows theme setting (for tests).</summary>
    public MainForm(Func<bool> systemPrefersDark)
    {
        _systemPrefersDark = systemPrefersDark;
        Editor = new EditorState(Ui.EditorTexts);
        Editor.Changed += OnEditorChanged;
        SuspendLayout();
        Text = Ui.AppName;
        Icon = AppIcon.Load();
        Font = new Font(Theme.UiFontFamily, 9F);

        // Sizes below are at 96 DPI (100%); Windows Forms scales them to the monitor (PerMonitorV2).
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 480);
        ClientSize = new Size(1024, 700);

        _themeMenu = new ToolStripMenuItem(Ui.ThemeLabel);
        foreach (ThemeMode mode in Enum.GetValues<ThemeMode>())
        {
            _themeMenu.DropDownItems.Add(new ToolStripMenuItem(ThemeName(mode), image: null, (_, _) => ThemeMode = mode) { Tag = mode });
        }

        _menu = new MenuStrip { AccessibleName = Ui.MenuView.Replace("&", "", StringComparison.Ordinal) };
        _menu.Items.Add(new ToolStripMenuItem(Ui.MenuView, image: null, _themeMenu));
        MainMenuStrip = _menu;

        // Before the editor exists (M3) the window shows the „Wyrażenie” view, the twin of the website's /wyrazenie.
        Page = new Pages.ExpressionPage { Dock = DockStyle.Fill };
        Controls.Add(Page);
        Controls.Add(_menu);
        ActiveControl = Page.Input;
        ResumeLayout(performLayout: false);
        PerformLayout();

        ApplyTheme();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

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

    /// <summary>The state of the diagram editor (shared with the website through BlokLab.Editing); the window keeps exactly one.</summary>
    public EditorState Editor { get; }

    /// <summary>The „Wyrażenie” view that fills the window.</summary>
    public Pages.ExpressionPage Page { get; }

    /// <summary>The colours in use now.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; } = Theme.Light;

    /// <summary>The menu items of View → Theme, in the order System, Light, Dark.</summary>
    internal IReadOnlyList<ToolStripMenuItem> ThemeMenuItems => _themeMenu.DropDownItems.OfType<ToolStripMenuItem>().ToList();

    /// <summary>The name of a theme as shown in the menu and on the website.</summary>
    public static string ThemeName(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => Ui.ThemeLight,
        ThemeMode.Dark => Ui.ThemeDark,
        _ => Ui.ThemeSystem,
    };

    private void ApplyTheme()
    {
        Palette = Theme.Resolve(_themeMode, _systemPrefersDark());
        foreach (ToolStripMenuItem item in ThemeMenuItems)
        {
            item.Checked = item.Tag is ThemeMode mode && mode == _themeMode;
        }

        Theme.Apply(this, Palette);
    }

    // The title follows the diagram: „Title · BlokLab”, or just „BlokLab” when it has none.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        string title = Editor.Diagram.Title.Trim();
        Text = title.Length == 0 ? Ui.AppName : string.Format(Ui.WindowTitleWithDiagram, title);
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (_themeMode == ThemeMode.System && e.Category == UserPreferenceCategory.General && !IsDisposed)
        {
            BeginInvoke(ApplyTheme);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            Editor.Changed -= OnEditorChanged;
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
