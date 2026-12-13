using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Frequency;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Plots;

namespace BlokLab.WinForms.Tests.Plots;

/// <summary>The margins marked on the Bode plot.</summary>
public class BodeMarginsTests
{
    private static BodeView Show(string openLoop)
    {
        var loop = BlockValues.Parse(openLoop);
        return new BodeView { Response = FrequencyResponse.Of(loop), Margins = StabilityMargins.Of(loop) };
    }

    [Fact]
    public void TheMagnitudePlot_MarksZeroDbAndTheGainCrossover()
    {
        using BodeView bode = Show("1/(s*(s+1)*(s+2))");

        Assert.Contains(bode.MagnitudeChart.Annotations, note => !note.Vertical && note.Value == 0 && note.Label == Ui.BodeZeroDb);
        PlotAnnotation crossover = Assert.Single(bode.MagnitudeChart.Annotations, note => note.Vertical);
        Assert.Equal(0.4458, crossover.Value, 3);
        Assert.Equal("ωc = 0,446", crossover.Label);
    }

    [Fact]
    public void ThePhasePlot_MarksMinus180AndThePhaseCrossover()
    {
        using BodeView bode = Show("1/(s*(s+1)*(s+2))");

        Assert.Contains(bode.PhaseChart.Annotations, note => !note.Vertical && note.Value == -180);
        PlotAnnotation crossover = Assert.Single(bode.PhaseChart.Annotations, note => note.Vertical);
        Assert.Equal(Math.Sqrt(2), crossover.Value, 6);
        Assert.Equal("ωπ = 1,414", crossover.Label);
    }

    [Fact]
    public void WithoutACrossover_OnlyTheReferenceLineIsMarked()
    {
        using BodeView bode = Show("1/(s*(s+1))");

        Assert.Single(bode.MagnitudeChart.Annotations, note => note.Vertical);
        Assert.DoesNotContain(bode.PhaseChart.Annotations, note => note.Vertical);
        Assert.Single(bode.PhaseChart.Annotations);
    }

    [Fact]
    public void RemovingTheMargins_RemovesTheMarks()
    {
        using BodeView bode = Show("1/(s*(s+1)*(s+2))");

        bode.Margins = null;

        Assert.Empty(bode.MagnitudeChart.Annotations);
        Assert.Empty(bode.PhaseChart.Annotations);
    }

    [Fact]
    public void TheMarkedPlots_StillHaveAFrameThatContainsTheMarks()
    {
        using BodeView bode = Show("1/(s*(s+1)*(s+2))");

        PlotFrame phase = bode.PhaseChart.Frame!;
        Assert.True(phase.Y.Min <= -180 && phase.Y.Max >= -180);
        Assert.True(phase.X.Min <= Math.Sqrt(2) && phase.X.Max >= Math.Sqrt(2));
    }
}
