using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Pdf;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Printing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The whole solution with drawings and the PDF for tasks 2–5 of the set (ELE-013).</summary>
public class CircuitSolutionPdfTests
{
    public static TheoryData<string> Tasks => [Ui.ElectricalExample2Task, Ui.ElectricalExample3Task, Ui.ElectricalExample4Task, Ui.ElectricalExample5Task];

    private static (ElectricalForm Form, IReadOnlyList<PdfBlock> Blocks) Solved(string text)
    {
        ElectricalForm form = new(Theme.Light);
        form.LoadExample(text);
        Assert.True(form.Solve(), string.Join("\n", form.LastResult!.Errors));
        CircuitTask task = CircuitScript.Parse(form.TaskText(), out _)!;
        return (form, CircuitPdfExporter.Blocks(task, form.LastResult!.Solutions, Ui.ElectricalPdfTitle));
    }

    [Theory]
    [MemberData(nameof(Tasks))]
    public void EveryTask_HasTheCircuitFirst_AndDrawingsOfTheSteps(string text)
    {
        (ElectricalForm form, IReadOnlyList<PdfBlock> blocks) = Solved(text);
        using (form)
        {
            Assert.IsType<PdfBlock.Heading>(blocks[0]);
            Assert.IsType<PdfBlock.Drawing>(blocks[1]);
            Assert.True(blocks.OfType<PdfBlock.Drawing>().Count() >= 2);
            Assert.NotNull(CircuitPdfExporter.Render(CircuitScript.Parse(form.TaskText(), out _)!, form.LastResult!.Solutions, Ui.ElectricalPdfTitle));
        }
    }

    [Fact]
    public void Task5_HasTheMatricesOfTheStateEquations()
    {
        string text = ElectricalForm.WithoutAsk(Ui.ElectricalExample5Task).TrimEnd('\n') + "\npolicz: stan\n";
        CircuitTask task = CircuitScript.Parse(text, out _)!;
        IReadOnlyList<PdfBlock> blocks = CircuitPdfExporter.Blocks(task, new BlokLab.Engine.Tasks.ElectricalCircuitTaskType().Solve(text).Solutions, Ui.ElectricalPdfTitle);

        Assert.Contains(blocks.OfType<PdfBlock.Formula>(), formula => LatexFormatter.Format(formula.Node).Contains("matrix", StringComparison.Ordinal));
        Assert.Contains(blocks.OfType<PdfBlock.Heading>(), heading => heading.Text.Contains("Równania stanu", StringComparison.Ordinal));
    }
}
