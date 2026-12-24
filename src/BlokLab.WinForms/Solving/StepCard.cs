// Przestrzenie nazw: wzory, edycja, schemat, rozwiązania, płótno, kontrolki, wzory, motywy.
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// One step of the solution (the twin of the website's <c>StepCards.razor</c>): the name of the rule, its description,
/// the formulas and a picture of the diagram after the step, with new and changed elements marked.
/// </summary>
// Karta kroku rozwiązania; dziedziczy po StackPanel i realizuje IThemed.
public sealed class StepCard : StackPanel, IThemed
{
    // Kolor ramki.
    private Color _border = Theme.Light.Border;
    // Podpisy wzorów.
    private readonly List<WrapLabel> _captions = [];

    /// <summary>A card for <paramref name="step"/>; <paramref name="copy"/> puts formulas on the clipboard.</summary>
    // Konstruktor.
    public StepCard(SolutionStep step, Func<string, bool> copy, SumStyle sumStyle)
    {
        // Krok (nie może być null).
        Step = step ?? throw new ArgumentNullException(nameof(step));
        // Funkcja kopiowania nie może być null.
        ArgumentNullException.ThrowIfNull(copy);
        // Tytuł.
        string title = string.Format(Ui.SolutionStepCardTitle, step.Number, step.Title);
        // Nazwa dla czytników ekranu.
        AccessibleName = title;
        // Rola: pozycja listy.
        AccessibleRole = AccessibleRole.ListItem;
        // Wypełnienie.
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3)));
        // Odświeżanie przy zmianie rozmiaru.
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);

        // Nagłówek.
        Header = new StepHeader(step.Number, step.Title);
        // Dodajemy.
        Controls.Add(Header);
        // Treść.
        var body = new RichTextView { Content = step.Body, AccessibleName = title };
        // Najechanie przekazujemy dalej.
        body.ReferenceHover += (_, e) => ReferenceHover?.Invoke(this, e);
        // Dodajemy.
        Controls.Add(body);
        // Numer wzoru.
        int row = 0;
        // Dla każdego wzoru…
        foreach (MathNode formula in step.Formulas)
        {
            // The general formula comes first, the rows after it show the same for this diagram.
            var caption = new WrapLabel(row == 0 ? Ui.StepFormulaGeneral : Ui.StepFormulaHere) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText };
            // …zapamiętujemy podpis…
            _captions.Add(caption);
            // …dodajemy…
            Controls.Add(caption);
            // …wzór…
            Controls.Add(Formula(formula, copy, block: true));
            // …następny.
            row++;
        }

        // Jest rysunek schematu…
        if (step.Snapshot is Diagram snapshot)
        {
            // …stan edytora…
            var picture = new EditorState(Ui.EditorTexts);
            // …wczytujemy…
            picture.Load(snapshot, title);
            // …miniatura…
            Thumbnail = new DiagramCanvas(picture)
            {
                // …tylko do odczytu…
                ReadOnly = true,
                // …styl sumatora…
                SumStyle = sumStyle,
                // …nazwa dla czytników ekranu…
                AccessibleName = Ui.MiniDiagramLabel,
                // New elements green, changed ones amber; removed ones are not in the diagram after the step.
                FixedHighlights =
                [
                    new DiagramHighlight([.. step.Highlights.Added], [], HighlightStyle.New),
                    new DiagramHighlight([.. step.Highlights.Changed], [], HighlightStyle.Affected),
                ],
            };
            // …dodajemy…
            Controls.Add(Thumbnail);
            // …przycisk „Pokaż duży”…
            var large = new Button { Text = Ui.StepShowLarge, AccessibleName = string.Format(Ui.StepShowLargeFor, step.Number), AutoSize = true };
            // …klik: zdarzenie…
            large.Click += (_, _) => ShowLargeRequested?.Invoke(this, EventArgs.Empty);
            // …zapamiętujemy…
            ShowLargeButton = large;
            // …dodajemy…
            Controls.Add(large);
            // …dla każdej definicji…
            foreach (MathNode definition in step.Legend)
            {
                // …wzór…
                MathView line = Formula(definition, copy, block: false);
                // …opis…
                line.AccessibleDescription = Ui.SolutionLegendLabel;
                // …dodajemy.
                Controls.Add(line);
            }
        }
    }

    /// <summary>The head: the number in a circle and the rule as a pill.</summary>
    // Nagłówek.
    public StepHeader Header { get; }

    /// <summary>The small captions over the formula rows („Wzór ogólny”, „Dla tego schematu”), in the order of the rows.</summary>
    // Podpisy wzorów.
    public IReadOnlyList<WrapLabel> FormulaCaptions => _captions;

    /// <summary>The step shown.</summary>
    // Krok.
    public SolutionStep Step { get; }

    /// <summary>The picture of the diagram after the step, or null when the step has none.</summary>
    // Miniatura.
    public DiagramCanvas? Thumbnail { get; }

    /// <summary>How summing junctions are drawn in the picture.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        // Zapis…
        set
        {
            // …jest miniatura…
            if (Thumbnail is not null)
            {
                // …styl.
                Thumbnail.SumStyle = value;
            }
        }
    }

    /// <summary>The "Pokaż duży rysunek" button, or null when the step has no picture.</summary>
    // Przycisk „Pokaż duży”.
    public Button? ShowLargeButton { get; }

    /// <summary>The button "Pokaż duży rysunek" was pressed.</summary>
    // Zdarzenie: pokaż duży.
    public event EventHandler? ShowLargeRequested;

    /// <summary>The mouse entered or left a name of an element in the description.</summary>
    // Zdarzenie: najechano na odwołanie.
    public event EventHandler<ReferenceHoverEventArgs>? ReferenceHover;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kolor ramki.
        _border = palette.Border;
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(e);
        // Metoda bazowa.
        base.OnPaint(e);
        // Pióro.
        using var pen = new Pen(_border);
        // Ramka.
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    // Kontrolka wzoru.
    private static MathView Formula(MathNode node, Func<string, bool> copy, bool block) =>
        new(copy) { Node = node, Block = block, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(node) };
}
