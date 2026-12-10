using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Scripting;

/// <summary>
/// The text view of the diagram under the canvas (the twin of the website's <c>ScriptView.razor</c>): the BlokScript of the
/// drawing in a text box, kept in step with it by <see cref="ScriptViewState"/>. Half a second after the user stops typing the
/// text goes to the drawing; errors are listed under the text and the drawing stays as it was.
/// </summary>
public sealed class ScriptPanel : Panel, IThemed
{
    private readonly ScriptViewState _state;
    private readonly Label _title;
    private readonly Button _close;
    private readonly Label _help;
    private readonly TextBox _text;
    private readonly Label _errors;
    private readonly System.Windows.Forms.Timer _debounce = new();
    private bool _showing;

    /// <summary>A panel for <paramref name="state"/>.</summary>
    public ScriptPanel(ScriptViewState state)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        AccessibleName = Ui.EditorScriptLabel;
        AccessibleRole = AccessibleRole.Pane;
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2)));
        _title = new Label { Text = Ui.EditorScriptLabel, AccessibleName = Ui.EditorScriptLabel, AutoSize = true, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold), Dock = DockStyle.Left };
        _close = new Button { Text = Ui.EditorScriptCloseText, AccessibleName = Ui.EditorScriptClose, AutoSize = true, Dock = DockStyle.Right };
        var header = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(30), AccessibleName = Ui.EditorScriptLabel };
        header.Controls.Add(_title);
        header.Controls.Add(_close);
        _help = new Label { Text = Ui.EditorScriptHelp, AccessibleName = Ui.EditorScriptHelp, Dock = DockStyle.Top, Height = LogicalToDeviceUnits(36), Tag = "muted" };
        _errors = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 0, AccessibleRole = AccessibleRole.Alert, AccessibleName = Ui.EditorScriptErrorsTitle };
        _text = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = false,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = false,
            Dock = DockStyle.Fill,
            Font = new Font(Theme.MathFontFamily, 10F),
            AccessibleName = Ui.EditorScriptLabel,
            Text = state.Text,
        };
        Controls.Add(_text);
        Controls.Add(_errors);
        Controls.Add(_help);
        Controls.Add(header);
        Visible = false;

        _debounce.Interval = DebounceMilliseconds;
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            _state.Apply();
        };
        _text.TextChanged += (_, _) =>
        {
            if (_showing)
            {
                return;
            }

            _state.SetText(_text.Text);
            if (DebounceMilliseconds <= 0)
            {
                _state.Apply();
                return;
            }

            _debounce.Interval = DebounceMilliseconds;
            _debounce.Stop();
            _debounce.Start();
        };
        _close.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        _state.Changed += (_, _) => Refill();
        Refill();
    }

    /// <summary>Raised when the user presses „×”.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Quiet time after typing before the text is applied to the drawing, in milliseconds (0 applies at once).</summary>
    [DefaultValue(500)]
    public int DebounceMilliseconds { get; set; } = 500;

    /// <summary>The text box.</summary>
    [Browsable(false)]
    public TextBox TextBox => _text;

    /// <summary>The list of errors under the text (empty text when the script is fine).</summary>
    [Browsable(false)]
    public string ErrorText => _errors.Text;

    /// <summary>The "×" button.</summary>
    [Browsable(false)]
    public Button CloseButton => _close;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        foreach (Control child in Controls)
        {
            Theme.Apply(child, palette);
        }

        _help.ForeColor = palette.TextMuted;
        _errors.ForeColor = palette.ErrorText;
        _errors.BackColor = palette.ErrorBg;
    }

    // The text and the errors follow the state; a text being typed is not overwritten.
    private void Refill()
    {
        _showing = true;
        try
        {
            if (_text.Text != _state.Text)
            {
                _text.Text = _state.Text;
            }

            if (_state.Errors.IsEmpty)
            {
                _errors.Text = "";
                _errors.Height = 0;
                _text.AccessibleDescription = null;
            }
            else
            {
                _errors.Text = Ui.EditorScriptErrorsTitle + Environment.NewLine + string.Join(Environment.NewLine, _state.Errors.Select(error => "• " + error.Message));
                _errors.Height = LogicalToDeviceUnits(18) * (1 + _state.Errors.Length) + LogicalToDeviceUnits(6);
                _text.AccessibleDescription = _errors.Text;
            }
        }
        finally
        {
            _showing = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _debounce.Dispose();
            _state.Dispose();
        }

        base.Dispose(disposing);
    }
}
