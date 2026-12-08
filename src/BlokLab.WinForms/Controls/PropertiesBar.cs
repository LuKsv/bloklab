using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Theming;
using Orientation = BlokLab.Engine.Diagrams.Orientation;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// The properties of the one selected element, under the canvas (the website's <c>.element-properties</c> and
/// <c>.sum-properties</c>): name, value of a block, direction, inputs of a summing junction (count, sign, side) and
/// „Odwróć”. Every change goes through <see cref="EditorState"/>, so it can be undone; a wrong value shows the Polish
/// message and leaves the diagram as it was. Hidden when no single element is selected.
/// </summary>
public sealed class PropertiesBar : FlowLayoutPanel, IThemed
{
    private readonly EditorState _editor;
    private ThemePalette _palette = Theme.Light;
    private Element? _shown;
    private (string SumId, int Count)? _pendingSumResize;
    private string? _error;
    private bool _inHandler;
    private bool _rebuildPending;

    private sealed record Choice<T>(T Value, string Text)
    {
        public override string ToString() => Text;
    }

    private static readonly Choice<Orientation>[] Orientations =
    [
        new(Orientation.Right, Ui.EditorOrientationRight),
        new(Orientation.Left, Ui.EditorOrientationLeft),
        new(Orientation.Up, Ui.EditorOrientationUp),
        new(Orientation.Down, Ui.EditorOrientationDown),
    ];

    private static readonly Choice<Side>[] Sides =
    [
        new(Side.Left, Ui.EditorSumSideLeft),
        new(Side.Right, Ui.EditorSumSideRight),
        new(Side.Top, Ui.EditorSumSideTop),
        new(Side.Bottom, Ui.EditorSumSideBottom),
    ];

    /// <summary>A bar showing the selection of <paramref name="editor"/>.</summary>
    public PropertiesBar(EditorState editor)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        AccessibleName = Ui.EditorPropertiesLabel;
        AccessibleRole = AccessibleRole.Grouping;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        WrapContents = true;
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2)));
        _editor.Changed += OnEditorChanged;
        Rebuild();
    }

    /// <summary>The element whose properties are shown, or null.</summary>
    public Element? Element => _shown;

    /// <summary>The name field.</summary>
    public TextBox? NameBox { get; private set; }

    /// <summary>The value field of a block.</summary>
    public TextBox? ValueBox { get; private set; }

    /// <summary>The direction of a block or a summing junction.</summary>
    public ComboBox? OrientationBox { get; private set; }

    /// <summary>The number of inputs of a summing junction.</summary>
    public ComboBox? InputCountBox { get; private set; }

    /// <summary>The sign buttons of the inputs of a summing junction, in input order.</summary>
    public IReadOnlyList<Button> SignButtons { get; private set; } = [];

    /// <summary>The side lists of the inputs of a summing junction, in input order.</summary>
    public IReadOnlyList<ComboBox> SideBoxes { get; private set; } = [];

    /// <summary>„Odwróć”.</summary>
    public Button? FlipButton { get; private set; }

    /// <summary>„Potwierdź” when removing inputs would disconnect wires, or null.</summary>
    public Button? ConfirmButton { get; private set; }

    /// <summary>„Anuluj” next to <see cref="ConfirmButton"/>, or null.</summary>
    public Button? CancelButton { get; private set; }

    /// <summary>The message about a wrong value, or null.</summary>
    public string? Error => _error;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        foreach (Control control in Controls)
        {
            Style(control);
        }

        Invalidate();
    }

    /// <summary>Commits the name field (as Enter or leaving the field does).</summary>
    public void CommitName()
    {
        if (_shown is { } element && NameBox is { } box && box.Text != element.Name)
        {
            Run(() => Report(_editor.RenameElement(element.Id, box.Text, out string? error), error));
        }
    }

    /// <summary>Commits the value field of a block.</summary>
    public void CommitValue()
    {
        if (_shown is BlockElement block && ValueBox is { } box && box.Text != (block.Value ?? ""))
        {
            Run(() => Report(_editor.SetBlockValue(block.Id, box.Text, out string? error), error));
        }
    }

    private void Report(bool applied, string? error)
    {
        _error = applied ? null : error;
        _rebuildPending = true;
    }

    private Element? Selected => _editor.Selection.Count == 1
        ? _editor.Diagram.Elements.FirstOrDefault(element => _editor.Selection.Contains(element.Id))
        : null;

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(Selected, _shown))
        {
            if (Selected?.Id != _shown?.Id)
            {
                _error = null;
                _pendingSumResize = null;
            }

            RebuildSoon();
        }
    }

    private void RebuildSoon()
    {
        if (_inHandler)
        {
            _rebuildPending = true;
        }
        else
        {
            Rebuild();
        }
    }

    // Runs a change from one of the bar's own controls; the controls are rebuilt only after the handler has returned.
    private void Run(Action action)
    {
        _inHandler = true;
        try
        {
            action();
        }
        finally
        {
            _inHandler = false;
        }

        if (_rebuildPending)
        {
            if (IsHandleCreated)
            {
                BeginInvoke(Rebuild);
            }
            else
            {
                Rebuild();
            }
        }
    }

    private void Rebuild()
    {
        _rebuildPending = false;
        Element? element = Selected;
        bool focused = ContainsFocus;
        SuspendLayout();
        List<Control> old = [.. Controls.Cast<Control>()];
        Controls.Clear();
        foreach (Control control in old)
        {
            control.Dispose();
        }

        _shown = element;
        NameBox = ValueBox = null;
        OrientationBox = InputCountBox = null;
        FlipButton = ConfirmButton = CancelButton = null;
        SignButtons = [];
        SideBoxes = [];
        Visible = element is not null;
        if (element is not null)
        {
            Build(element);
        }

        foreach (Control control in Controls)
        {
            Style(control);
        }

        ResumeLayout(performLayout: true);
        if (focused && element is not null)
        {
            Focus();
        }
    }

    private void Build(Element element)
    {
        Add(new Label { Text = string.Format(Ui.StatusLine, Ui.EditorPropertiesLabel, element.Name), Font = new Font(Font, FontStyle.Bold) });

        NameBox = TextField(element.Name, Ui.EditorElementNameLabel, CommitName);

        if (element is BlockElement block)
        {
            ValueBox = TextField(block.Value ?? "", Ui.EditorBlockValueLabel, CommitValue);
        }

        if (element is BlockElement or SumElement)
        {
            Orientation orientation = element is BlockElement b ? b.Orientation : ((SumElement)element).Orientation;
            OrientationBox = List(Orientations, Array.FindIndex(Orientations, c => c.Value == orientation), Ui.EditorElementOrientationLabel,
                choice => Run(() => Report(_editor.SetElementOrientation(element.Id, choice.Value, out string? error), error)));
        }

        if (element is SumElement sum)
        {
            Choice<int>[] counts = [.. (sum.Inputs.Length == 1 ? new[] { 1, 2, 3, 4 } : [2, 3, 4]).Select(n => new Choice<int>(n, n.ToString(System.Globalization.CultureInfo.InvariantCulture)))];
            InputCountBox = List(counts, Array.FindIndex(counts, c => c.Value == sum.Inputs.Length), Ui.EditorSumInputCountLabel,
                choice => Run(() => SetInputCount(sum.Id, choice.Value)));

            var signs = new List<Button>();
            var sides = new List<ComboBox>();
            for (int i = 0; i < sum.Inputs.Length; i++)
            {
                int index = i;
                SumInput input = sum.Inputs[i];
                string sign = input.Sign == Sign.Plus ? "+" : "−";
                var button = new Button
                {
                    Text = sign,
                    AccessibleName = string.Format(Ui.EditorSumToggleSign, index + 1, sign),
                    Size = new Size(LogicalToDeviceUnits(28), LogicalToDeviceUnits(24)),
                };
                button.Click += (_, _) => Run(() =>
                {
                    _editor.ToggleSumInputSign(sum.Id, index);
                    _rebuildPending = true;
                });
                signs.Add(button);
                string sideLabel = string.Format(Ui.EditorSumInputSideLabel, index + 1);
                sides.Add(List(Sides, Array.FindIndex(Sides, c => c.Value == input.Side), sideLabel,
                    choice => Run(() =>
                    {
                        _editor.SetSumInputSide(sum.Id, index, choice.Value);
                        _rebuildPending = true;
                    }), lead: button));
            }

            SignButtons = signs;
            SideBoxes = sides;
        }

        if (element is BlockElement or SumElement)
        {
            FlipButton = new Button { Text = Ui.EditorContextFlip, AutoSize = true };
            FlipButton.Click += (_, _) => Run(() =>
            {
                _editor.FlipSelectedElements();
                _rebuildPending = true;
            });
            Add(FlipButton);
        }

        if (_pendingSumResize is (string sumId, int count) && sumId == element.Id)
        {
            ConfirmButton = new Button { Text = Ui.EditorConfirm, AutoSize = true };
            ConfirmButton.Click += (_, _) => Run(() =>
            {
                _pendingSumResize = null;
                _editor.SetSumInputCount(sumId, count, confirmDisconnect: true, out _);
                _rebuildPending = true;
            });
            CancelButton = new Button { Text = Ui.EditorCancel, AutoSize = true };
            CancelButton.Click += (_, _) => Run(() =>
            {
                _pendingSumResize = null;
                _rebuildPending = true;
            });
            Add(Group(new Label { Text = Ui.EditorSumRemoveInputConfirm }, ConfirmButton, CancelButton));
        }

        if (_error is string message)
        {
            Add(new Label { Text = message, AccessibleRole = AccessibleRole.Alert, Tag = nameof(Error) });
        }
    }

    private void SetInputCount(string sumId, int count)
    {
        _editor.SetSumInputCount(sumId, count, confirmDisconnect: false, out bool requiresConfirmation);
        _pendingSumResize = requiresConfirmation ? (sumId, count) : null;
        _rebuildPending = true;
    }

    private void Add(Control control)
    {
        if (control is Label label)
        {
            label.AutoSize = true;
            label.Margin = new Padding(LogicalToDeviceUnits(4), LogicalToDeviceUnits(6), LogicalToDeviceUnits(2), 0);
        }

        Controls.Add(control);
    }

    // Controls that stay on one line together (a label and its field).
    private FlowLayoutPanel Group(params Control[] controls)
    {
        var group = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(Theme.Space(3)), 0),
        };
        foreach (Control control in controls)
        {
            if (control is Label label)
            {
                label.AutoSize = true;
                label.Margin = new Padding(LogicalToDeviceUnits(4), LogicalToDeviceUnits(6), LogicalToDeviceUnits(2), 0);
            }

            group.Controls.Add(control);
        }

        return group;
    }

    private TextBox TextField(string text, string label, Action commit)
    {
        var box = new TextBox { Text = text, AccessibleName = label, Width = LogicalToDeviceUnits(120) };
        Add(Group(new Label { Text = label }, box));
        box.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                commit();
                e.Handled = e.SuppressKeyPress = true;
            }
        };
        box.Leave += (_, _) =>
        {
            if (!box.IsDisposed && !_inHandler)
            {
                commit();
            }
        };
        return box;
    }

    // A list drawn by the bar itself, so that it takes the colours of the theme (also the dark one).
    private ComboBox List<T>(Choice<T>[] choices, int selected, string label, Action<Choice<T>> changed, Control? lead = null)
    {
        var box = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = label,
            FlatStyle = FlatStyle.Flat,
            DrawMode = DrawMode.OwnerDrawFixed,
        };
        box.DrawItem += (_, e) =>
        {
            bool highlighted = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var background = new SolidBrush(highlighted ? _palette.Accent : _palette.Surface))
            {
                e.Graphics.FillRectangle(background, e.Bounds);
            }

            if (e.Index >= 0)
            {
                TextRenderer.DrawText(e.Graphics, box.Items[e.Index]?.ToString(), box.Font, e.Bounds,
                    highlighted ? _palette.AccentText : _palette.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
        };
        box.Items.AddRange(choices);
        box.SelectedIndex = selected;
        box.Width = LogicalToDeviceUnits(96);
        box.SelectedIndexChanged += (_, _) =>
        {
            if (box.SelectedItem is Choice<T> choice)
            {
                changed(choice);
            }
        };
        Add(lead is null ? Group(new Label { Text = label }, box) : Group(lead, new Label { Text = label }, box));
        return box;
    }

    private void Style(Control control)
    {
        switch (control)
        {
            case FlowLayoutPanel group:
                foreach (Control child in group.Controls)
                {
                    Style(child);
                }

                break;
            case ComboBox combo:
                combo.BackColor = _palette.Surface;
                combo.ForeColor = _palette.Text;
                break;
            case Label { Tag: nameof(Error) } error:
                error.ForeColor = _palette.ErrorText;
                error.BackColor = _palette.ErrorBg;
                break;
            case Label label:
                label.ForeColor = _palette.Text;
                break;
            case TextBox text:
                text.BorderStyle = BorderStyle.FixedSingle;
                text.BackColor = _palette.Surface;
                text.ForeColor = _palette.Text;
                break;
            case Button button:
                button.FlatStyle = FlatStyle.Flat;
                button.UseVisualStyleBackColor = false;
                button.BackColor = _palette.Surface;
                button.ForeColor = _palette.Text;
                button.FlatAppearance.BorderColor = _palette.Border;
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editor.Changed -= OnEditorChanged;
        }

        base.Dispose(disposing);
    }
}
