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
    /// <summary>A window listing <paramref name="shortcuts"/> in <paramref name="palette"/>.</summary>
    public ShortcutHelpForm(ShortcutRegistry shortcuts, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        ArgumentNullException.ThrowIfNull(palette);
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        Palette = palette;
        Fill(shortcuts);
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>The list with the shortcuts.</summary>
    [Browsable(false)]
    public ListView ShortcutList => shortcutList;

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
        if (IsHelpKey(e.KeyData))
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

    // One list group per group of shortcuts, in the order of the registry.
    private void Fill(ShortcutRegistry shortcuts)
    {
        var groups = new Dictionary<ShortcutGroup, ListViewGroup>();
        foreach (ShortcutHelpItem item in shortcuts.Help)
        {
            if (!groups.TryGetValue(item.Group, out ListViewGroup? group))
            {
                group = new ListViewGroup(GroupName(item.Group), HorizontalAlignment.Left) { Name = item.Group.ToString() };
                groups[item.Group] = group;
                shortcutList.Groups.Add(group);
            }

            shortcutList.Items.Add(new ListViewItem([item.Keys, item.Description], group));
        }
    }
}
