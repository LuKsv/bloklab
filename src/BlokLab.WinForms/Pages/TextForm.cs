// Biblioteki: kolekcje niezmienne, atrybuty projektanta; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Tekst” window (the twin of the website's /tekst): paste BlokScript, press „Rozwiąż” and see the solution by the Mason
/// formula and by the equations without drawing anything. A text with errors lists them in Polish with the place.
/// </summary>
// Okno tekstu schematu (BlokScript); klasa częściowa, dziedziczy po Form.
public sealed partial class TextForm : Form
{
    // Panel wyników.
    private StackPanel _results = new();

    /// <summary>A window in <paramref name="palette"/>, starting with the example script of the website.</summary>
    // Konstruktor.
    public TextForm(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka nagłówka.
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        // Czcionka kodu.
        scriptTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Tekst startowy.
        scriptTextBox.Text = Ui.TextStarterScript.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
        // Wyniki.
        resultsPanel.Controls.Add(_results);
        // Fokus w polu.
        ActiveControl = scriptTextBox;
        // Paleta.
        Palette = palette;
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>The BlokScript text in the box.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (tekst schematu).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Script
    {
        // Odczyt.
        get => scriptTextBox.Text;
        // Zapis.
        set => scriptTextBox.Text = value;
    }

    /// <summary>The errors of the last text, empty when it was fine.</summary>
    // Atrybut: projektant tego nie pokazuje (błędy).
    [Browsable(false)]
    public ImmutableArray<BlokScriptDiagnostic> Errors { get; private set; } = [];

    /// <summary>The solutions of the last text, one for every pair of input and output.</summary>
    // Atrybut: projektant tego nie pokazuje (transmitancje).
    [Browsable(false)]
    public ImmutableArray<TransferSolutions> Transfers { get; private set; } = [];

    /// <summary>The column with the errors or the solutions.</summary>
    // Atrybut: projektant tego nie pokazuje (wyniki).
    [Browsable(false)]
    public StackPanel Results => _results;

    /// <summary>The box of the BlokScript text.</summary>
    // Pole tekstu (do testów).
    internal TextBox ScriptBox => scriptTextBox;

    /// <summary>The „Rozwiąż” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk).
    [Browsable(false)]
    public Button SolveButton => solveButton;

    /// <summary>Every text shown under the button, in order (for tests and screen readers).</summary>
    // Atrybut: projektant tego nie pokazuje (teksty wyników).
    [Browsable(false)]
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        Formulas.MathView { Node: { } node } => Algebra.Display.TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>Parses <see cref="Script"/> and solves it, or lists the errors (what „Rozwiąż” does).</summary>
    /// <returns>True when the text was a diagram and has been solved.</returns>
    // Rozwiązuje tekst schematu.
    public bool Solve()
    {
        // Bez błędów.
        Errors = [];
        // Bez transmitancji.
        Transfers = [];
        // Parsujemy z błędami.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(Script);
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.TextHeading, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Błędy…
        if (parsed.Diagram is not Diagram diagram)
        {
            // …zapamiętujemy…
            Errors = parsed.Errors;
            // …nagłówek…
            content.Controls.Add(new WrapLabel(Ui.TextParseErrorsTitle) { Tag = "problem", AccessibleRole = AccessibleRole.Alert, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
            // …dla każdego błędu…
            foreach (BlokScriptDiagnostic error in parsed.Errors)
            {
                // …tekst…
                content.Controls.Add(new WrapLabel("• " + error.Message) { Tag = "problem" });
            }

            // …pokazujemy…
            Show(content);
            // …porażka.
            return false;
        }

        // Wszystkie transmitancje.
        Transfers = TransferSolutions.SolveAll(diagram);
        // Dla każdej…
        foreach (TransferSolutions transfer in Transfers)
        {
            // …nagłówek…
            content.Controls.Add(new WrapLabel($"{Ui.TextTransferTitle} {string.Format(Ui.SolutionPairName, transfer.OutputName, transfer.InputName)}") { Tag = "strong", Font = new Font(Theme.UiFontFamily, 12F, FontStyle.Bold) });
            // …Mason…
            SolutionContent.Add(content, transfer.Mason, WindowsClipboard.SetText, null);
            // …równania.
            SolutionContent.Add(content, transfer.Equations, WindowsClipboard.SetText, null);
        }

        // Pokazujemy.
        Show(content);
        // Sukces.
        return true;
    }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw.
        Theme.Apply(this, Palette);
    }

    // Zmiana rozmiaru…
    protected override void OnResize(EventArgs e)
    {
        // …metoda bazowa…
        base.OnResize(e);
        // …układ.
        Arrange();
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …ikona.
            Icon?.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // Klik „Rozwiąż”.
    private void solveButton_Click(object? sender, EventArgs e) => Solve();

    // Pokazuje nowe wyniki.
    private void Show(StackPanel content)
    {
        // Stare.
        StackPanel old = _results;
        // Nowe.
        _results = content;
        // Wstrzymujemy układ.
        resultsPanel.SuspendLayout();
        // Dodajemy nowe.
        resultsPanel.Controls.Add(content);
        // Usuwamy stare.
        resultsPanel.Controls.Remove(old);
        // Zwalniamy.
        old.Dispose();
        // Kolory.
        SolutionPanel.Style(content, Palette);
        // Układ.
        Arrange();
        // Wznawiamy.
        resultsPanel.ResumeLayout();
    }

    // Układa wyniki.
    private void Arrange()
    {
        // Szerokość.
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        // Układamy.
        _results.Arrange(width);
        // Wyższe niż panel…
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            // …węższe o pasek przewijania.
            _results.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        // Położenie z przewinięciem.
        _results.Location = new Point(resultsPanel.AutoScrollPosition.X, resultsPanel.AutoScrollPosition.Y);
    }

    // Wszystkie kontrolki potomne.
    private static IEnumerable<Control> Descendants(Control root)
    {
        // Dla każdego dziecka…
        foreach (Control child in root.Controls)
        {
            // …zwracamy…
            yield return child;
            // …dla każdego potomka…
            foreach (Control nested in Descendants(child))
            {
                // …zwracamy.
                yield return nested;
            }
        }
    }
}
