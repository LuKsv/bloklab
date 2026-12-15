using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>The new look of a step card (UX-024): a number in a circle, the rule as a pill, rows of formulas in order.</summary>
public class StepCardLookTests
{
    private static StepCard CardWith(int formulas, string title = "Połączenie szeregowe")
    {
        MathNode[] nodes = [.. Enumerable.Range(1, formulas).Select(i => (MathNode)new MathNode.Text($"formuła {i}"))];
        var step = new SolutionStep(3, title, "series", new RichTextBuilder().AddText("Opis kroku.").Build(), nodes);
        return new StepCard(step, _ => true, SumStyle.Signs);
    }

    [Fact]
    public void TheCard_StartsWithTheHead_ShowingTheNumberAndTheRuleName()
    {
        using StepCard card = CardWith(1);

        Assert.Same(card.Header, card.Controls[0]);
        Assert.Equal(3, card.Header.Number);
        Assert.Equal("Połączenie szeregowe", card.Header.RuleName);
        Assert.Equal(string.Format(Ui.SolutionStepCardTitle, 3, "Połączenie szeregowe"), card.Header.Text);
        Assert.Equal(card.Header.Text, card.AccessibleName);
    }

    [Fact]
    public void TheFormulaRows_KeepTheirOrder_EachUnderItsCaption()
    {
        using StepCard card = CardWith(3);

        Control[] tail = [.. card.Controls.Cast<Control>().Skip(2)];
        Assert.IsType<WrapLabel>(tail[0]);
        Assert.IsType<BlokLab.WinForms.Formulas.MathView>(tail[1]);
        Assert.IsType<WrapLabel>(tail[2]);
        Assert.IsType<BlokLab.WinForms.Formulas.MathView>(tail[3]);
        Assert.Equal([Ui.StepFormulaGeneral, Ui.StepFormulaHere, Ui.StepFormulaHere], card.FormulaCaptions.Select(c => c.Text));
        Assert.Equal(
            ["formuła 1", "formuła 2", "formuła 3"],
            card.Controls.OfType<BlokLab.WinForms.Formulas.MathView>().Select(v => TextFormatter.Format(v.Node!)));
    }

    [Fact]
    public void ACardWithoutFormulas_HasNoCaptions()
    {
        using StepCard card = CardWith(0);
        Assert.Empty(card.FormulaCaptions);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheHead_PaintsTheCircleInTheAccentColour(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using var header = new StepHeader(7, "Sprzężenie zwrotne") { Size = new Size(320, 30) };
        header.ApplyTheme(palette);
        using var bitmap = new Bitmap(320, 30);
        header.DrawToBitmap(bitmap, new Rectangle(0, 0, 320, 30));

        Assert.Equal(palette.Accent.ToArgb(), bitmap.GetPixel(4, 15).ToArgb() | unchecked((int)0xFF000000));
    }
}
