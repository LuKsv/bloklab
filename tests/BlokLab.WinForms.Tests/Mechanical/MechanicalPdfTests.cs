using BlokLab.Algebra.Display;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Pdf;
using BlokLab.WinForms.Mechanical;
using BlokLab.WinForms.Printing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Mechanical;

/// <summary>The PDF of a mechanical solution (MEC-012): the drawing of the system first, then the steps as text.</summary>
public sealed class MechanicalPdfTests
{
    private static IReadOnlyList<PdfBlock> BlocksOf(string text)
    {
        MechanicalTask task = MechanicalScript.Parse(text, out _)!;
        return MechanicalPdfExporter.Blocks(task, new BlokLab.Engine.Tasks.MechanicalTaskType().Solve(text).Solutions, Ui.MechanicalPdfTitle);
    }

    [Theory]
    [InlineData(Ui.MechanicalExample1Task)]
    [InlineData(Ui.MechanicalExample2Task)]
    [InlineData(Ui.MechanicalExample6Task)]
    public void ThePdf_HasTheTitle_TheDrawing_AndTheSteps(string text)
    {
        IReadOnlyList<PdfBlock> blocks = BlocksOf(text);

        Assert.Equal(Ui.MechanicalPdfTitle, Assert.IsType<PdfBlock.Heading>(blocks[0]).Text);
        PdfBlock.Drawing drawing = Assert.IsType<PdfBlock.Drawing>(blocks[1]);
        Assert.True(drawing.Width > 0 && drawing.Height > 0);
        Assert.True(blocks.OfType<PdfBlock.Heading>().Count() >= 3);
        Assert.NotEmpty(blocks.OfType<PdfBlock.Formula>());

        byte[]? pdf = MechanicalPdfExporter.Render(MechanicalScript.Parse(text, out _)!, new BlokLab.Engine.Tasks.MechanicalTaskType().Solve(text).Solutions, Ui.MechanicalPdfTitle);
        Assert.NotNull(pdf);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4), StringComparison.Ordinal);
    }

    [Fact]
    public void TheStateSpace_GivesMatricesInThePdf()
    {
        IReadOnlyList<PdfBlock> blocks = BlocksOf(Ui.MechanicalExample1Task);

        Assert.Contains(blocks.OfType<PdfBlock.Formula>(), formula => LatexFormatter.Format(formula.Node).Contains("matrix", StringComparison.Ordinal));
    }

    [Fact]
    public void TheWindow_SavesThePdf_OnlyAfterSolving()
    {
        using MechanicalForm form = new(Theme.Light);
        string path = Path.Combine(Path.GetTempPath(), "bloklab-mech-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Assert.False(form.SaveSolutionPdf(path));
            Assert.Equal(Ui.MechanicalPdfNothing, form.Status);

            Assert.True(form.Solve());
            Assert.True(form.SaveSolutionPdf(path));
            Assert.Equal(Ui.PdfSaved, form.Status);
            Assert.True(new FileInfo(path).Length > 1000);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
