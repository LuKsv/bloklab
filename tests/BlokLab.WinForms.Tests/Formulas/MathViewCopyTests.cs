using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

public class MathViewCopyTests
{
    private static readonly MathNode Formula = new MathNode.Fraction(new MathNode.Symbol("G", "1"), MathNode.SumOf(MathNode.Plus(new MathNode.Number(Algebra.BigRational.One)), MathNode.Plus(new MathNode.Symbol("G", "1"))));

    [Fact]
    public void Menu_CopiesTheFormulaAsTextAndLatex()
    {
        List<string> copied = [];
        using var view = new MathView(text => { copied.Add(text); return true; }) { Node = Formula };

        Assert.Equal([Ui.CopyAsText, Ui.CopyAsLatex], view.ContextMenuStrip!.Items.Cast<ToolStripItem>().Select(i => i.Text));
        view.CopyTextItem.PerformClick();
        view.CopyLatexItem.PerformClick();

        Assert.Equal([TextFormatter.Format(Formula), LatexFormatter.Format(Formula)], copied);
    }

    [Fact]
    public void Copy_WithoutAFormula_CopiesNothing()
    {
        List<string> copied = [];
        using var view = new MathView(text => { copied.Add(text); return true; });

        Assert.False(view.CopyAsText());
        Assert.False(view.CopyAsLatex());
        Assert.Empty(copied);
    }

    [Fact]
    public void Copy_ReportsABusyClipboard()
    {
        using var view = new MathView(_ => false) { Node = Formula };

        Assert.False(view.CopyAsText());
    }
}
