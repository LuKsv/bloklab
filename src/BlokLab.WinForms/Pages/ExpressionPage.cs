using System.Runtime.InteropServices;
using BlokLab.WinForms.Controls;
using BlokLab.Editing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Wyrażenie” view, the twin of the website's <c>/wyrazenie</c> page: type a transfer function and see, live,
/// the formula as typed and its simplified form, or a message with the wrong place marked in the field.
/// </summary>
public sealed class ExpressionPage : Panel, IThemed
{
    // The column is as wide as on the website (48rem of 16 px) and centred.
    private const int ColumnWidth = 768;

    private readonly Label _heading = new() { Text = Ui.ExpressionHeading, AutoSize = false };
    private readonly Label _lead = new() { Text = Ui.ExpressionLead, AutoSize = false };
    private readonly Label _inputLabel = new() { Text = Ui.ExpressionInputLabel, AutoSize = false };
    private readonly FieldBox _field = new();
    private readonly FlowLayoutPanel _examples = new() { WrapContents = true, AutoSize = false };
    private readonly MutedLabel _hint = new() { Text = Ui.ExpressionHint, AutoSize = false };
    private readonly ErrorView _error = new();
    private readonly ResultCard _typed;
    private readonly ResultCard _simplified;
    private bool _arranging;

    /// <summary>The page with an empty field; <paramref name="copy"/> puts text on the clipboard (by default the Windows one).</summary>
    public ExpressionPage(Func<string, bool>? copy = null)
    {
        SuspendLayout();
        AutoScroll = true;
        _heading.Font = new Font(Theme.UiFontFamily, 18F, FontStyle.Bold);
        _heading.AccessibleRole = AccessibleRole.Text;
        _inputLabel.Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold);
        _field.Input.Font = new Font(Theme.UiFontFamily, 12F);
        _field.Input.AccessibleName = Ui.ExpressionInputLabel;
        _field.Input.AccessibleDescription = Ui.ExpressionHint;
        _field.Input.TextChanged += (_, _) => Refresh(_field.Input.Text);

        var examplesLabel = new MutedLabel { Text = Ui.ExpressionExamplesLabel, AutoSize = true, Margin = new Padding(0, Theme.Space(1) + 1, Theme.Space(1), 0) };
        _examples.Controls.Add(examplesLabel);
        foreach (string example in Ui.ExpressionExamples)
        {
            var chip = new ChipButton(example) { Margin = new Padding(0, 0, Theme.Space(2), Theme.Space(2)) };
            chip.Size = chip.GetPreferredSize(Size.Empty);
            chip.Click += (_, _) => ShowText(example);
            _examples.Controls.Add(chip);
        }

        _typed = new ResultCard(Ui.ExpressionAsTyped);
        _simplified = new ResultCard(Ui.ExpressionSimplified, copy ?? CopyToWindowsClipboard);
        Controls.AddRange([_heading, _lead, _inputLabel, _field, _examples, _hint, _error, _typed, _simplified]);
        Refresh("");
        ResumeLayout(performLayout: false);
    }

    /// <summary>What the page shows now.</summary>
    public ExpressionPreview Preview { get; private set; } = ExpressionPreview.Of("", Ui.ExpressionDivideByZero);

    /// <summary>The field where the formula is typed.</summary>
    public TextBox Input => _field.Input;

    /// <summary>The field around <see cref="Input"/> (red border and mark on errors).</summary>
    public FieldBox Field => _field;

    /// <summary>The example buttons, in the order of <see cref="Ui.ExpressionExamples"/>.</summary>
    public IReadOnlyList<ChipButton> ExampleButtons => [.. _examples.Controls.OfType<ChipButton>()];

    /// <summary>The message shown when the formula is wrong.</summary>
    public ErrorView ErrorView => _error;

    /// <summary>The card with the formula as typed.</summary>
    public ResultCard TypedCard => _typed;

    /// <summary>The card with the simplified form (with the copy buttons).</summary>
    public ResultCard SimplifiedCard => _simplified;

    /// <summary>Whether the hint for an empty field is shown.</summary>
    public bool ShowsHint => Preview.IsEmpty;

    /// <summary>Whether the error message is shown.</summary>
    public bool ShowsError => Preview.Error is not null;

    /// <summary>Puts <paramref name="text"/> into the field (as a click on an example does).</summary>
    public void ShowText(string text)
    {
        _field.Input.Text = text;
        _field.Input.SelectionStart = text.Length;
        _field.Input.Focus();
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        BackColor = palette.Bg;
        _examples.BackColor = palette.Bg;
        _error.ForeColor = palette.ErrorText;
    }

    private void Refresh(string text)
    {
        Preview = ExpressionPreview.Of(text, Ui.ExpressionDivideByZero);
        _field.Invalid = Preview.Error is not null;
        _field.MarkPosition = Preview.ErrorPosition;
        _hint.Visible = ShowsHint;
        _error.Visible = ShowsError;
        if (Preview.Error is not null)
        {
            _error.Show(Preview.Error, text, Preview.ErrorPosition);
        }

        _typed.Node = Preview.Typed;
        _typed.Visible = Preview.Typed is not null;
        _simplified.Node = Preview.Simplified;
        _simplified.Visible = Preview.Simplified is not null;
        PerformLayout();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_arranging)
        {
            return;
        }

        _arranging = true;
        try
        {
            Arrange();
        }
        finally
        {
            _arranging = false;
        }
    }

    // A column of the website's spacing tokens: heading, lead, label, field, examples, then hint, error or results.
    private void Arrange()
    {
        int margin = LogicalToDeviceUnits(Theme.Space(4));
        int available = Math.Max(1, ClientSize.Width - (2 * margin));
        int width = Math.Min(LogicalToDeviceUnits(ColumnWidth), available);
        int left = margin + ((available - width) / 2) + AutoScrollPosition.X;
        int y = LogicalToDeviceUnits(Theme.Space(5)) + AutoScrollPosition.Y;

        y = PlaceText(_heading, left, y, width) + LogicalToDeviceUnits(Theme.Space(2));
        y = PlaceText(_lead, left, y, width) + LogicalToDeviceUnits(Theme.Space(5));
        y = PlaceText(_inputLabel, left, y, width) + LogicalToDeviceUnits(Theme.Space(2));
        _field.SetBounds(left, y, width, _field.PreferredHeight);
        y += _field.Height + LogicalToDeviceUnits(Theme.Space(3));
        Size examples = _examples.GetPreferredSize(new Size(width, 0));
        _examples.SetBounds(left, y, width, examples.Height);
        y += examples.Height + LogicalToDeviceUnits(Theme.Space(2));

        // From the preview, not from Visible: Visible is false until the window is shown.
        if (ShowsHint)
        {
            y = PlaceText(_hint, left, y, width) + LogicalToDeviceUnits(Theme.Space(4));
        }

        if (ShowsError)
        {
            y += LogicalToDeviceUnits(Theme.Space(2));
            int height = _error.MeasureHeight(width);
            _error.SetBounds(left, y, width, height);
            y += height + LogicalToDeviceUnits(Theme.Space(4));
        }

        foreach (ResultCard card in new[] { _typed, _simplified }.Where(c => c.Node is not null))
        {
            y += LogicalToDeviceUnits(Theme.Space(2));
            int height = card.Arrange(width);
            card.SetBounds(left, y, width, height);
            y += height + LogicalToDeviceUnits(Theme.Space(3));
        }

        AutoScrollMinSize = new Size(0, y - AutoScrollPosition.Y + LogicalToDeviceUnits(Theme.Space(5)));
    }

    private static int PlaceText(Label label, int left, int y, int width)
    {
        int height = TextRenderer.MeasureText(label.Text, label.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        label.SetBounds(left, y, width, height);
        return y + height;
    }

    // The clipboard can be busy (another program holds it): then say so instead of failing.
    private static bool CopyToWindowsClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }
}
