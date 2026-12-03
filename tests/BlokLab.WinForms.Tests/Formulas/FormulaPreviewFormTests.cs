using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

public class FormulaPreviewFormTests
{
    [Fact]
    public void PreviewWindow_ShowsEverySampleBlockAndInline()
    {
        using var form = new FormulaPreviewForm();

        MathView[] views = [.. Descendants(form).OfType<MathView>()];
        Assert.Equal(2 * FormulaPreviewForm.Samples.Count, views.Length);
        Assert.All(views, v => Assert.NotNull(v.Box));
        Assert.Equal(Ui.FormulaPreviewTitle, form.Text);
    }

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));
}
