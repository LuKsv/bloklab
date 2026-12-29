using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The picture of the circuit in the steps (ELE-018): plain or operator, with the parts of the step marked.</summary>
public class CircuitStepPictureTests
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

    private static List<CircuitCanvas> StepPictures(string task)
    {
        using ElectricalForm form = new(Theme.Light);
        form.LoadExample(task);
        Assert.True(form.Solve(), string.Join("\n", form.LastResult!.Errors));
        List<CircuitCanvas> pictures = [.. All(form).OfType<CircuitCanvas>().Where(canvas => canvas.Snapshot is not null)];
        Assert.All(pictures, picture => Assert.Equal(Ui.ElectricalStepPicture, picture.AccessibleName));
        return pictures;
    }

    [Fact]
    public void TheTransferSteps_HaveTheOperatorCircuit()
    {
        List<CircuitCanvas> pictures = StepPictures(Ui.ElectricalExample5Task);

        CircuitCanvas picture = pictures.First(picture => picture.Snapshot!.Operator);

        Assert.Contains(picture.Drawing!.Parts, part => part.Label == "Ls");
        Assert.Contains(picture.Drawing.Parts, part => part.Label == "1/(Cs)");
        Assert.Contains(picture.Drawing.Parts, part => part.Label == "E(s)");
        Assert.Empty(picture.Drawing.Problems());
    }

    [Fact]
    public void TheStateStep_MarksTheCapacitorAndTheInductor()
    {
        CircuitTask task = CircuitScript.Parse(ElectricalForm.WithoutAsk(Ui.ElectricalExample5Task).TrimEnd('\n') + "\npolicz: stan\n", out _)!;

        Assert.Contains(CircuitSolutionBuilder.Build(task).Steps, step => step.Snapshot is CircuitSnapshot { Operator: false } snapshot && snapshot.MarkedParts.Order().SequenceEqual(["C", "L"]));
    }

    [Fact]
    public void EveryPartOfTheSolution_HasPictures()
    {
        List<CircuitCanvas> pictures = StepPictures(Ui.ElectricalExample2Task);

        Assert.Contains(pictures, picture => picture.Snapshot!.Operator);
        Assert.Contains(pictures, picture => !picture.Snapshot!.Operator);
        Assert.All(pictures, picture => Assert.Empty(picture.Drawing!.Problems()));
    }

    [Fact]
    public void ANarrowPanel_ScalesTheDrawingDown()
    {
        CircuitTask? task = CircuitScript.Parse("e 1 0\nC 1 2\nR 2 3\nL 3 0\nwyjście: uR", out _);
        using CircuitCanvas canvas = new() { FitToWidth = true, Snapshot = new CircuitSnapshot(task!.Circuit, Operator: true, "R") };
        int full = canvas.Drawing!.DrawingHeight;

        Size narrow = canvas.GetPreferredSize(new Size(canvas.Drawing.Width / 2, 0));
        canvas.Size = narrow;

        Assert.InRange(narrow.Height, (full / 2) - 1, (full / 2) + 1);
        Assert.InRange(canvas.DrawingScale, 0.49F, 0.51F);
        Assert.Equal(["R"], canvas.Marked);
        using Bitmap picture = canvas.Render();
        Assert.Equal(canvas.Drawing.Width, picture.Width);
    }
}
