// Biblioteki: formatowanie, funkcje czasu, obliczenia przybliżone, kontrolki, wykresy i motywy.
using System.Globalization;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Plots;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>
/// The plot of the response under the solution (ELE-019): a field for every parameter of the exact result (R, C, u0…), the
/// curve y(t) for the typed values, redrawn after every change, and a message in Polish when a value is wrong. Inherits the
/// vertical layout of <see cref="StackPanel"/>.
/// </summary>
// Panel wykresu odpowiedzi z polami parametrów (dziedziczy po StackPanel).
public sealed class ResponsePlotPanel : StackPanel
{
    // Odpowiedź dokładna.
    private readonly TimeExpr _response;

    // Nazwa odpowiedzi na osi (np. u_C(t)).
    private readonly string _name;

    // Pola parametrów.
    private readonly List<(string Name, TextBox Box)> _fields = [];

    // Opis błędu.
    private readonly WrapLabel _error = new(string.Empty) { Tag = "problem", AccessibleName = Ui.ElectricalPlotErrorName, AccessibleRole = AccessibleRole.Alert };

    /// <summary>The panel for the exact response and its name; every parameter starts at 1.</summary>
    // Konstruktor: odpowiedź i jej nazwa.
    public ResponsePlotPanel(TimeExpr response, string name)
    {
        // Odpowiedź musi być podana.
        ArgumentNullException.ThrowIfNull(response);
        // Odpowiedź.
        _response = response;
        // Nazwa.
        _name = name;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.ElectricalPlotTitle;
        // Tytuł.
        Controls.Add(new WrapLabel(Ui.ElectricalPlotTitle) { Tag = "strong", AccessibleName = Ui.ElectricalPlotTitle, Font = new Font(Theme.UiFontFamily, 11F, FontStyle.Bold) });
        // Parametry odpowiedzi.
        IReadOnlyList<string> parameters = ResponsePlot.Parameters(response);
        // Podpowiedź.
        string hint = parameters.Count == 0 ? Ui.ElectricalPlotNoParameters : Ui.ElectricalPlotHint;
        // Podpowiedź pod tytułem.
        Controls.Add(new WrapLabel(hint) { Tag = "muted", AccessibleName = hint });
        // Pasek pól.
        FlowLayoutPanel row = new() { AutoSize = true, WrapContents = true, AccessibleName = Ui.ElectricalPlotHint };
        // Każdy parametr: podpis i pole.
        foreach (string parameter in parameters)
        {
            // Podpis.
            row.Controls.Add(new Label { Text = parameter + " =", AccessibleName = parameter, AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            // Pole z wartością 1.
            TextBox box = new() { Text = "1", Width = 72, AccessibleName = string.Format(CultureInfo.CurrentCulture, Ui.ElectricalPlotFieldFormat, parameter), Margin = new Padding(0, 2, 16, 2) };
            // Zmiana odświeża wykres.
            box.TextChanged += (_, _) => Redraw();
            // Pole.
            row.Controls.Add(box);
            // Zapamiętujemy.
            _fields.Add((parameter, box));
        }

        // Pasek pól.
        Controls.Add(row);
        // Błąd.
        Controls.Add(_error);
        // Wykres.
        Chart = new LineChartView { XLabel = Ui.ElectricalPlotTime, YLabel = name, Height = 240, AccessibleName = Ui.ElectricalPlotTitle };
        // Wykres.
        Controls.Add(Chart);
        // Pierwszy rysunek.
        Redraw();
    }

    /// <summary>The fields of the parameters.</summary>
    // Pola parametrów.
    public IReadOnlyList<(string Name, TextBox Box)> Fields => _fields;

    /// <summary>The chart.</summary>
    // Wykres.
    public LineChartView Chart { get; }

    /// <summary>The message about a wrong value (empty when every value is right).</summary>
    // Komunikat o złej wartości.
    public string Error => _error.Text;

    /// <summary>The samples of the curve now drawn (empty when a value is wrong).</summary>
    // Próbki rysowanej krzywej.
    public IReadOnlyList<(double Time, double Value)> Samples { get; private set; } = [];

    // Odczyt pól i nowy wykres.
    private void Redraw()
    {
        // Wartości parametrów.
        Dictionary<string, double> values = new(StringComparer.Ordinal);
        // Każde pole.
        foreach ((string name, TextBox box) in _fields)
        {
            // Zła wartość: komunikat i bez wykresu.
            if (!ResponsePlot.TryValue(name, box.Text, out double value, out string? error))
            {
                // Komunikat.
                _error.Text = error;
                // Bez próbek.
                Samples = [];
                // Pusty wykres.
                Chart.Series = [];
                // Koniec.
                return;
            }

            // Wartość.
            values[name] = value;
        }

        // Bez błędu.
        _error.Text = string.Empty;
        // Próbki.
        Samples = ResponsePlot.Sample(_response, values);
        // Krzywa.
        Chart.Series = [new PlotSeries(_name, [.. Samples.Select(sample => sample.Time)], [.. Samples.Select(sample => sample.Value)])];
    }
}
