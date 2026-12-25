using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The plot of the response under the solution (ELE-019).</summary>
public class ResponsePlotPanelTests
{
    private static IEnumerable<Control> All(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control nested in All(child))
            {
                yield return nested;
            }
        }
    }

    private static double Expected(double t) => 1 - Math.Exp(-t) - (t * Math.Exp(-t));

    [Fact]
    public void Task2_ShowsThePlot_ThatAgreesWithTheExactCurve()
    {
        using ElectricalForm form = new(Theme.Light);
        form.LoadExample(Ui.ElectricalExample2Task);
        Assert.True(form.Solve());

        ResponsePlotPanel plot = All(form).OfType<ResponsePlotPanel>().Single();

        Assert.Equal(["C", "R", "u0"], plot.Fields.Select(field => field.Name));
        Assert.Equal(string.Empty, plot.Error);
        Assert.Single(plot.Chart.Series);
        Assert.All(plot.Samples.Where((_, index) => index % 40 == 0), sample => Assert.Equal(Expected(sample.Time), sample.Value, 9));
    }

    [Fact]
    public void ChangingAField_RedrawsThePlot()
    {
        using ResponsePlotPanel plot = ElectricalForm.ResponsePlotOf(Ui.ElectricalExample2Task)!;
        double before = plot.Samples[^1].Value;

        plot.Fields.Single(field => field.Name == "u0").Box.Text = "2";

        Assert.Equal(2 * before, plot.Samples[^1].Value, 9);
    }

    [Fact]
    public void AWrongValue_GivesAMessage_AndNoCurve()
    {
        using ResponsePlotPanel plot = ElectricalForm.ResponsePlotOf(Ui.ElectricalExample2Task)!;

        plot.Fields.Single(field => field.Name == "R").Box.Text = "x+";

        Assert.StartsWith("Wpisz liczbę jako wartość R", plot.Error, StringComparison.Ordinal);
        Assert.Empty(plot.Chart.Series);
        Assert.Empty(plot.Samples);
    }

    [Fact]
    public void ATaskWithoutTheResponse_HasNoPlot()
    {
        Assert.Null(ElectricalForm.ResponsePlotOf(Ui.ElectricalExample5Task));
        Assert.NotNull(ElectricalForm.ResponsePlotOf(Ui.ElectricalExample4Task));
    }
}
