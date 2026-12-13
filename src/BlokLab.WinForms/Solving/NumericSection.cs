using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Plots;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// The "Liczbowo" tab for one pair of output and input (the twin of the website's <c>NumericTab.razor</c>): the values of the
/// blocks with sliders, the result with the values put in, poles and zeros, stability, static gain, and the plots (step or
/// impulse response with its measures, the map of poles and zeros). It follows the diagram of the editor: a changed value
/// is written back with <see cref="EditorState.Apply"/> and everything is recomputed. The rows of values are kept while a
/// slider is moved, only their state and the results below change.
/// </summary>
public sealed class NumericSection : StackPanel, IThemed
{
    private readonly EditorState _editor;
    private readonly Func<string, bool> _copy;
    private readonly string _input;
    private readonly string _output;
    private readonly StackPanel _values = new() { Gap = 4, AccessibleName = Ui.NumericValuesTitle };
    private readonly StackPanel _results = new() { AccessibleName = Ui.SolutionTabNumeric };
    private readonly List<ValueRow> _rows = [];
    private readonly Dictionary<string, ParameterRange> _ranges = new(StringComparer.Ordinal);
    private ThemePalette _palette = Theme.Light;
    private Diagram? _shownDiagram;
    private bool _factored;
    private bool _decimals;
    private bool _impulse;
    private char _separator = ',';

    /// <summary>The numbers of the pair <paramref name="output"/>/<paramref name="input"/> of the diagram of <paramref name="editor"/>.</summary>
    public NumericSection(EditorState editor, string input, string output, Func<string, bool> copy)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        AccessibleName = Ui.SolutionTabNumeric;
        AccessibleRole = AccessibleRole.Pane;
        Gap = 8;
        Controls.Add(_values);
        Controls.Add(_results);
        _editor.Changed += OnEditorChanged;
        Refresh(rebuildRows: true);
    }

    /// <summary>The rows of values, in the order of the blocks.</summary>
    public IReadOnlyList<ValueRow> Rows => _rows;

    /// <summary>The column with the result, roots, stability and plots.</summary>
    public StackPanel Results => _results;

    /// <summary>Whether the result is shown factored (a product of factors) instead of expanded.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Factored
    {
        get => _factored;
        set
        {
            _factored = value;
            BuildResults();
        }
    }

    /// <summary>Whether numbers are shown as decimals (3 digits) instead of fractions.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Decimals
    {
        get => _decimals;
        set
        {
            _decimals = value;
            BuildResults();
        }
    }

    /// <summary>Whether the plot shows the impulse response instead of the step response.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Impulse
    {
        get => _impulse;
        set
        {
            _impulse = value;
            BuildResults();
        }
    }

    /// <summary>The decimal separator used when numbers are shown as decimals.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public char Separator
    {
        get => _separator;
        set
        {
            _separator = value;
            BuildResults();
        }
    }

    /// <summary>Delay between the last slider move and the recalculation, in milliseconds (0 for none).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int DebounceMilliseconds { get; set; } = 100;

    /// <summary>Every text shown, in order (for tests and screen readers).</summary>
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        MathView { Node: { } node } => TextFormatter.Format(node),
        ResultCard { Node: { } node } card => $"{card.Title}: {TextFormatter.Format(node)}",
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>The step or impulse response plot, or null while the values are missing.</summary>
    public LineChartView? ResponseChart => Descendants(_results).OfType<LineChartView>().FirstOrDefault();

    /// <summary>The map of poles and zeros, or null while the values are missing.</summary>
    public PoleZeroMapView? Map => Descendants(_results).OfType<PoleZeroMapView>().FirstOrDefault();

    /// <summary>Writes the text of the value of <paramref name="name"/> into the diagram (a block value or a symbol).</summary>
    public void SetValue(string name, string text) =>
        _editor.Apply(diagram => ValuePanel.SetText(diagram, name, text), Ui.NumericValueChange);

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        SolutionPanel.Style(_values, palette);
        SolutionPanel.Style(_results, palette);
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Highlights and the selection also change the editor; only another diagram changes the numbers.
        if (!ReferenceEquals(_shownDiagram, _editor.Diagram))
        {
            Refresh(rebuildRows: false);
        }
    }

    private void Refresh(bool rebuildRows)
    {
        _shownDiagram = _editor.Diagram;
        ValuePanel panel = ValuePanel.Of(_editor.Diagram);
        if (rebuildRows || _rows.Count != panel.Entries.Count || !_rows.Select(row => row.Name).SequenceEqual(panel.Entries.Select(entry => entry.Name)))
        {
            RebuildRows(panel);
        }
        else
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Update(panel.Entries[i]);
            }
        }

        BuildResults();
        Rearrange();
    }

    private void RebuildRows(ValuePanel panel)
    {
        foreach (ValueRow row in _rows)
        {
            row.Dispose();
        }

        _rows.Clear();
        _values.Controls.Clear();
        _values.Controls.Add(new WrapLabel(Ui.NumericValuesTitle) { Tag = "strong" });
        foreach (ValueEntry entry in panel.Entries)
        {
            var row = new ValueRow(this, entry, _ranges);
            _rows.Add(row);
            _values.Controls.Add(row.Panel);
        }

        SolutionPanel.Style(_values, _palette);
    }

    private NumberFormat Format => _decimals ? NumberFormat.Decimals(3, _separator) : NumberFormat.Fractions;

    private string Pair => string.Format(Ui.SolutionPairName, _output, _input);

    private void BuildResults()
    {
        ComparisonMessage = null;
        foreach (Control old in _results.Controls.Cast<Control>().ToArray())
        {
            _results.Controls.Remove(old);
            old.Dispose();
        }

        SubstitutedTransfer? transfer = null;
        try
        {
            transfer = _rows.Any(row => row.Entry.Error is not null) ? null : SubstitutedTransfer.Of(_editor.Diagram, _input, _output);
        }
        catch (Exception exception) when (exception is FormatException or DiagramException)
        {
            transfer = null;
        }

        if (transfer is not null)
        {
            AddTransfer(transfer);
        }

        SolutionPanel.Style(_results, _palette);
        Rearrange();
    }

    private void AddTransfer(SubstitutedTransfer transfer)
    {
        if (transfer.Equation is MathNode equation)
        {
            Add(new WrapLabel($"{Ui.NumericResultTitle} ({Pair})") { Tag = "strong" });
            Add(ToggleGroup(Ui.NumericFormLabel, (Ui.NumericFormExpanded, !_factored, true, () => Factored = false), (Ui.NumericFormFactored, _factored, transfer.FactoredDisplay is not null, () => Factored = true)));
            Add(ToggleGroup(Ui.NumericNumbersLabel, (Ui.NumericNumbersFractions, !_decimals, true, () => Decimals = false), (Ui.NumericNumbersDecimals, _decimals, true, () => Decimals = true)));
            Add(new ResultCard(Ui.NumericResultTitle, _copy) { Node = Format.Apply(transfer.EquationFor(_factored) ?? equation) });
        }
        else if (transfer.Message is string message)
        {
            Add(new WrapLabel(message) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText });
        }

        if (transfer.Substituted is not RationalFunction substituted)
        {
            return;
        }

        if (transfer.RemainingSymbols.Count > 0)
        {
            Add(new WrapLabel(string.Format(Ui.NumericNeedsValues, string.Join(", ", transfer.RemainingSymbols.Select(symbol => symbol.Name)))) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText });
            return;
        }

        if (transfer.PolesAndZeros is not PolesAndZeros roots)
        {
            return;
        }

        Stability stability = Stability.Of(roots);
        StaticGain gain = StaticGain.Of(substituted);
        Add(new WrapLabel($"{Ui.NumericPolesTitle} / {Ui.NumericZerosTitle}") { Tag = "strong" });
        Add(new WrapLabel($"{Ui.NumericPolesTitle}: {(roots.PoleTexts.IsEmpty ? Ui.NumericNone : string.Join("; ", roots.PoleTextsIn(Format)))}"));
        Add(new WrapLabel($"{Ui.NumericZerosTitle}: {(roots.ZeroTexts.IsEmpty ? Ui.NumericNone : string.Join("; ", roots.ZeroTextsIn(Format)))}"));
        foreach (string warning in roots.Warnings)
        {
            Add(new WrapLabel(warning) { Tag = "muted" });
        }

        Add(new WrapLabel(Ui.NumericStabilityTitle) { Tag = "strong" });
        Add(new WrapLabel(stability.Explanation) { Tag = stability.Verdict == StabilityVerdict.Unstable ? "problem" : null });
        Add(new WrapLabel($"{Ui.NumericGainTitle}: {(gain.Value is { } value ? UnicodeFormatter.Format(Format.Apply(MathNode.FromNumber(value))) : Ui.NumericGainInfinite)}"));
        Add(new WrapLabel(Ui.NumericPlotsTitle) { Tag = "strong" });
        AddStepResponse(substituted);
        AddResponseComparison(substituted);
        AddBode(substituted);
        Add(new PoleZeroMapView { Roots = roots });
    }

    // The mode buttons, the plot with its reference lines, the Dirac note and the measures of the step response.
    private void AddStepResponse(RationalFunction transfer)
    {
        Add(ToggleGroup(Ui.StepModeLabel, (Ui.StepModeStep, !_impulse, true, () => Impulse = false), (Ui.StepModeImpulse, _impulse, true, () => Impulse = true)));
        StepResponse response = _impulse ? StepResponse.Impulse(transfer) : StepResponse.Of(transfer);
        if (response.Message is string message)
        {
            Add(new WrapLabel(message) { Tag = "muted" });
            return;
        }

        string title = _impulse ? Ui.ImpulseResponseTitle : Ui.StepResponseTitle;
        StepMeasures? measures = _impulse ? null : StepMeasures.Of(transfer, response);
        List<PlotAnnotation> notes = [];
        if (measures is { IsAvailable: true })
        {
            notes.Add(PlotAnnotation.AtY(measures.FinalValue, $"{Ui.StepMeasureFinalShort} = {Fmt(measures.FinalValue)}"));
            if (measures.SettlingTime is { } settling && settling > 0)
            {
                notes.Add(PlotAnnotation.AtX(settling, $"{Ui.StepMeasureSettlingShort} = {Fmt(settling)} {Ui.StepUnitSeconds}"));
            }

            if (measures.OvershootPercent > 0.05)
            {
                notes.Add(PlotAnnotation.AtX(measures.PeakTime, $"{Fmt(measures.OvershootPercent)} %"));
            }
        }

        Add(new LineChartView
        {
            XLabel = Ui.StepResponseTimeAxis,
            YLabel = Ui.StepResponseOutputAxis,
            AccessibleName = title,
            Series = [new PlotSeries(title, response.Times, response.Values)],
            Annotations = notes,
        });
        if (response.DiracWeight != 0)
        {
            Add(new WrapLabel(string.Format(CultureInfo.CurrentCulture, Ui.ImpulseDiracNote, Fmt(response.DiracWeight))) { Tag = "muted" });
        }

        if (response.Diverged)
        {
            Add(new WrapLabel(Ui.StepResponseDiverged) { Tag = "muted" });
        }

        if (measures is { IsAvailable: true })
        {
            Add(new WrapLabel($"{Ui.StepMeasureFinal}: {Fmt(measures.FinalValue)}"));
            Add(new WrapLabel($"{Ui.StepMeasureOvershoot}: {Fmt(measures.OvershootPercent)} %"));
            Add(new WrapLabel($"{Ui.StepMeasurePeak}: {Fmt(measures.PeakTime)} {Ui.StepUnitSeconds}"));
            Add(new WrapLabel($"{Ui.StepMeasureRise}: {(measures.RiseTime is { } rise ? Fmt(rise) + " " + Ui.StepUnitSeconds : "—")}"));
            Add(new WrapLabel($"{Ui.StepMeasureSettling}: {(measures.SettlingTime is { } settle ? Fmt(settle) + " " + Ui.StepUnitSeconds : "—")}"));
        }
        else if (measures?.Message is string unavailable)
        {
            Add(new WrapLabel(unavailable) { Tag = "muted" });
        }
    }

    /// <summary>The chart of the exact step response and the simulated one, or null when there is none (see <see cref="ComparisonMessage"/>).</summary>
    public LineChartView? ComparisonChart => Descendants(_results).OfType<LineChartView>().FirstOrDefault(chart => chart.AccessibleName == Ui.ComparisonTitle);

    /// <summary>The Polish line saying why the two responses are not compared (or the largest difference when they are), or null before the numbers are shown.</summary>
    public string? ComparisonMessage { get; private set; }

    /// <summary>The Bode plot of the result with the values put in, or null when there is none.</summary>
    public BodeView? Bode => Descendants(_results).OfType<BodeView>().FirstOrDefault();

    // The magnitude and the phase of G(jω) on a logarithmic grid, one under the other, with a common cursor.
    private void AddBode(RationalFunction transfer)
    {
        FrequencyResponse response = FrequencyResponse.Of(transfer);
        Add(new WrapLabel(Ui.BodeTitle) { Tag = "strong" });
        if (response.Message is string message)
        {
            Add(new WrapLabel(message) { Tag = "muted" });
            return;
        }

        Add(new BodeView { Response = response });
    }

    // The exact y(t) from the inverse Laplace transform and the simulation on one chart, with the largest difference below it.
    private void AddResponseComparison(RationalFunction transfer)
    {
        ResponseComparison comparison = ResponseComparison.Of(transfer);
        Add(new WrapLabel(Ui.ComparisonTitle) { Tag = "strong" });
        if (comparison.Message is string message)
        {
            ComparisonMessage = message;
            Add(new WrapLabel(message) { Tag = "muted" });
            return;
        }

        ComparisonMessage = string.Format(CultureInfo.CurrentCulture, Ui.ComparisonMaxDifference, comparison.MaxDifference < 0.0005 ? $"< 0{_separator}001" : Fmt(comparison.MaxDifference), Fmt(comparison.MaxDifferenceTime));
        Add(new LineChartView
        {
            XLabel = Ui.StepResponseTimeAxis,
            YLabel = Ui.StepResponseOutputAxis,
            AccessibleName = Ui.ComparisonTitle,
            ShowLegend = true,
            Series =
            [
                new PlotSeries(Ui.ComparisonAnalytic, comparison.Times, comparison.Analytic),
                new PlotSeries(Ui.ComparisonSimulated, comparison.Times, comparison.Simulated),
            ],
        });
        Add(new WrapLabel(ComparisonMessage));
    }

    private static string Fmt(double value) => PlotTicks.Label(Math.Round(value, 3), 0.001);

    private void Add(Control control) => _results.Controls.Add(control);

    // Buttons that act as a radio group; the chosen one is highlighted (Tag "selected").
    private static FlowLayoutPanel ToggleGroup(string label, params (string Text, bool Selected, bool Enabled, Action Choose)[] choices)
    {
        var group = new FlowLayoutPanel { WrapContents = true, AccessibleName = label, AccessibleRole = AccessibleRole.Grouping };
        foreach ((string text, bool selected, bool enabled, Action choose) in choices)
        {
            var button = new Button { Text = text, AccessibleName = text, AutoSize = true, Enabled = enabled, Tag = selected ? "selected" : null };
            button.Click += (_, _) => choose();
            group.Controls.Add(button);
        }

        return group;
    }

    private void Rearrange()
    {
        if (Parent is not null)
        {
            // The column above lays out the section again with its new height.
            Parent.PerformLayout();
            if (Parent is StackPanel stack && stack.Width > 0)
            {
                stack.Arrange(stack.Width);
            }
        }
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            if (child is not ResultCard)
            {
                foreach (Control nested in Descendants(child))
                {
                    yield return nested;
                }
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editor.Changed -= OnEditorChanged;
            foreach (ValueRow row in _rows)
            {
                row.Dispose();
            }
        }

        base.Dispose(disposing);
    }

    /// <summary>One value of the tab: its name, the field, the status and, for a plain number, a slider.</summary>
    public sealed class ValueRow : IDisposable
    {
        private readonly NumericSection _owner;
        private readonly Dictionary<string, ParameterRange> _ranges;
        private readonly System.Windows.Forms.Timer _debounce = new();
        private readonly Label _status;
        private bool _updating;
        private string _pending = "";

        internal ValueRow(NumericSection owner, ValueEntry entry, Dictionary<string, ParameterRange> ranges)
        {
            _owner = owner;
            _ranges = ranges;
            Entry = entry;
            Name = entry.Name;
            Panel = new FlowLayoutPanel { WrapContents = true, AutoSize = true, AccessibleName = string.Format(Ui.NumericValueName, entry.Name), AccessibleRole = AccessibleRole.Grouping };
            Panel.Controls.Add(new Label { Text = string.Format(Ui.NumericValueName, entry.Name), AutoSize = true, AccessibleName = string.Format(Ui.NumericValueName, entry.Name), Margin = new Padding(0, 6, 4, 0) });
            Field = new TextBox { Text = entry.Text, Width = 140, AccessibleName = entry.Name, PlaceholderText = Ui.NumericValueHint };
            Field.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Commit();
                }
            };
            Field.Leave += (_, _) => Commit();
            Panel.Controls.Add(Field);
            _status = new Label { AutoSize = true, Margin = new Padding(4, 6, 0, 0), AccessibleRole = AccessibleRole.StaticText };
            Panel.Controls.Add(_status);
            _debounce.Tick += (_, _) =>
            {
                _debounce.Stop();
                Apply(_pending);
            };
            Update(entry);
        }

        /// <summary>The name of the value (a block name or a symbol).</summary>
        public string Name { get; }

        /// <summary>The state of the value as the panel computed it last.</summary>
        public ValueEntry Entry { get; private set; }

        /// <summary>The row.</summary>
        public FlowLayoutPanel Panel { get; }

        /// <summary>The field with the text of the value.</summary>
        public TextBox Field { get; }

        /// <summary>The slider of a plain number, or null.</summary>
        public TrackBar? Slider { get; private set; }

        /// <summary>The status: "ustawiona", "zostaje symbolem" or the error.</summary>
        public string StatusText => _status.Text;

        /// <summary>The range of the slider, or null.</summary>
        public ParameterRange? Range { get; private set; }

        /// <summary>Moves the slider to <paramref name="index"/> (0 is the minimum of the range), as the mouse would.</summary>
        public void Slide(int index)
        {
            if (Slider is null || Range is null)
            {
                return;
            }

            Slider.Value = Math.Clamp(index, Slider.Minimum, Slider.Maximum);
            OnScroll();
        }

        /// <summary>Takes the new state of the value without touching a field that is being typed in or a slider that is being moved.</summary>
        internal void Update(ValueEntry entry)
        {
            _updating = true;
            try
            {
                Entry = entry;
                if (!Field.Focused)
                {
                    Field.Text = entry.Text;
                }

                _status.Text = entry.Error ?? (entry.HasValue ? Ui.NumericValueOk : Ui.NumericValueStaysSymbol);
                _status.Tag = entry.Error is null ? "muted" : "problem";
                UpdateSlider(entry);
            }
            finally
            {
                _updating = false;
            }
        }

        public void Dispose()
        {
            _debounce.Dispose();
            Panel.Dispose();
        }

        // A slider for every value that is a plain number; the range is kept while the value stays inside it.
        private void UpdateSlider(ValueEntry entry)
        {
            if (!entry.HasValue || !TryConstant(entry.Text, out double value))
            {
                RemoveSlider();
                return;
            }

            if (!_ranges.TryGetValue(entry.Name, out ParameterRange? range) || !range.Contains(value))
            {
                range = ParameterRange.For(value);
                _ranges[entry.Name] = range;
            }

            int count = (int)Math.Round((range.Max - range.Min) / range.Step);
            int index = Math.Clamp((int)Math.Round((value - range.Min) / range.Step), 0, count);
            if (Slider is null)
            {
                Slider = new TrackBar { AutoSize = false, Width = 160, Height = 28, TickStyle = TickStyle.None, AccessibleName = string.Format(Ui.NumericValueSliderName, entry.Name) };
                Slider.Scroll += (_, _) => OnScroll();
                Panel.Controls.Add(Slider);
                Panel.Controls.SetChildIndex(Slider, 2);
            }

            if (Range != range || Slider.Maximum != count)
            {
                Slider.Minimum = 0;
                Slider.Maximum = count;
                Range = range;
            }

            if (Slider.Value != index && !Slider.Capture)
            {
                Slider.Value = index;
            }
        }

        private void RemoveSlider()
        {
            if (Slider is null)
            {
                return;
            }

            Panel.Controls.Remove(Slider);
            Slider.Dispose();
            Slider = null;
            Range = null;
        }

        private void OnScroll()
        {
            if (_updating || Slider is null || Range is null)
            {
                return;
            }

            _pending = Range.Text(Range.Min + (Slider.Value * Range.Step));
            Field.Text = _pending;
            if (_owner.DebounceMilliseconds <= 0)
            {
                Apply(_pending);
                return;
            }

            _debounce.Stop();
            _debounce.Interval = _owner.DebounceMilliseconds;
            _debounce.Start();
        }

        private void Commit()
        {
            if (!_updating && Field.Text != Entry.Text)
            {
                Apply(Field.Text);
            }
        }

        private void Apply(string text) => _owner.SetValue(Name, text);

        private static bool TryConstant(string text, out double value)
        {
            value = 0;
            try
            {
                RationalFunction function = BlockValues.Parse(text);
                if (!function.Numerator.IsConstant || !function.Denominator.IsConstant)
                {
                    return false;
                }

                BigRational top = function.Numerator.IsZero ? BigRational.Zero : function.Numerator.Terms[0].Coefficient;
                BigRational bottom = function.Denominator.Terms[0].Coefficient;
                value = (top / bottom).ToDouble();
                return double.IsFinite(value);
            }
            catch (Exception exception) when (exception is FormatException or DivideByZeroException)
            {
                return false;
            }
        }
    }
}
