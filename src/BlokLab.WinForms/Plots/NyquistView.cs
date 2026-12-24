// Biblioteka liczb zespolonych; potem przestrzenie nazw projektu.
using System.Numerics;
using BlokLab.Engine.Frequency;
using BlokLab.WinForms.Controls;

// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>
/// A Nyquist plot: the curve <c>G(jω)</c> for ω &gt; 0 and its mirror image for ω &lt; 0 on the plane (Re, Im), the point −1 marked, and under it
/// the count of encirclements N, the poles P of the open loop in the right half-plane and Z = N + P. Points farther than
/// <see cref="Window"/> from the origin are not drawn (the curve of an integrator runs off to infinity).
/// </summary>
// Wykres Nyquista z podsumowaniem; dziedziczy po StackPanel.
public sealed class NyquistView : StackPanel
{
    /// <summary>The largest |Re| and |Im| drawn.</summary>
    // Pokazywany zakres.
    public const double Window = 5;

    // Wykres.
    private NyquistPlot? _plot;

    /// <summary>A plot without data.</summary>
    // Konstruktor.
    public NyquistView()
    {
        // Odstęp.
        Gap = 4;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.NyquistTitle;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Wykres.
        Chart = new LineChartView { XLabel = Ui.NyquistRealAxis, YLabel = Ui.NyquistImaginaryAxis, AccessibleName = Ui.NyquistTitle };
        // Podsumowanie.
        Summary = new WrapLabel(string.Empty);
        // Dodajemy wykres.
        Controls.Add(Chart);
        // Dodajemy podsumowanie.
        Controls.Add(Summary);
    }

    /// <summary>The plot of the curve.</summary>
    // Wykres.
    public LineChartView Chart { get; }

    /// <summary>The line with N, P and Z, or the Polish reason why there is no plot.</summary>
    // Podsumowanie.
    public WrapLabel Summary { get; }

    /// <summary>The curve and the count shown (null shows nothing).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (wykres Nyquista).
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public NyquistPlot? Plot
    {
        // Odczyt.
        get => _plot;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _plot = value;
            // …brak albo komunikat…
            if (value is null || value.Message is not null)
            {
                // …bez serii…
                Chart.Series = [];
                // …bez opisów…
                Chart.Annotations = [];
                // …komunikat…
                Summary.Text = value?.Message ?? string.Empty;
                // …koniec.
                return;
            }

            // Punkty w zakresie.
            Complex[] shown = [.. value.Curve.Select(point => Math.Abs(point.Real) <= Window && Math.Abs(point.Imaginary) <= Window ? point : new Complex(double.NaN, double.NaN))];
            // Serie: ω dodatnie i ujemne.
            Chart.Series =
            [
                new PlotSeries(Ui.NyquistPositive, [.. shown.Select(p => p.Real)], [.. shown.Select(p => p.Imaginary)]),
                new PlotSeries(Ui.NyquistNegative, [.. shown.Reverse().Select(p => p.Real)], [.. shown.Reverse().Select(p => -p.Imaginary)]),
            ];
            // Opisy: −1 i oś.
            Chart.Annotations = [PlotAnnotation.AtX(-1, Ui.NyquistMinusOne), PlotAnnotation.AtY(0, "0")];
            // Podsumowanie: przez −1 albo liczba okrążeń.
            Summary.Text = value.PassesThroughMinusOne
                ? Ui.NyquistOnPoint
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.NyquistCount, value.ClockwiseEncirclements, value.OpenLoopRightPoles, value.ClosedLoopRightPoles, value.IsStable ? Ui.NyquistStable : Ui.NyquistUnstable);
        }
    }
}
