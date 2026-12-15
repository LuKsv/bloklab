using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// What the main window shows over an empty drawing (UX-029): an invitation with three big buttons — „Narysuj”, „Wczytaj ze zdjęcia”,
/// „Otwórz przykład” — and a short hint of the shortcuts. The window shows it only while the diagram is empty.
/// </summary>
public sealed class EmptyStatePanel : CardPanel
{
    private readonly Label _title;
    private readonly Label _hint;

    /// <summary>The panel with its buttons.</summary>
    public EmptyStatePanel()
    {
        Elevation = 2;
        AccessibleName = Ui.EmptyTitle;
        AccessibleRole = AccessibleRole.Grouping;
        _title = new Label { Text = Ui.EmptyTitle, AccessibleName = Ui.EmptyTitle, AutoSize = true, Tag = "strong", BackColor = Color.Transparent, Font = new Font(Theme.UiFontFamily, 13F, FontStyle.Bold) };
        DrawButton = Make(Ui.EmptyDraw, Ui.EmptyDrawTip);
        PhotoButton = Make(Ui.EmptyPhoto, Ui.EmptyPhotoTip);
        ExampleButton = Make(Ui.EmptyExample, Ui.EmptyExampleTip);
        _hint = new Label { Text = Ui.EmptyHint, AccessibleName = Ui.EmptyHint, AutoSize = false, Tag = "muted", BackColor = Color.Transparent };
        Controls.AddRange([_title, DrawButton, PhotoButton, ExampleButton, _hint]);
        DrawButton.Click += (_, _) => DrawRequested?.Invoke(this, EventArgs.Empty);
        PhotoButton.Click += (_, _) => PhotoRequested?.Invoke(this, EventArgs.Empty);
        ExampleButton.Click += (_, _) => ExampleRequested?.Invoke(this, EventArgs.Empty);
        Size = new Size(520, 230);
    }

    /// <summary>The „Narysuj” button.</summary>
    [Browsable(false)]
    public Button DrawButton { get; }

    /// <summary>The „Wczytaj ze zdjęcia” button.</summary>
    [Browsable(false)]
    public Button PhotoButton { get; }

    /// <summary>The „Otwórz przykład” button.</summary>
    [Browsable(false)]
    public Button ExampleButton { get; }

    /// <summary>The hint of the shortcuts.</summary>
    [Browsable(false)]
    public string Hint => _hint.Text;

    /// <summary>„Narysuj” was pressed.</summary>
    public event EventHandler? DrawRequested;

    /// <summary>„Wczytaj ze zdjęcia” was pressed.</summary>
    public event EventHandler? PhotoRequested;

    /// <summary>„Otwórz przykład” was pressed.</summary>
    public event EventHandler? ExampleRequested;

    /// <summary>Puts the panel in the middle of <paramref name="area"/>.</summary>
    public void CenterIn(Size area) =>
        Location = new Point(Math.Max(0, (area.Width - Width) / 2), Math.Max(0, (area.Height - Height) / 2));

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_hint is null || ExampleButton is null)
        {
            return; // the base constructor lays out before the buttons exist
        }

        Rectangle inner = DisplayRectangle;
        int gap = LogicalToDeviceUnits(12);
        _title.Location = inner.Location;
        int top = inner.Y + _title.Height + gap;
        int height = LogicalToDeviceUnits(56);
        int width = (inner.Width - (2 * gap)) / 3;
        Button[] buttons = [DrawButton, PhotoButton, ExampleButton];
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].SetBounds(inner.X + (i * (width + gap)), top, width, height);
        }

        _hint.SetBounds(inner.X, top + height + gap, inner.Width, Math.Max(1, inner.Bottom - top - height - gap));
    }

    private static Button Make(string text, string tip) =>
        new() { Text = text, AccessibleName = text, AccessibleDescription = tip, UseMnemonic = false };
}
