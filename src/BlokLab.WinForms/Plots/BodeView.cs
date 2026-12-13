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

    private static LineChartView Create(string yLabel, string name) => new()
    {
        LogarithmicX = true,
        XLabel = Ui.BodeFrequencyAxis,
        YLabel = yLabel,
        AccessibleName = name,
    };
}
