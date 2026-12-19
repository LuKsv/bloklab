using System.Collections.Immutable;
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Help;

/// <summary>
/// The „Skróty klawiszowe” window (the twin of the website's <c>ShortcutHelpDialog</c>): every shortcut of
/// <see cref="ShortcutRegistry"/> in groups (elements, editing, view, solving, help) with the same descriptions as the page.
/// Escape, Enter, „Zamknij” and the key „?” close it.
/// </summary>
public sealed partial class ShortcutHelpForm : Form
{
    private readonly ImmutableArray<ShortcutHelpItem> _items;

    /// <summary>A window listing <paramref name="shortcuts"/> in <paramref name="palette"/>.</summary>
    public ShortcutHelpForm(ShortcutRegistry shortcuts, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        ArgumentNullException.ThrowIfNull(palette);
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        Palette = palette;
        _items = [.. shortcuts.Help];
        Fill(string.Empty);
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>The list with the shortcuts.</summary>
    [Browsable(false)]
    public ListView ShortcutList => shortcutList;

    /// <summary>The text that narrows the list (keys or description containing it, case ignored).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Filter
    {
        get => searchBox.Text;
        set => searchBox.Text = value;
    }

    /// <summary>The „Zamknij” button.</summary>
    [Browsable(false)]
    public Button CloseButton => closeButton;

    /// <summary>The Polish name of a group of shortcuts.</summary>
    public static string GroupName(ShortcutGroup group) => group switch
    {
        ShortcutGroup.Elements => Ui.ShortcutGroupElements,
        ShortcutGroup.Editing => Ui.ShortcutGroupEditing,
        ShortcutGroup.View => Ui.ShortcutGroupView,
        ShortcutGroup.Solving => Ui.ShortcutGroupSolving,
        _ => Ui.ShortcutGroupHelp,
    };

    /// <summary>Whether <paramref name="key"/> with Shift is the help key „?”, which closes the window.</summary>
    internal static bool IsHelpKey(Keys key) => key == (Keys.OemQuestion | Keys.Shift);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsHelpKey(e.KeyData) && !searchBox.Focused)
        {
            e.Handled = true;
            Close();
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        closeButton.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void searchBox_TextChanged(object? sender, EventArgs e) => Fill(searchBox.Text.Trim());

    // One list group per group of shortcuts, in the order of the registry; only the shortcuts that contain the filter.
    private void Fill(string filter)
    {
        shortcutList.BeginUpdate();
        shortcutList.Items.Clear();
        shortcutList.Groups.Clear();
        var groups = new Dictionary<ShortcutGroup, ListViewGroup>();
        foreach (ShortcutHelpItem item in _items.Where(item => filter.Length == 0
            || item.Keys.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || item.Description.Contains(filter, StringComparison.CurrentCultureIgnoreCase)))
        {
            if (!groups.TryGetValue(item.Group, out ListViewGroup? group))
            {
                group = new ListViewGroup(GroupName(item.Group), HorizontalAlignment.Left) { Name = item.Group.ToString() };
                groups[item.Group] = group;
                shortcutList.Groups.Add(group);
            }

            shortcutList.Items.Add(new ListViewItem([item.Keys, item.Description], group));
        }

        shortcutList.EndUpdate();
    }
}
