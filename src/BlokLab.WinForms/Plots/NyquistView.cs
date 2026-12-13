using System.Numerics;
using BlokLab.Engine.Frequency;
using BlokLab.WinForms.Controls;

namespace BlokLab.WinForms.Plots;

/// <summary>
/// A Nyquist plot: the curve <c>G(jω)</c> for ω &gt; 0 and its mirror image for ω &lt; 0 on the plane (Re, Im), the point −1 marked, and under it
/// the count of encirclements N, the poles P of the open loop in the right half-plane and Z = N + P. Points farther than
/// <see cref="Window"/> from the origin are not drawn (the curve of an integrator runs off to infinity).
/// </summary>
public sealed class NyquistView : StackPanel
{
    /// <summary>The largest |Re| and |Im| drawn.</summary>
    public const double Window = 5;

    private NyquistPlot? _plot;

    /// <summary>A plot without data.</summary>
    public NyquistView()
    {
        Gap = 4;
        AccessibleName = Ui.NyquistTitle;
        AccessibleRole = AccessibleRole.Pane;
        Chart = new LineChartView { XLabel = Ui.NyquistRealAxis, YLabel = Ui.NyquistImaginaryAxis, AccessibleName = Ui.NyquistTitle };
        Summary = new WrapLabel(string.Empty);
        Controls.Add(Chart);
        Controls.Add(Summary);
    }

    /// <summary>The plot of the curve.</summary>
    public LineChartView Chart { get; }

    /// <summary>The line with N, P and Z, or the Polish reason why there is no plot.</summary>
    public WrapLabel Summary { get; }

    /// <summary>The curve and the count shown (null shows nothing).</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public NyquistPlot? Plot
    {
        get => _plot;
        set
        {
            _plot = value;
            if (value is null || value.Message is not null)
            {
                Chart.Series = [];
                Chart.Annotations = [];
                Summary.Text = value?.Message ?? string.Empty;
                return;
            }

            Complex[] shown = [.. value.Curve.Select(point => Math.Abs(point.Real) <= Window && Math.Abs(point.Imaginary) <= Window ? point : new Complex(double.NaN, double.NaN))];
            Chart.Series =
            [
                new PlotSeries(Ui.NyquistPositive, [.. shown.Select(p => p.Real)], [.. shown.Select(p => p.Imaginary)]),
                new PlotSeries(Ui.NyquistNegative, [.. shown.Reverse().Select(p => p.Real)], [.. shown.Reverse().Select(p => -p.Imaginary)]),
            ];
            Chart.Annotations = [PlotAnnotation.AtX(-1, Ui.NyquistMinusOne), PlotAnnotation.AtY(0, "0")];
            Summary.Text = value.PassesThroughMinusOne
                ? Ui.NyquistOnPoint
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.NyquistCount, value.ClockwiseEncirclements, value.OpenLoopRightPoles, value.ClosedLoopRightPoles, value.IsStable ? Ui.NyquistStable : Ui.NyquistUnstable);
        }
    }
}
