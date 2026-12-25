// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw tekstu schematu.
namespace BlokLab.WinForms.Scripting;

/// <summary>
/// The text view of the diagram under the canvas (the twin of the website's <c>ScriptView.razor</c>): the BlokScript of the
/// drawing in a text box, kept in step with it by <see cref="ScriptViewState"/>. Half a second after the user stops typing the
/// text goes to the drawing; errors are listed under the text and the drawing stays as it was.
/// </summary>
// Panel tekstu schematu (BlokScript); dziedziczy po Panel, realizuje IThemed.
public sealed class ScriptPanel : Panel, IThemed
{
    // Stan tekstu.
    private readonly ScriptViewState _state;
    // Tytuł.
    private readonly Label _title;
    // Przycisk zamknięcia.
    private readonly Button _close;
    // Pomoc.
    private readonly Label _help;
    // Pole tekstu.
    private readonly TextBox _text;
    // Błędy.
    private readonly Label _errors;
    // Zegar opóźnienia.
    private readonly System.Windows.Forms.Timer _debounce = new();
    // Czy trwa pokazywanie.
    private bool _showing;

    /// <summary>A panel for <paramref name="state"/>.</summary>
    // Konstruktor.
    public ScriptPanel(ScriptViewState state)
    {
        // Stan nie może być null.
        _state = state ?? throw new ArgumentNullException(nameof(state));
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.EditorScriptLabel;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Margines.
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2)));
        // Tytuł.
        _title = new Label { Text = Ui.EditorScriptLabel, AccessibleName = Ui.EditorScriptLabel, AutoSize = true, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold), Dock = DockStyle.Left };
        // Przycisk zamknięcia.
        _close = new Button { Text = Ui.EditorScriptCloseText, AccessibleName = Ui.EditorScriptClose, AutoSize = true, Dock = DockStyle.Right };
        // Nagłówek.
        var header = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(30), AccessibleName = Ui.EditorScriptLabel };
        // Tytuł w nagłówku.
        header.Controls.Add(_title);
        // Przycisk w nagłówku.
        header.Controls.Add(_close);
        // Pomoc.
        _help = new Label { Text = Ui.EditorScriptHelp, AccessibleName = Ui.EditorScriptHelp, Dock = DockStyle.Top, Height = LogicalToDeviceUnits(36), Tag = "muted" };
        // Błędy.
        _errors = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 0, AccessibleRole = AccessibleRole.Alert, AccessibleName = Ui.EditorScriptErrorsTitle };
        // Pole tekstu.
        _text = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = false,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = false,
            Dock = DockStyle.Fill,
            // Czcionka kodu.
            Font = new Font(Theme.CodeFontFamily, 10F),
            // Nazwa dla czytników ekranu.
            AccessibleName = Ui.EditorScriptLabel,
            // Tekst ze stanu.
            Text = state.Text,
        };
        // Dodajemy pole.
        Controls.Add(_text);
        // Dodajemy błędy.
        Controls.Add(_errors);
        // Dodajemy pomoc.
        Controls.Add(_help);
        // Dodajemy nagłówek.
        Controls.Add(header);
        // Ukryty na starcie.
        Visible = false;

        // Opóźnienie.
        _debounce.Interval = DebounceMilliseconds;
        // Po opóźnieniu…
        _debounce.Tick += (_, _) =>
        {
            // …stop…
            _debounce.Stop();
            // …stosujemy.
            _state.Apply();
        };
        // Zmiana tekstu…
        _text.TextChanged += (_, _) =>
        {
            // …pokazywanie…
            if (_showing)
            {
                // …nic…
                return;
            }

            // …tekst…
            _state.SetText(_text.Text);
            // …bez opóźnienia…
            if (DebounceMilliseconds <= 0)
            {
                // …od razu…
                _state.Apply();
                // …koniec…
                return;
            }

            // …opóźnienie…
            _debounce.Interval = DebounceMilliseconds;
            // …stop…
            _debounce.Stop();
            // …start.
            _debounce.Start();
        };
        // Klik zamknięcia: zdarzenie.
        _close.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        // Zmiana stanu: odświeżamy.
        _state.Changed += (_, _) => Refill();
        // Odświeżamy.
        Refill();
    }

    /// <summary>Raised when the user presses „×”.</summary>
    // Zdarzenie: prośba o zamknięcie.
    public event EventHandler? CloseRequested;

    /// <summary>Quiet time after typing before the text is applied to the drawing, in milliseconds (0 applies at once).</summary>
    // Atrybut projektanta: domyślnie 500 ms (opóźnienie).
    [DefaultValue(500)]
    public int DebounceMilliseconds { get; set; } = 500;

    /// <summary>The text box.</summary>
    // Atrybut: projektant tego nie pokazuje (pole tekstu).
    [Browsable(false)]
    public TextBox TextBox => _text;

    /// <summary>The list of errors under the text (empty text when the script is fine).</summary>
    // Atrybut: projektant tego nie pokazuje (błędy).
    [Browsable(false)]
    public string ErrorText => _errors.Text;

    /// <summary>The "×" button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk zamknięcia).
    [Browsable(false)]
    public Button CloseButton => _close;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Dla każdego dziecka…
        foreach (Control child in Controls)
        {
            // …motyw.
            Theme.Apply(child, palette);
        }

        // Kolor pomocy.
        _help.ForeColor = palette.TextMuted;
        // Kolor błędów.
        _errors.ForeColor = palette.ErrorText;
        // Tło błędów.
        _errors.BackColor = palette.ErrorBg;
    }

    // The text and the errors follow the state; a text being typed is not overwritten.
    private void Refill()
    {
        // Początek.
        _showing = true;
        // Próbujemy…
        try
        {
            // …inny tekst…
            if (_text.Text != _state.Text)
            {
                // …ustawiamy…
                _text.Text = _state.Text;
            }

            // …bez błędów…
            if (_state.Errors.IsEmpty)
            {
                // …pusto…
                _errors.Text = "";
                // …bez wysokości…
                _errors.Height = 0;
                // …bez opisu…
                _text.AccessibleDescription = null;
            }
            // …są błędy…
            else
            {
                // …tekst…
                _errors.Text = Ui.EditorScriptErrorsTitle + Environment.NewLine + string.Join(Environment.NewLine, _state.Errors.Select(error => "• " + error.Message));
                // …wysokość…
                _errors.Height = LogicalToDeviceUnits(18) * (1 + _state.Errors.Length) + LogicalToDeviceUnits(6);
                // …opis dla czytników ekranu.
                _text.AccessibleDescription = _errors.Text;
            }
        }
        // Zawsze…
        finally
        {
            // …koniec.
            _showing = false;
        }
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …zegar…
            _debounce.Dispose();
            // …stan.
            _state.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
