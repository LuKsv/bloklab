// Biblioteka kultury; potem przestrzenie nazw projektu (algebra, edycja, schemat, numeryka, kontrolki, wzory, wykresy, motywy).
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

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The "Liczbowo" tab for one pair of output and input (the twin of the website's <c>NumericTab.razor</c>): the values of the
/// blocks with sliders, the result with the values put in, poles and zeros, stability, static gain, and the plots (step or
/// impulse response with its measures, the map of poles and zeros). It follows the diagram of the editor: a changed value
/// is written back with <see cref="EditorState.Apply"/> and everything is recomputed. The rows of values are kept while a
/// slider is moved, only their state and the results below change.
/// </summary>
// Część liczbowa: wartości, transmitancja po podstawieniu, bieguny, wykresy; dziedziczy po StackPanel i realizuje IThemed.
public sealed class NumericSection : StackPanel, IThemed
{
    // Stan edytora.
    private readonly EditorState _editor;
    // Funkcja kopiowania.
    private readonly Func<string, bool> _copy;
    // Nazwa wejścia.
    private readonly string _input;
    // Nazwa wyjścia.
    private readonly string _output;
    // Panel wartości.
    private readonly StackPanel _values = new() { Gap = 4, AccessibleName = Ui.NumericValuesTitle };
    // Panel wyników.
    private readonly StackPanel _results = new() { AccessibleName = Ui.SolutionTabNumeric };
    // Wiersze wartości.
    private readonly List<ValueRow> _rows = [];
    // Zakresy suwaków.
    private readonly Dictionary<string, ParameterRange> _ranges = new(StringComparer.Ordinal);
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Pokazany schemat.
    private Diagram? _shownDiagram;
    // Postać iloczynowa.
    private bool _factored;
    // Ułamki dziesiętne.
    private bool _decimals;
    // Odpowiedź impulsowa.
    private bool _impulse;
    // Separator dziesiętny.
    private char _separator = ',';

    /// <summary>The numbers of the pair <paramref name="output"/>/<paramref name="input"/> of the diagram of <paramref name="editor"/>.</summary>
    // Konstruktor.
    public NumericSection(EditorState editor, string input, string output, Func<string, bool> copy)
    {
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Wejście nie może być null.
        _input = input ?? throw new ArgumentNullException(nameof(input));
        // Wyjście nie może być null.
        _output = output ?? throw new ArgumentNullException(nameof(output));
        // Kopiowanie nie może być null.
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.SolutionTabNumeric;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Odstęp.
        Gap = 8;
        // Dodajemy wartości.
        Controls.Add(_values);
        // Dodajemy wyniki.
        Controls.Add(_results);
        // Nasłuchujemy zmian schematu.
        _editor.Changed += OnEditorChanged;
        // Budujemy.
        Refresh(rebuildRows: true);
    }

    /// <summary>The rows of values, in the order of the blocks.</summary>
    // Wiersze wartości.
    public IReadOnlyList<ValueRow> Rows => _rows;

    /// <summary>The column with the result, roots, stability and plots.</summary>
    // Panel wyników.
    public StackPanel Results => _results;

    /// <summary>Whether the result is shown factored (a product of factors) instead of expanded.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Factored
    {
        // Odczyt.
        get => _factored;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _factored = value;
            // …budujemy wyniki.
            BuildResults();
        }
    }

    /// <summary>Whether numbers are shown as decimals (3 digits) instead of fractions.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Decimals
    {
        // Odczyt.
        get => _decimals;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _decimals = value;
            // …budujemy wyniki.
            BuildResults();
        }
    }

    /// <summary>Whether the plot shows the impulse response instead of the step response.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Impulse
    {
        // Odczyt.
        get => _impulse;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _impulse = value;
            // …budujemy wyniki.
            BuildResults();
        }
    }

    /// <summary>The decimal separator used when numbers are shown as decimals.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public char Separator
    {
        // Odczyt.
        get => _separator;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _separator = value;
            // …budujemy wyniki.
            BuildResults();
        }
    }

    /// <summary>Delay between the last slider move and the recalculation, in milliseconds (0 for none).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int DebounceMilliseconds { get; set; } = 100;

    /// <summary>Every text shown, in order (for tests and screen readers).</summary>
    // Teksty wyników (do testów): wzory, karty i etykiety.
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        MathView { Node: { } node } => TextFormatter.Format(node),
        ResultCard { Node: { } node } card => $"{card.Title}: {TextFormatter.Format(node)}",
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>The step or impulse response plot, or null while the values are missing.</summary>
    // Wykres odpowiedzi.
    public LineChartView? ResponseChart => Descendants(_results).OfType<LineChartView>().FirstOrDefault();

    /// <summary>The map of poles and zeros, or null while the values are missing.</summary>
    // Mapa biegunów i zer.
    public PoleZeroMapView? Map => Descendants(_results).OfType<PoleZeroMapView>().FirstOrDefault();

    /// <summary>Writes the text of the value of <paramref name="name"/> into the diagram (a block value or a symbol).</summary>
    // Ustawia wartość parametru (jedna zmiana w historii).
    public void SetValue(string name, string text) =>
        _editor.Apply(diagram => ValuePanel.SetText(diagram, name, text), Ui.NumericValueChange);

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Kolory wartości.
        SolutionPanel.Style(_values, palette);
        // Kolory wyników.
        SolutionPanel.Style(_results, palette);
    }

    // Reakcja na zmianę schematu.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Highlights and the selection also change the editor; only another diagram changes the numbers.
        if (!ReferenceEquals(_shownDiagram, _editor.Diagram))
        {
            // Odświeżamy bez przebudowy wierszy.
            Refresh(rebuildRows: false);
        }
    }

    // Odświeża część liczbową.
    private void Refresh(bool rebuildRows)
    {
        // Pokazany schemat.
        _shownDiagram = _editor.Diagram;
        // Wartości schematu.
        ValuePanel panel = ValuePanel.Of(_editor.Diagram);
        // Inne parametry…
        if (rebuildRows || _rows.Count != panel.Entries.Count || !_rows.Select(row => row.Name).SequenceEqual(panel.Entries.Select(entry => entry.Name)))
        {
            // …przebudowa wierszy.
            RebuildRows(panel);
        }
        // Inaczej…
        else
        {
            // …dla każdego wiersza…
            for (int i = 0; i < _rows.Count; i++)
            {
                // …aktualizacja.
                _rows[i].Update(panel.Entries[i]);
            }
        }

        // Wyniki.
        BuildResults();
        // Układ.
        Rearrange();
    }

    // Buduje wiersze wartości.
    private void RebuildRows(ValuePanel panel)
    {
        // Dla każdego starego…
        foreach (ValueRow row in _rows)
        {
            // …zwalniamy.
            row.Dispose();
        }

        // Czyścimy listę.
        _rows.Clear();
        // Czyścimy panel.
        _values.Controls.Clear();
        // Nagłówek.
        _values.Controls.Add(new WrapLabel(Ui.NumericValuesTitle) { Tag = "strong" });
        // Dla każdej wartości…
        foreach (ValueEntry entry in panel.Entries)
        {
            // …wiersz…
            var row = new ValueRow(this, entry, _ranges);
            // …zapamiętujemy…
            _rows.Add(row);
            // …dodajemy.
            _values.Controls.Add(row.Panel);
        }

        // Kolory.
        SolutionPanel.Style(_values, _palette);
    }

    // Format liczb: dziesiętne albo ułamki.
    private NumberFormat Format => _decimals ? NumberFormat.Decimals(3, _separator) : NumberFormat.Fractions;

    // Nazwa pary wyjście/wejście.
    private string Pair => string.Format(Ui.SolutionPairName, _output, _input);

    // Buduje wyniki.
    private void BuildResults()
    {
        // Bez komunikatu porównania.
        ComparisonMessage = null;
        // Dla każdej starej kontrolki…
        foreach (Control old in _results.Controls.Cast<Control>().ToArray())
        {
            // …usuwamy…
            _results.Controls.Remove(old);
            // …zwalniamy.
            old.Dispose();
        }

        // Transmitancja po podstawieniu.
        SubstitutedTransfer? transfer = null;
        // Próbujemy…
        try
        {
            // …liczymy (gdy wartości bez błędów).
            transfer = _rows.Any(row => row.Entry.Error is not null) ? null : SubstitutedTransfer.Of(_editor.Diagram, _input, _output);
        }
        // Zły zapis albo błąd schematu…
        catch (Exception exception) when (exception is FormatException or DiagramException)
        {
            // …brak.
            transfer = null;
        }

        // Jest transmitancja…
        if (transfer is not null)
        {
            // …dodajemy wyniki.
            AddTransfer(transfer);
        }

        // Kolory.
        SolutionPanel.Style(_results, _palette);
        // Układ.
        Rearrange();
    }

    // Dodaje wyniki transmitancji.
    private void AddTransfer(SubstitutedTransfer transfer)
    {
        // Jest wzór…
        if (transfer.Equation is MathNode equation)
        {
            // …nagłówek…
            Add(new WrapLabel($"{Ui.NumericResultTitle} ({Pair})") { Tag = "strong" });
            // …przełącznik postaci…
            Add(ToggleGroup(Ui.NumericFormLabel, (Ui.NumericFormExpanded, !_factored, true, () => Factored = false), (Ui.NumericFormFactored, _factored, transfer.FactoredDisplay is not null, () => Factored = true)));
            // …przełącznik liczb…
            Add(ToggleGroup(Ui.NumericNumbersLabel, (Ui.NumericNumbersFractions, !_decimals, true, () => Decimals = false), (Ui.NumericNumbersDecimals, _decimals, true, () => Decimals = true)));
            // …karta wyniku.
            Add(new ResultCard(Ui.NumericResultTitle, _copy) { Node = Format.Apply(transfer.EquationFor(_factored) ?? equation) });
        }
        // Komunikat…
        else if (transfer.Message is string message)
        {
            // …tekst.
            Add(new WrapLabel(message) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText });
        }

        // Brak transmitancji…
        if (transfer.Substituted is not RationalFunction substituted)
        {
            // …koniec.
            return;
        }

        // Zostały symbole bez wartości…
        if (transfer.RemainingSymbols.Count > 0)
        {
            // …komunikat…
            Add(new WrapLabel(string.Format(Ui.NumericNeedsValues, string.Join(", ", transfer.RemainingSymbols.Select(symbol => symbol.Name)))) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText });
            // …koniec.
            return;
        }

        // Brak biegunów…
        if (transfer.PolesAndZeros is not PolesAndZeros roots)
        {
            // …koniec.
            return;
        }

        // Stabilność.
        Stability stability = Stability.Of(roots);
        // Wzmocnienie statyczne.
        StaticGain gain = StaticGain.Of(substituted);
        // Nagłówek biegunów i zer.
        Add(new WrapLabel($"{Ui.NumericPolesTitle} / {Ui.NumericZerosTitle}") { Tag = "strong" });
        // Bieguny.
        Add(new WrapLabel($"{Ui.NumericPolesTitle}: {(roots.PoleTexts.IsEmpty ? Ui.NumericNone : string.Join("; ", roots.PoleTextsIn(Format)))}"));
        // Zera.
        Add(new WrapLabel($"{Ui.NumericZerosTitle}: {(roots.ZeroTexts.IsEmpty ? Ui.NumericNone : string.Join("; ", roots.ZeroTextsIn(Format)))}"));
        // Dla każdego ostrzeżenia…
        foreach (string warning in roots.Warnings)
        {
            // …tekst.
            Add(new WrapLabel(warning) { Tag = "muted" });
        }

        // Nagłówek stabilności.
        Add(new WrapLabel(Ui.NumericStabilityTitle) { Tag = "strong" });
        // Wyjaśnienie.
        Add(new WrapLabel(stability.Explanation) { Tag = stability.Verdict == StabilityVerdict.Unstable ? "problem" : null });
        // Wzmocnienie.
        Add(new WrapLabel($"{Ui.NumericGainTitle}: {(gain.Value is { } value ? UnicodeFormatter.Format(Format.Apply(MathNode.FromNumber(value))) : Ui.NumericGainInfinite)}"));
        // Nagłówek wykresów.
        Add(new WrapLabel(Ui.NumericPlotsTitle) { Tag = "strong" });
        // Odpowiedź skokowa.
        AddStepResponse(substituted);
        // Porównanie.
        AddResponseComparison(substituted);
        // Wykres Bodego.
        AddBode(substituted);
        // Mapa biegunów i zer.
        Add(new PoleZeroMapView { Roots = roots });
    }

    // The mode buttons, the plot with its reference lines, the Dirac note and the measures of the step response.
    private void AddStepResponse(RationalFunction transfer)
    {
        // Przełącznik: skok albo impuls.
        Add(ToggleGroup(Ui.StepModeLabel, (Ui.StepModeStep, !_impulse, true, () => Impulse = false), (Ui.StepModeImpulse, _impulse, true, () => Impulse = true)));
        // Odpowiedź.
        StepResponse response = _impulse ? StepResponse.Impulse(transfer) : StepResponse.Of(transfer);
        // Komunikat…
        if (response.Message is string message)
        {
            // …tekst…
            Add(new WrapLabel(message) { Tag = "muted" });
            // …koniec.
            return;
        }

        // Tytuł.
        string title = _impulse ? Ui.ImpulseResponseTitle : Ui.StepResponseTitle;
        // Wskaźniki (tylko przy skoku).
        StepMeasures? measures = _impulse ? null : StepMeasures.Of(transfer, response);
        // Opisy na wykresie.
        List<PlotAnnotation> notes = [];
        // Wskaźniki dostępne…
        if (measures is { IsAvailable: true })
        {
            // …wartość ustalona…
            notes.Add(PlotAnnotation.AtY(measures.FinalValue, $"{Ui.StepMeasureFinalShort} = {Fmt(measures.FinalValue)}"));
            // …czas ustalania…
            if (measures.SettlingTime is { } settling && settling > 0)
            {
                // …opis…
                notes.Add(PlotAnnotation.AtX(settling, $"{Ui.StepMeasureSettlingShort} = {Fmt(settling)} {Ui.StepUnitSeconds}"));
            }

            // …przeregulowanie…
            if (measures.OvershootPercent > 0.05)
            {
                // …opis.
                notes.Add(PlotAnnotation.AtX(measures.PeakTime, $"{Fmt(measures.OvershootPercent)} %"));
            }
        }

        // Wykres.
        Add(new LineChartView
        {
            XLabel = Ui.StepResponseTimeAxis,
            YLabel = Ui.StepResponseOutputAxis,
            AccessibleName = title,
            Series = [new PlotSeries(title, response.Times, response.Values)],
            Annotations = notes,
        });
        // Impuls Diraca…
        if (response.DiracWeight != 0)
        {
            // …uwaga.
            Add(new WrapLabel(string.Format(CultureInfo.CurrentCulture, Ui.ImpulseDiracNote, Fmt(response.DiracWeight))) { Tag = "muted" });
        }

        // Rozbieżna…
        if (response.Diverged)
        {
            // …uwaga.
            Add(new WrapLabel(Ui.StepResponseDiverged) { Tag = "muted" });
        }

        // Wskaźniki…
        if (measures is { IsAvailable: true })
        {
            // …wartość ustalona…
            Add(new WrapLabel($"{Ui.StepMeasureFinal}: {Fmt(measures.FinalValue)}"));
            // …przeregulowanie…
            Add(new WrapLabel($"{Ui.StepMeasureOvershoot}: {Fmt(measures.OvershootPercent)} %"));
            // …czas szczytu…
            Add(new WrapLabel($"{Ui.StepMeasurePeak}: {Fmt(measures.PeakTime)} {Ui.StepUnitSeconds}"));
            // …czas narastania…
            Add(new WrapLabel($"{Ui.StepMeasureRise}: {(measures.RiseTime is { } rise ? Fmt(rise) + " " + Ui.StepUnitSeconds : "—")}"));
            // …czas ustalania.
            Add(new WrapLabel($"{Ui.StepMeasureSettling}: {(measures.SettlingTime is { } settle ? Fmt(settle) + " " + Ui.StepUnitSeconds : "—")}"));
        }
        // Brak wskaźników…
        else if (measures?.Message is string unavailable)
        {
            // …komunikat.
            Add(new WrapLabel(unavailable) { Tag = "muted" });
        }
    }

    /// <summary>The chart of the exact step response and the simulated one, or null when there is none (see <see cref="ComparisonMessage"/>).</summary>
    // Wykres porównania.
    public LineChartView? ComparisonChart => Descendants(_results).OfType<LineChartView>().FirstOrDefault(chart => chart.AccessibleName == Ui.ComparisonTitle);

    /// <summary>The Polish line saying why the two responses are not compared (or the largest difference when they are), or null before the numbers are shown.</summary>
    // Komunikat porównania.
    public string? ComparisonMessage { get; private set; }

    /// <summary>The Bode plot of the result with the values put in, or null when there is none.</summary>
    // Wykres Bodego.
    public BodeView? Bode => Descendants(_results).OfType<BodeView>().FirstOrDefault();

    // The magnitude and the phase of G(jω) on a logarithmic grid, one under the other, with a common cursor.
    private void AddBode(RationalFunction transfer)
    {
        // Odpowiedź częstotliwościowa.
        FrequencyResponse response = FrequencyResponse.Of(transfer);
        // Nagłówek.
        Add(new WrapLabel(Ui.BodeTitle) { Tag = "strong" });
        // Komunikat…
        if (response.Message is string message)
        {
            // …tekst…
            Add(new WrapLabel(message) { Tag = "muted" });
            // …koniec.
            return;
        }

        // Wykres.
        Add(new BodeView { Response = response });
    }

    // The exact y(t) from the inverse Laplace transform and the simulation on one chart, with the largest difference below it.
    private void AddResponseComparison(RationalFunction transfer)
    {
        // Porównanie.
        ResponseComparison comparison = ResponseComparison.Of(transfer);
        // Nagłówek.
        Add(new WrapLabel(Ui.ComparisonTitle) { Tag = "strong" });
        // Komunikat…
        if (comparison.Message is string message)
        {
            // …zapamiętujemy…
            ComparisonMessage = message;
            // …tekst…
            Add(new WrapLabel(message) { Tag = "muted" });
            // …koniec.
            return;
        }

        // Największa różnica.
        ComparisonMessage = string.Format(CultureInfo.CurrentCulture, Ui.ComparisonMaxDifference, comparison.MaxDifference < 0.0005 ? $"< 0{_separator}001" : Fmt(comparison.MaxDifference), Fmt(comparison.MaxDifferenceTime));
        // Wykres.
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
        // Różnica pod wykresem.
        Add(new WrapLabel(ComparisonMessage));
    }

    // Liczba z dokładnością 0,001.
    private static string Fmt(double value) => PlotTicks.Label(Math.Round(value, 3), 0.001);

    // Dodaje kontrolkę do wyników.
    private void Add(Control control) => _results.Controls.Add(control);

    // Buttons that act as a radio group; the chosen one is highlighted (Tag "selected").
    private static FlowLayoutPanel ToggleGroup(string label, params (string Text, bool Selected, bool Enabled, Action Choose)[] choices)
    {
        // Grupa.
        var group = new FlowLayoutPanel { WrapContents = true, AccessibleName = label, AccessibleRole = AccessibleRole.Grouping };
        // Dla każdego wyboru…
        foreach ((string text, bool selected, bool enabled, Action choose) in choices)
        {
            // …przycisk…
            var button = new Button { Text = text, AccessibleName = text, AutoSize = true, Enabled = enabled, Tag = selected ? "selected" : null };
            // …klik: wybór…
            button.Click += (_, _) => choose();
            // …dodajemy.
            group.Controls.Add(button);
        }

        // Grupa.
        return group;
    }

    // Układa na nowo.
    private void Rearrange()
    {
        // Jest rodzic…
        if (Parent is not null)
        {
            // The column above lays out the section again with its new height.
            Parent.PerformLayout();
            // …kolumna…
            if (Parent is StackPanel stack && stack.Width > 0)
            {
                // …układamy.
                stack.Arrange(stack.Width);
            }
        }
    }

    // Wszystkie kontrolki potomne (bez wnętrza kart).
    private static IEnumerable<Control> Descendants(Control root)
    {
        // Dla każdego dziecka…
        foreach (Control child in root.Controls)
        {
            // …zwracamy…
            yield return child;
            // …nie karta…
            if (child is not ResultCard)
            {
                // …dla każdego potomka…
                foreach (Control nested in Descendants(child))
                {
                    // …zwracamy.
                    yield return nested;
                }
            }
        }
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przestajemy słuchać…
            _editor.Changed -= OnEditorChanged;
            // …dla każdego wiersza…
            foreach (ValueRow row in _rows)
            {
                // …zwalniamy.
                row.Dispose();
            }
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    /// <summary>One value of the tab: its name, the field, the status and, for a plain number, a slider.</summary>
    // Wiersz wartości parametru (pole, suwak, stan); realizuje IDisposable.
    public sealed class ValueRow : IDisposable
    {
        // Część liczbowa.
        private readonly NumericSection _owner;
        // Zakresy.
        private readonly Dictionary<string, ParameterRange> _ranges;
        // Zegar opóźnienia.
        private readonly System.Windows.Forms.Timer _debounce = new();
        // Stan.
        private readonly Label _status;
        // Czy trwa aktualizacja.
        private bool _updating;
        // Czekająca wartość.
        private string _pending = "";

        // Konstruktor.
        internal ValueRow(NumericSection owner, ValueEntry entry, Dictionary<string, ParameterRange> ranges)
        {
            // Właściciel.
            _owner = owner;
            // Zakresy.
            _ranges = ranges;
            // Wartość.
            Entry = entry;
            // Nazwa.
            Name = entry.Name;
            // Panel.
            Panel = new FlowLayoutPanel { WrapContents = true, AutoSize = true, AccessibleName = string.Format(Ui.NumericValueName, entry.Name), AccessibleRole = AccessibleRole.Grouping };
            // Etykieta.
            Panel.Controls.Add(new Label { Text = string.Format(Ui.NumericValueName, entry.Name), AutoSize = true, AccessibleName = string.Format(Ui.NumericValueName, entry.Name), Margin = new Padding(0, 6, 4, 0) });
            // Pole.
            Field = new TextBox { Text = entry.Text, Width = 140, AccessibleName = entry.Name, PlaceholderText = Ui.NumericValueHint };
            // Enter…
            Field.KeyDown += (_, e) =>
            {
                // …gdy to Enter…
                if (e.KeyCode == Keys.Enter)
                {
                    // …bez znaku…
                    e.SuppressKeyPress = true;
                    // …zatwierdzamy.
                    Commit();
                }
            };
            // Wyjście z pola zatwierdza.
            Field.Leave += (_, _) => Commit();
            // Dodajemy pole.
            Panel.Controls.Add(Field);
            // Stan.
            _status = new Label { AutoSize = true, Margin = new Padding(4, 6, 0, 0), AccessibleRole = AccessibleRole.StaticText };
            // Dodajemy stan.
            Panel.Controls.Add(_status);
            // Po opóźnieniu…
            _debounce.Tick += (_, _) =>
            {
                // …stop…
                _debounce.Stop();
                // …stosujemy.
                Apply(_pending);
            };
            // Aktualizacja.
            Update(entry);
        }

        /// <summary>The name of the value (a block name or a symbol).</summary>
        // Nazwa.
        public string Name { get; }

        /// <summary>The state of the value as the panel computed it last.</summary>
        // Wartość.
        public ValueEntry Entry { get; private set; }

        /// <summary>The row.</summary>
        // Panel.
        public FlowLayoutPanel Panel { get; }

        /// <summary>The field with the text of the value.</summary>
        // Pole.
        public TextBox Field { get; }

        /// <summary>The slider of a plain number, or null.</summary>
        // Suwak.
        public TrackBar? Slider { get; private set; }

        /// <summary>The status: "ustawiona", "zostaje symbolem" or the error.</summary>
        // Tekst stanu.
        public string StatusText => _status.Text;

        /// <summary>The range of the slider, or null.</summary>
        // Zakres suwaka.
        public ParameterRange? Range { get; private set; }

        /// <summary>Moves the slider to <paramref name="index"/> (0 is the minimum of the range), as the mouse would.</summary>
        // Ustawia suwak (do testów).
        public void Slide(int index)
        {
            // Brak suwaka…
            if (Slider is null || Range is null)
            {
                // …koniec.
                return;
            }

            // Wartość w granicach.
            Slider.Value = Math.Clamp(index, Slider.Minimum, Slider.Maximum);
            // Jak przesunięcie.
            OnScroll();
        }

        /// <summary>Takes the new state of the value without touching a field that is being typed in or a slider that is being moved.</summary>
        // Aktualizuje wiersz.
        internal void Update(ValueEntry entry)
        {
            // Początek aktualizacji.
            _updating = true;
            // Próbujemy…
            try
            {
                // …wartość…
                Entry = entry;
                // …pole bez fokusu…
                if (!Field.Focused)
                {
                    // …tekst…
                    Field.Text = entry.Text;
                }

                // …stan…
                _status.Text = entry.Error ?? (entry.HasValue ? Ui.NumericValueOk : Ui.NumericValueStaysSymbol);
                // …kolor stanu…
                _status.Tag = entry.Error is null ? "muted" : "problem";
                // …suwak.
                UpdateSlider(entry);
            }
            // Zawsze…
            finally
            {
                // …koniec aktualizacji.
                _updating = false;
            }
        }

        // Zwalnianie.
        public void Dispose()
        {
            // Zegar.
            _debounce.Dispose();
            // Panel.
            Panel.Dispose();
        }

        // A slider for every value that is a plain number; the range is kept while the value stays inside it.
        private void UpdateSlider(ValueEntry entry)
        {
            // Nie liczba…
            if (!entry.HasValue || !TryConstant(entry.Text, out double value))
            {
                // …bez suwaka…
                RemoveSlider();
                // …koniec.
                return;
            }

            // Brak zakresu albo wartość poza nim…
            if (!_ranges.TryGetValue(entry.Name, out ParameterRange? range) || !range.Contains(value))
            {
                // …nowy zakres…
                range = ParameterRange.For(value);
                // …zapamiętujemy.
                _ranges[entry.Name] = range;
            }

            // Liczba kroków.
            int count = (int)Math.Round((range.Max - range.Min) / range.Step);
            // Indeks wartości.
            int index = Math.Clamp((int)Math.Round((value - range.Min) / range.Step), 0, count);
            // Brak suwaka…
            if (Slider is null)
            {
                // …nowy…
                Slider = new TrackBar { AutoSize = false, Width = 160, Height = 28, TickStyle = TickStyle.None, AccessibleName = string.Format(Ui.NumericValueSliderName, entry.Name) };
                // …przesunięcie…
                Slider.Scroll += (_, _) => OnScroll();
                // …dodajemy…
                Panel.Controls.Add(Slider);
                // …za polem.
                Panel.Controls.SetChildIndex(Slider, 2);
            }

            // Inny zakres…
            if (Range != range || Slider.Maximum != count)
            {
                // …od zera…
                Slider.Minimum = 0;
                // …do liczby kroków…
                Slider.Maximum = count;
                // …zapamiętujemy.
                Range = range;
            }

            // Inna wartość i suwak nie trzymany…
            if (Slider.Value != index && !Slider.Capture)
            {
                // …ustawiamy.
                Slider.Value = index;
            }
        }

        // Usuwa suwak.
        private void RemoveSlider()
        {
            // Brak…
            if (Slider is null)
            {
                // …koniec.
                return;
            }

            // Usuwamy z panelu.
            Panel.Controls.Remove(Slider);
            // Zwalniamy.
            Slider.Dispose();
            // Zapominamy.
            Slider = null;
            // Bez zakresu.
            Range = null;
        }

        // Przesunięcie suwaka.
        private void OnScroll()
        {
            // Aktualizacja albo brak suwaka…
            if (_updating || Slider is null || Range is null)
            {
                // …nic.
                return;
            }

            // Wartość z suwaka.
            _pending = Range.Text(Range.Min + (Slider.Value * Range.Step));
            // Tekst w polu.
            Field.Text = _pending;
            // Bez opóźnienia…
            if (_owner.DebounceMilliseconds <= 0)
            {
                // …od razu…
                Apply(_pending);
                // …koniec.
                return;
            }

            // Zatrzymujemy zegar.
            _debounce.Stop();
            // Opóźnienie.
            _debounce.Interval = _owner.DebounceMilliseconds;
            // Start.
            _debounce.Start();
        }

        // Zatwierdza pole.
        private void Commit()
        {
            // Zmiana poza aktualizacją…
            if (!_updating && Field.Text != Entry.Text)
            {
                // …stosujemy.
                Apply(Field.Text);
            }
        }

        // Stosuje wartość.
        private void Apply(string text) => _owner.SetValue(Name, text);

        // Czy tekst to stała liczba.
        private static bool TryConstant(string text, out double value)
        {
            // Domyślnie zero.
            value = 0;
            // Próbujemy…
            try
            {
                // …parsujemy…
                RationalFunction function = BlockValues.Parse(text);
                // …nie stała…
                if (!function.Numerator.IsConstant || !function.Denominator.IsConstant)
                {
                    // …fałsz.
                    return false;
                }

                // Licznik.
                BigRational top = function.Numerator.IsZero ? BigRational.Zero : function.Numerator.Terms[0].Coefficient;
                // Mianownik.
                BigRational bottom = function.Denominator.Terms[0].Coefficient;
                // Wartość przybliżona.
                value = (top / bottom).ToDouble();
                // Skończona.
                return double.IsFinite(value);
            }
            // Zły zapis albo dzielenie przez zero…
            catch (Exception exception) when (exception is FormatException or DivideByZeroException)
            {
                // …fałsz.
                return false;
            }
        }
    }
}
