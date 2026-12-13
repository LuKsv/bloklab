using System.ComponentModel;
using System.Text.RegularExpressions;
using BlokLab.Engine.Circuits;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Obwody” window: the series arm and the shunt arm of a voltage divider are built with buttons that append R, L or C
/// (in series with + or in parallel with ||) under the next free name, and „Rozwiąż” shows the divider step by step.
/// </summary>
public sealed partial class CircuitsForm : Form
{
    private static readonly Regex NamePattern = new(@"\b[RLC](\d+)\b", RegexOptions.Compiled);

    private StackPanel _results = new();

    /// <summary>A window in <paramref name="palette"/>.</summary>
    public CircuitsForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        seriesTextBox.Font = new Font(Theme.MathFontFamily, 10F);
        shuntTextBox.Font = new Font(Theme.MathFontFamily, 10F);
        valuesTextBox.Font = new Font(Theme.MathFontFamily, 10F);
        resultsPanel.Controls.Add(_results);
        AddButtons(seriesButtons, CircuitArm.Series);
        AddButtons(shuntButtons, CircuitArm.Shunt);
        Palette = palette;
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>The text of the series arm.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SeriesArm
    {
        get => seriesTextBox.Text;
        set => seriesTextBox.Text = value;
    }

    /// <summary>The text of the shunt arm.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ShuntArm
    {
        get => shuntTextBox.Text;
        set => shuntTextBox.Text = value;
    }

    /// <summary>The lines with the values of the elements.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Values
    {
        get => valuesTextBox.Text;
        set => valuesTextBox.Text = value;
    }

    /// <summary>The buttons that add an element to the series arm, in the order R+, L+, C+, R||, L||, C||.</summary>
    [Browsable(false)]
    public IReadOnlyList<Button> SeriesArmButtons => [.. seriesButtons.Controls.OfType<Button>()];

    /// <summary>The buttons that add an element to the shunt arm, in the same order.</summary>
    [Browsable(false)]
    public IReadOnlyList<Button> ShuntArmButtons => [.. shuntButtons.Controls.OfType<Button>()];

    /// <summary>The „Rozwiąż” button.</summary>
    [Browsable(false)]
    public Button SolveButton => solveButton;

    /// <summary>The result of the last solving, or null before it.</summary>
    [Browsable(false)]
    public TaskResult? LastResult { get; private set; }

    /// <summary>Every text shown in the results (for tests and screen readers).</summary>
    [Browsable(false)]
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        MathView { Node: { } node } => BlokLab.Algebra.Display.TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>Appends an element of <paramref name="kind"/> (R, L or C) to an arm under the next free name and gives it the value 1.</summary>
    /// <returns>The name given to the element.</returns>
    public string AddElement(CircuitArm arm, char kind, bool parallel)
    {
        if (kind is not ('R' or 'L' or 'C'))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Rodzaj elementu to R, L albo C.");
        }

        int number = NamePattern.Matches(SeriesArm + " " + ShuntArm + " " + Values)
            .Where(match => match.Value[0] == kind)
            .Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))
            .DefaultIfEmpty(0)
            .Max() + 1;
        string name = $"{kind}{number}";
        TextBox box = arm == CircuitArm.Series ? seriesTextBox : shuntTextBox;
        box.Text = string.IsNullOrWhiteSpace(box.Text) ? name : box.Text.TrimEnd() + (parallel ? " || " : " + ") + name;
        valuesTextBox.Text = (valuesTextBox.Text.TrimEnd() + Environment.NewLine + $"{name} = 1").TrimStart();
        return name;
    }

    /// <summary>Solves the circuit of the boxes and shows the solution or the Polish message (what „Rozwiąż” does).</summary>
    /// <returns>True when the circuit was solved.</returns>
    public bool Solve()
    {
        string text = $"szeregowo: {SeriesArm}\npoprzecznie: {ShuntArm}\n{Values.Replace("\r\n", "\n", StringComparison.Ordinal)}";
        TaskResult result = new CircuitTaskType().Solve(text);
        LastResult = result;
        var content = new StackPanel { AccessibleName = Ui.CircuitsHeading, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        if (!result.Succeeded)
        {
            content.Controls.Add(new WrapLabel(Ui.TasksErrorsTitle) { Tag = "problem", AccessibleRole = AccessibleRole.Alert, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
            foreach (string error in result.Errors)
            {
                content.Controls.Add(new WrapLabel("• " + error) { Tag = "problem" });
            }
        }
        else
        {
            foreach (Solution solution in result.Solutions)
            {
                SolutionContent.Add(content, solution, WindowsClipboard.SetText, null);
            }
        }

        Show(content);
        return result.Succeeded;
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

    private void AddButtons(FlowLayoutPanel panel, CircuitArm arm)
    {
        foreach (bool parallel in new[] { false, true })
        {
            foreach (char kind in "RLC")
            {
                string label = string.Format(System.Globalization.CultureInfo.CurrentCulture, parallel ? Ui.CircuitsAddParallel : Ui.CircuitsAddSeries, kind);
                var button = new Button { Text = (parallel ? "|| " : "+ ") + kind, AccessibleName = label, Size = new Size(64, 34), UseVisualStyleBackColor = true };
                button.Click += (_, _) => AddElement(arm, kind, parallel);
                panel.Controls.Add(button);
            }
        }
    }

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
