// Przestrzenie nazw: częstotliwość, numeryka, kontrolki.
using BlokLab.Engine.Frequency;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Controls;

// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>
/// A Bode plot: the magnitude in dB above the phase in degrees, both against <c>ω</c> on a logarithmic axis. The cursor of one plot
/// is followed by the other, so the student reads the magnitude and the phase at the same frequency.
/// </summary>
// Wykres Bodego: amplituda i faza; dziedziczy po StackPanel.
public sealed class BodeView : StackPanel
{
    // Odpowiedź częstotliwościowa.
    private FrequencyResponse? _response;
    // Zapasy stabilności.
    private StabilityMargins? _margins;

    /// <summary>A plot without data.</summary>
    // Konstruktor.
    public BodeView()
    {
        // Odstęp.
        Gap = 4;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.BodeTitle;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Wykres amplitudy.
        MagnitudeChart = Create(Ui.BodeMagnitudeAxis, Ui.BodeMagnitudeName);
        // Wykres fazy.
        PhaseChart = Create(Ui.BodePhaseAxis, Ui.BodePhaseName);
        // Dodajemy amplitudę.
        Controls.Add(MagnitudeChart);
        // Dodajemy fazę.
        Controls.Add(PhaseChart);
        // Kursor amplitudy przesuwa kursor fazy.
        MagnitudeChart.CursorMoved += (_, _) => PhaseChart.SetCursor(MagnitudeChart.CursorX);
        // Kursor fazy przesuwa kursor amplitudy.
        PhaseChart.CursorMoved += (_, _) => MagnitudeChart.SetCursor(PhaseChart.CursorX);
    }

    /// <summary>The plot of the magnitude in dB.</summary>
    // Wykres amplitudy.
    public LineChartView MagnitudeChart { get; }

    /// <summary>The plot of the phase in degrees.</summary>
    // Wykres fazy.
    public LineChartView PhaseChart { get; }

    /// <summary>The frequency response shown (null shows nothing).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (odpowiedź).
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public FrequencyResponse? Response
    {
        // Odczyt.
        get => _response;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _response = value;
            // …seria amplitudy…
            MagnitudeChart.Series = value is null ? [] : [new PlotSeries(Ui.BodeMagnitudeName, value.Frequencies, value.MagnitudeDb)];
            // …seria fazy.
            PhaseChart.Series = value is null ? [] : [new PlotSeries(Ui.BodePhaseName, value.Frequencies, value.PhaseDegrees)];
        }
    }

    /// <summary>
    /// The margins of the open loop shown on the plots (null shows none): the 0 dB line and the gain crossover ωc on the magnitude plot,
    /// the −180° line and the phase crossover ωπ on the phase plot.
    /// </summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (zapasy).
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public StabilityMargins? Margins
    {
        // Odczyt.
        get => _margins;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _margins = value;
            // …opisy amplitudy…
            MagnitudeChart.Annotations = value is null ? [] : [PlotAnnotation.AtY(0, Ui.BodeZeroDb), .. value.GainCrossovers.Select(c => PlotAnnotation.AtX(c.Frequency, string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.BodeGainCrossover, Fmt(c.Frequency))))];
            // …opisy fazy.
            PhaseChart.Annotations = value is null ? [] : [PlotAnnotation.AtY(-180, Ui.BodeMinus180), .. value.PhaseCrossovers.Select(c => PlotAnnotation.AtX(c.Frequency, string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.BodePhaseCrossover, Fmt(c.Frequency))))];
        }
    }

    // Liczba z dokładnością 0,001.
    private static string Fmt(double value) => PlotTicks.Label(Math.Round(value, 3), 0.001);

    // Tworzy wykres z osią logarytmiczną.
    private static LineChartView Create(string yLabel, string name) => new()
    {
        // Oś x logarytmiczna.
        LogarithmicX = true,
        // Podpis x.
        XLabel = Ui.BodeFrequencyAxis,
        // Podpis y.
        YLabel = yLabel,
        // Nazwa dla czytników ekranu.
        AccessibleName = name,
    };
}
