using BlokLab.Engine.Frequency;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Controls;

namespace BlokLab.WinForms.Plots;

/// <summary>
/// A Bode plot: the magnitude in dB above the phase in degrees, both against <c>ω</c> on a logarithmic axis. The cursor of one plot
/// is followed by the other, so the student reads the magnitude and the phase at the same frequency.
/// </summary>
public sealed class BodeView : StackPanel
{
    private FrequencyResponse? _response;
    private StabilityMargins? _margins;

    /// <summary>A plot without data.</summary>
    public BodeView()
    {
        Gap = 4;
        AccessibleName = Ui.BodeTitle;
        AccessibleRole = AccessibleRole.Pane;
        MagnitudeChart = Create(Ui.BodeMagnitudeAxis, Ui.BodeMagnitudeName);
        PhaseChart = Create(Ui.BodePhaseAxis, Ui.BodePhaseName);
        Controls.Add(MagnitudeChart);
        Controls.Add(PhaseChart);
        MagnitudeChart.CursorMoved += (_, _) => PhaseChart.SetCursor(MagnitudeChart.CursorX);
        PhaseChart.CursorMoved += (_, _) => MagnitudeChart.SetCursor(PhaseChart.CursorX);
    }

    /// <summary>The plot of the magnitude in dB.</summary>
    public LineChartView MagnitudeChart { get; }

    /// <summary>The plot of the phase in degrees.</summary>
    public LineChartView PhaseChart { get; }

    /// <summary>The frequency response shown (null shows nothing).</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public FrequencyResponse? Response
    {
        get => _response;
        set
        {
            _response = value;
            MagnitudeChart.Series = value is null ? [] : [new PlotSeries(Ui.BodeMagnitudeName, value.Frequencies, value.MagnitudeDb)];
            PhaseChart.Series = value is null ? [] : [new PlotSeries(Ui.BodePhaseName, value.Frequencies, value.PhaseDegrees)];
        }
    }

    /// <summary>
    /// The margins of the open loop shown on the plots (null shows none): the 0 dB line and the gain crossover ωc on the magnitude plot,
    /// the −180° line and the phase crossover ωπ on the phase plot.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public StabilityMargins? Margins
    {
        get => _margins;
        set
        {
            _margins = value;
            MagnitudeChart.Annotations = value is null ? [] : [PlotAnnotation.AtY(0, Ui.BodeZeroDb), .. value.GainCrossovers.Select(c => PlotAnnotation.AtX(c.Frequency, string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.BodeGainCrossover, Fmt(c.Frequency))))];
            PhaseChart.Annotations = value is null ? [] : [PlotAnnotation.AtY(-180, Ui.BodeMinus180), .. value.PhaseCrossovers.Select(c => PlotAnnotation.AtX(c.Frequency, string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.BodePhaseCrossover, Fmt(c.Frequency))))];
        }
    }

    private static string Fmt(double value) => PlotTicks.Label(Math.Round(value, 3), 0.001);

    private static LineChartView Create(string yLabel, string name) => new()
    {
        LogarithmicX = true,
        XLabel = Ui.BodeFrequencyAxis,
        YLabel = yLabel,
        AccessibleName = name,
    };
}
