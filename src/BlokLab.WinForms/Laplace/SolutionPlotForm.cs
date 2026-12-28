// Atrybuty projektanta.
using System.ComponentModel;
// Formaty liczb.
using System.Globalization;
// Wyrazy w czasie i równania.
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
// Dane wykresu i symulacja.
using BlokLab.Engine.Numeric;
// Wykresy.
using BlokLab.WinForms.Plots;
// Motywy.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The window „Wykres rozwiązania” (F4, LDZ-011): x(t) exactly (a line) and from the simulation (points), the time range
/// from the slowest pole, the cursor with a readout, and the values x(0⁺) and x(∞) marked.
/// </summary>
// Okno wykresu (klasa częściowa: kontrolki w SolutionPlotForm.Designer.cs).
public sealed partial class SolutionPlotForm : Form
{
    /// <summary>Builds the plot of <paramref name="solution"/> of <paramref name="ode"/> with the conditions.</summary>
    // Konstruktor.
    public SolutionPlotForm(ThemePalette palette, LinearOde ode, IReadOnlyList<Algebra.RationalFunction> conditions, OdeSolution solution)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 10F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Nazwa wyniku: x(t).
        string name = $"{ode.Unknown}(t)";
        // Podpisy osi.
        (chart.XLabel, chart.YLabel) = (Ui.SolutionPlotTime, name);
        // Zakres czasu.
        End = OdePlot.EndTime(solution) ?? 10;
        // Krzywa dokładna (z częściami opóźnionymi).
        IReadOnlyList<(double Time, double Value)> curve = OdePlot.Curve(solution, End) ?? [];
        // Punkty symulacji.
        Simulated = OdeRk45.Simulate(ode, conditions, End, OdePlot.SimulationPoints) ?? [];
        // Serie: linia i punkty.
        var series = new List<PlotSeries> { new(Ui.SolutionPlotExact, [.. curve.Select(p => p.Time)], [.. curve.Select(p => p.Value)]) };
        // Jest symulacja…
        if (Simulated.Count > 0)
        {
            // …jako punkty.
            series.Add(new PlotSeries(Ui.SolutionPlotSimulated, [.. Simulated.Select(p => p.Time)], [.. Simulated.Select(p => p.Value)], Dots: true));
        }

        // Serie na wykresie.
        chart.Series = series;
        // Zaznaczone wartości.
        var notes = new List<PlotAnnotation>();
        // Wartość początkowa…
        if (OdePlot.Initial(solution.Result) is { } initial)
        {
            // …linia z podpisem.
            notes.Add(PlotAnnotation.AtY(initial, string.Format(CultureInfo.CurrentCulture, Ui.SolutionPlotInitialFormat, ode.Unknown, initial)));
        }

        // Wartość końcowa…
        if (OdePlot.Final(solution) is { } final)
        {
            // …linia z podpisem.
            notes.Add(PlotAnnotation.AtY(final, string.Format(CultureInfo.CurrentCulture, Ui.SolutionPlotFinalFormat, ode.Unknown, final)));
        }

        // Zaznaczenia.
        chart.Annotations = notes;
        // Legenda.
        chart.ShowLegend = true;
        // Kolory.
        Theme.Apply(this, palette);
    }

    /// <summary>Builds the plot of the unknowns of a system on one chart (LDZ-014), one line each.</summary>
    // Konstruktor dla układu równań: kilka krzywych na jednym wykresie.
    public SolutionPlotForm(ThemePalette palette, IReadOnlyList<(string Unknown, TimeExpr Original)> originals)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Oryginały nie mogą być null.
        ArgumentNullException.ThrowIfNull(originals);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 10F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Podpisy osi.
        (chart.XLabel, chart.YLabel) = (Ui.SolutionPlotTime, string.Join(", ", originals.Select(o => o.Unknown + "(t)")));
        // Zakres czasu: najdłuższy z niewiadomych.
        End = originals.Count == 0 ? 10 : originals.Max(o => ResponsePlot.EndTime(o.Original, new Dictionary<string, double>()));
        // Bez symulacji.
        Simulated = [];
        // Seria każdej niewiadomej.
        chart.Series = [.. originals.Select(o => (o.Unknown, Points: TimeSamples.Sample(o.Original, End, OdePlot.CurvePoints)))
            .Select(o => new PlotSeries(o.Unknown + "(t)", [.. o.Points.Select(p => p.Time)], [.. o.Points.Select(p => p.Value)]))];
        // Legenda.
        chart.ShowLegend = true;
        // Kolory.
        Theme.Apply(this, palette);
    }

    /// <summary>The end of the time axis.</summary>
    // Atrybut: projektant tego nie pokazuje (koniec osi).
    [Browsable(false)]
    public double End { get; }

    /// <summary>The points of the simulation (empty with parameters).</summary>
    // Atrybut: projektant tego nie pokazuje (punkty symulacji).
    [Browsable(false)]
    public IReadOnlyList<(double Time, double Value)> Simulated { get; }

    /// <summary>The chart.</summary>
    // Atrybut: projektant tego nie pokazuje (wykres).
    [Browsable(false)]
    public LineChartView Chart => chart;

    /// <summary>The readout under the chart.</summary>
    // Atrybut: projektant tego nie pokazuje (odczyt).
    [Browsable(false)]
    public string Readout => readoutLabel.Text;

    // Ruch kursora: odczyt wartości.
    private void chart_CursorMoved(object? sender, EventArgs e) =>
        // Odczyt albo podpowiedź.
        readoutLabel.Text = chart.CursorX is null ? Ui.SolutionPlotHint : chart.Readout;

    // Przycisk „Zamknij”.
    private void closeButton_Click(object? sender, EventArgs e) => Close();
}
