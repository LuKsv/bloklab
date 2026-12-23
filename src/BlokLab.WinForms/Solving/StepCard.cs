using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// One step of the solution (the twin of the website's <c>StepCards.razor</c>): the name of the rule, its description,
/// the formulas and a picture of the diagram after the step, with new and changed elements marked.
/// </summary>
public sealed class StepCard : StackPanel, IThemed
{
    private Color _border = Theme.Light.Border;
    private readonly List<WrapLabel> _captions = [];

    /// <summary>A card for <paramref name="step"/>; <paramref name="copy"/> puts formulas on the clipboard.</summary>
    public StepCard(SolutionStep step, Func<string, bool> copy, SumStyle sumStyle)
    {
        Step = step ?? throw new ArgumentNullException(nameof(step));
        ArgumentNullException.ThrowIfNull(copy);
        string title = string.Format(Ui.SolutionStepCardTitle, step.Number, step.Title);
        AccessibleName = title;
        AccessibleRole = AccessibleRole.ListItem;
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3)));
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);

        Header = new StepHeader(step.Number, step.Title);
        Controls.Add(Header);
        var body = new RichTextView { Content = step.Body, AccessibleName = title };
        body.ReferenceHover += (_, e) => ReferenceHover?.Invoke(this, e);
        Controls.Add(body);
        int row = 0;
        foreach (MathNode formula in step.Formulas)
        {
            // The general formula comes first, the rows after it show the same for this diagram.
            var caption = new WrapLabel(row == 0 ? Ui.StepFormulaGeneral : Ui.StepFormulaHere) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText };
            _captions.Add(caption);
            Controls.Add(caption);
            Controls.Add(Formula(formula, copy, block: true));
            row++;
        }

        if (step.Snapshot is Diagram snapshot)
        {
            var picture = new EditorState(Ui.EditorTexts);
            picture.Load(snapshot, title);
            Thumbnail = new DiagramCanvas(picture)
            {
                ReadOnly = true,
                SumStyle = sumStyle,
                AccessibleName = Ui.MiniDiagramLabel,
                // New elements green, changed ones amber; removed ones are not in the diagram after the step.
                FixedHighlights =
                [
                    new DiagramHighlight([.. step.Highlights.Added], [], HighlightStyle.New),
                    new DiagramHighlight([.. step.Highlights.Changed], [], HighlightStyle.Affected),
                ],
            };
            Controls.Add(Thumbnail);
            var large = new Button { Text = Ui.StepShowLarge, AccessibleName = string.Format(Ui.StepShowLargeFor, step.Number), AutoSize = true };
            large.Click += (_, _) => ShowLargeRequested?.Invoke(this, EventArgs.Empty);
            ShowLargeButton = large;
            Controls.Add(large);
            foreach (MathNode definition in step.Legend)
            {
                MathView line = Formula(definition, copy, block: false);
                line.AccessibleDescription = Ui.SolutionLegendLabel;
                Controls.Add(line);
            }
        }
    }

    /// <summary>The head: the number in a circle and the rule as a pill.</summary>
    public StepHeader Header { get; }

    /// <summary>The small captions over the formula rows („Wzór ogólny”, „Dla tego schematu”), in the order of the rows.</summary>
    public IReadOnlyList<WrapLabel> FormulaCaptions => _captions;

    /// <summary>The step shown.</summary>
    public SolutionStep Step { get; }

    /// <summary>The picture of the diagram after the step, or null when the step has none.</summary>
    public DiagramCanvas? Thumbnail { get; }

    /// <summary>How summing junctions are drawn in the picture.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        set
        {
            if (Thumbnail is not null)
            {
                Thumbnail.SumStyle = value;
            }
        }
    }

    /// <summary>The "Pokaż duży rysunek" button, or null when the step has no picture.</summary>
    public Button? ShowLargeButton { get; }

    /// <summary>The button "Pokaż duży rysunek" was pressed.</summary>
    public event EventHandler? ShowLargeRequested;

    /// <summary>The mouse entered or left a name of an element in the description.</summary>
    public event EventHandler<ReferenceHoverEventArgs>? ReferenceHover;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _border = palette.Border;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPaint(e);
        using var pen = new Pen(_border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    private static MathView Formula(MathNode node, Func<string, bool> copy, bool block) =>
        new(copy) { Node = node, Block = block, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(node) };
}
