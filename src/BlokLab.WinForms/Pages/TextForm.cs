using System.Collections.Immutable;
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Tekst” window (the twin of the website's /tekst): paste BlokScript, press „Rozwiąż” and see the solution by the Mason
/// formula and by the equations without drawing anything. A text with errors lists them in Polish with the place.
/// </summary>
public sealed partial class TextForm : Form
{
    private StackPanel _results = new();

    /// <summary>A window in <paramref name="palette"/>, starting with the example script of the website.</summary>
    public TextForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        scriptTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        scriptTextBox.Text = Ui.TextStarterScript.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
        resultsPanel.Controls.Add(_results);
        ActiveControl = scriptTextBox;
        Palette = palette;
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>The BlokScript text in the box.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Script
    {
        get => scriptTextBox.Text;
        set => scriptTextBox.Text = value;
    }

    /// <summary>The errors of the last text, empty when it was fine.</summary>
    [Browsable(false)]
    public ImmutableArray<BlokScriptDiagnostic> Errors { get; private set; } = [];

    /// <summary>The solutions of the last text, one for every pair of input and output.</summary>
    [Browsable(false)]
    public ImmutableArray<TransferSolutions> Transfers { get; private set; } = [];

    /// <summary>The column with the errors or the solutions.</summary>
    [Browsable(false)]
    public StackPanel Results => _results;

    /// <summary>The box of the BlokScript text.</summary>
    internal TextBox ScriptBox => scriptTextBox;

    /// <summary>The „Rozwiąż” button.</summary>
    [Browsable(false)]
    public Button SolveButton => solveButton;

    /// <summary>Every text shown under the button, in order (for tests and screen readers).</summary>
    [Browsable(false)]
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        Formulas.MathView { Node: { } node } => Algebra.Display.TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>Parses <see cref="Script"/> and solves it, or lists the errors (what „Rozwiąż” does).</summary>
    /// <returns>True when the text was a diagram and has been solved.</returns>
    public bool Solve()
    {
        Errors = [];
        Transfers = [];
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(Script);
        var content = new StackPanel { AccessibleName = Ui.TextHeading, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        if (parsed.Diagram is not Diagram diagram)
        {
            Errors = parsed.Errors;
            content.Controls.Add(new WrapLabel(Ui.TextParseErrorsTitle) { Tag = "problem", AccessibleRole = AccessibleRole.Alert, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
            foreach (BlokScriptDiagnostic error in parsed.Errors)
            {
                content.Controls.Add(new WrapLabel("• " + error.Message) { Tag = "problem" });
            }

            Show(content);
            return false;
        }

        Transfers = TransferSolutions.SolveAll(diagram);
        foreach (TransferSolutions transfer in Transfers)
        {
            content.Controls.Add(new WrapLabel($"{Ui.TextTransferTitle} {string.Format(Ui.SolutionPairName, transfer.OutputName, transfer.InputName)}") { Tag = "strong", Font = new Font(Theme.UiFontFamily, 12F, FontStyle.Bold) });
            SolutionContent.Add(content, transfer.Mason, WindowsClipboard.SetText, null);
            SolutionContent.Add(content, transfer.Equations, WindowsClipboard.SetText, null);
        }

        Show(content);
        return true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Arrange();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void solveButton_Click(object? sender, EventArgs e) => Solve();

    private void Show(StackPanel content)
    {
        StackPanel old = _results;
        _results = content;
        resultsPanel.SuspendLayout();
        resultsPanel.Controls.Add(content);
        resultsPanel.Controls.Remove(old);
        old.Dispose();
        SolutionPanel.Style(content, Palette);
        Arrange();
        resultsPanel.ResumeLayout();
    }

    private void Arrange()
    {
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        _results.Arrange(width);
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            _results.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        _results.Location = new Point(resultsPanel.AutoScrollPosition.X, resultsPanel.AutoScrollPosition.Y);
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control nested in Descendants(child))
            {
                yield return nested;
            }
        }
    }
}
