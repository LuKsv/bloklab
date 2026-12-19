using System.ComponentModel;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Zadania” window: tiles of the task types from <see cref="TaskTypeRegistry"/> (the last used one first), the box for the
/// data of the task, „Rozwiąż” and the solution step by step. A mistake in the data is shown in Polish, never as an exception.
/// </summary>
public sealed partial class TasksForm : Form
{
    private readonly TaskTypeRegistry _registry;
    private readonly List<TileButton> _tiles = [];
    private StackPanel _results = new();
    private ITaskType _selected;

    /// <summary>The identifier of the type used last in this run of the program (null before the first use).</summary>
    public static string? RecentTypeId { get; private set; }

    /// <summary>A window in <paramref name="palette"/> with the types of <paramref name="registry"/> (the default registry when null).</summary>
    public TasksForm(ThemePalette palette, TaskTypeRegistry? registry = null)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _registry = registry ?? TaskTypeRegistry.Default;
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        inputTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        resultsPanel.Controls.Add(_results);
        foreach (ITaskType type in Ordered())
        {
            var tile = new TileButton
            {
                Text = type.Name,
                AccessibleName = type.Name,
                Tag = type,
                Size = new Size(150, 52),
                Margin = new Padding(0, 0, 8, 8),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = true,
            };
            tile.Click += (_, _) => Select(type);
            tilesPanel.Controls.Add(tile);
            _tiles.Add(tile);
        }

        Palette = palette;
        _selected = Ordered().First();
        Select(_selected);
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>The chosen type.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ITaskType SelectedType => _selected;

    /// <summary>The box of the data of the task.</summary>
    internal TextBox InputBox => inputTextBox;

    /// <summary>The data of the task typed in the box.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Input
    {
        get => inputTextBox.Text;
        set => inputTextBox.Text = value;
    }

    /// <summary>The tiles in the order shown.</summary>
    [Browsable(false)]
    public IReadOnlyList<TileButton> Tiles => _tiles;

    /// <summary>The „Rozwiąż” button.</summary>
    [Browsable(false)]
    public Button SolveButton => solveButton;

    /// <summary>The „Wstaw przykład” button.</summary>
    [Browsable(false)]
    public Button ExampleButton => exampleButton;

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

    /// <summary>Chooses a type: shows its description and puts its example into the box when the box is empty or holds another type's example.</summary>
    public void Select(ITaskType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        bool replaceable = string.IsNullOrWhiteSpace(inputTextBox.Text) || _registry.Types.Any(other => Normalize(other.Example) == Normalize(inputTextBox.Text));
        _selected = type;
        descriptionLabel.Text = type.Description;
        foreach (TileButton tile in _tiles)
        {
            bool chosen = ReferenceEquals(tile.Tag, type);
            tile.Font = new Font(Font, chosen ? FontStyle.Bold : FontStyle.Regular);
            tile.AccessibleDescription = chosen ? "wybrany" : null;
        }

        if (replaceable)
        {
            inputTextBox.Text = type.Example.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
        }
    }

    /// <summary>Chooses <paramref name="type"/>, puts <paramref name="input"/> into the box and solves it (the „Zbadaj stabilność” button of the solution panel).</summary>
    /// <returns>True when the task was solved.</returns>
    public bool Study(ITaskType type, string input)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(input);
        Select(type);
        Input = input;
        return Solve();
    }

    /// <summary>Solves the data of the box with the chosen type and shows the solutions or the errors (what „Rozwiąż” does).</summary>
    /// <returns>True when the task was solved.</returns>
    public bool Solve()
    {
        RecentTypeId = _selected.Id;
        TaskResult result = _selected.Solve(Input.Replace("\r\n", "\n", StringComparison.Ordinal));
        LastResult = result;
        var content = new StackPanel { AccessibleName = Ui.TasksHeading, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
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

    private void exampleButton_Click(object? sender, EventArgs e) =>
        inputTextBox.Text = _selected.Example.Replace("\n", Environment.NewLine, StringComparison.Ordinal);

    private IEnumerable<ITaskType> Ordered() =>
        _registry.Types.OrderBy(type => type.Id == RecentTypeId ? 0 : 1);

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();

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
