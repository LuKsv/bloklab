using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>
/// A formula of the solution wider than the panel is drawn smaller to fit it (down to 60 % of its size), so the whole panel
/// does not scroll sideways because one formula is a little too long.
/// </summary>
public class LongFormulaTests
{
    private static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => All(child).Prepend(child));

    [Theory]
    [InlineData(SolutionTab.Steps)]
    [InlineData(SolutionTab.Mason)]
    [InlineData(SolutionTab.Equations)]
    public void InTheDefaultPanel_EveryFormulaOfExample07_FitsTheColumn(SolutionTab tab)
    {
        // Y/U = G1G2G3/(1 + G1G2G3 − G1G2H1 + G2G3H2) is about 30 px wider than the column; it used to widen the column and
        // a horizontal scroll bar appeared under the whole panel.
        using var form = new MainForm(() => false) { Size = new Size(1400, 900) };
        form.Show();
        form.OpenExample("07-ogata-zazebione.blok");
        Assert.True(form.Solve());
        form.Solutions.Show(tab);
        Application.DoEvents();

        var scroll = (ScrollableControl)form.SolutionPanel.Content.Parent!;
        Assert.False(scroll.HorizontalScroll.Visible);
        Assert.All(All(form.SolutionPanel.Content).OfType<MathView>(), math =>
            Assert.True(math.Right <= math.Parent!.ClientSize.Width, $"{math.AccessibleName}: {math.Right} > {math.Parent!.ClientSize.Width}"));
        form.Close();
    }

    [Fact]
    public void AFormulaThatMayShrink_TakesTheColumnWidth_WhileOneThatMayNot_KeepsItsOwn()
    {
        MathNode wide = MathNode.EquationOf(new MathNode.Text("G1·G2·G3 + G1·G2·H1 + G2·G3·H2 + G1·G2·G3·H1·H2"), new MathNode.Text("1 + G1·G2·G3 − G1·G2·H1 + G2·G3·H2"));
        using var column = new StackPanel { Padding = Padding.Empty };
        var shrinking = new MathView { Node = wide, Block = true, FitWidth = true };
        var fixedSize = new MathView { Node = wide, Block = true };
        column.Controls.AddRange([shrinking, fixedSize]);
        int natural = shrinking.GetPreferredSize(Size.Empty).Width;
        int width = natural * 8 / 10;

        column.Arrange(width);

        Assert.Equal(width - shrinking.Margin.Left, shrinking.Width);
        Assert.True(shrinking.Height <= fixedSize.Height, $"The smaller formula is {shrinking.Height} px high, the full one {fixedSize.Height} px.");
        Assert.Equal(natural, fixedSize.Width);
    }

    [Fact]
    public void AFormulaTooLongEvenAt60Percent_KeepsItsSize_AndThePanelScrolls()
    {
        MathNode wide = MathNode.EquationOf(new MathNode.Text("G1·G2·G3 + G1·G2·H1 + G2·G3·H2 + G1·G2·G3·H1·H2"), new MathNode.Text("1 + G1·G2·G3 − G1·G2·H1 + G2·G3·H2"));
        using var column = new StackPanel { Padding = Padding.Empty };
        var shrinking = new MathView { Node = wide, Block = true, FitWidth = true };
        column.Controls.Add(shrinking);
        int natural = shrinking.GetPreferredSize(Size.Empty).Width;

        column.Arrange(natural * 4 / 10);

        Assert.Equal(natural, shrinking.Width);
        Assert.True(column.Width > natural * 4 / 10);
    }
}
