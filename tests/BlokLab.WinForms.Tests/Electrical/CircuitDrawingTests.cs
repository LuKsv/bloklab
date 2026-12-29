using System.Collections.Immutable;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>Drawing a circuit with the mouse and the keys (ELE-017): the bar, clicks, drags, Space, Delete and the text.</summary>
public class CircuitDrawingTests
{
    private static void Click(CircuitCanvas canvas, Point point)
    {
        canvas.PressAt(point);
        canvas.ReleaseAt(point);
    }

    private static void Drag(CircuitCanvas canvas, Point from, Point to)
    {
        canvas.PressAt(from);
        canvas.MoveTo(to);
        canvas.ReleaseAt(to);
    }

    private static Point At(LayoutPoint point) => new(point.X, point.Y);

    private static SketchPart Part(ElectricalForm form, string name) => (SketchPart)form.Editor.Sketch.Find(name)!;

    private static ElectricalForm DrawTask2()
    {
        ElectricalForm form = new(Theme.Light);
        CircuitCanvas canvas = form.Canvas;
        canvas.PressKey(Keys.E);
        Click(canvas, new(100, 200));
        canvas.PressKey(Keys.R);
        Click(canvas, new(200, 120));
        canvas.PressKey(Keys.C);
        Click(canvas, new(300, 200));
        canvas.PressKey(Keys.Space);
        canvas.PressKey(Keys.G);
        Click(canvas, new(200, 300));
        canvas.PressKey(Keys.Escape);
        Drag(canvas, At(Part(form, "e1").Plus), At(Part(form, "R1").Plus));
        Drag(canvas, At(Part(form, "R1").Minus), At(Part(form, "C1").Plus));
        Drag(canvas, At(Part(form, "e1").Minus), new(200, 300));
        Drag(canvas, At(Part(form, "C1").Minus), new(200, 300));
        form.Editor.SetOutput(CircuitOutput.VoltageOf("C1"));
        return form;
    }

    [Fact]
    public void Task2_DrawnWithTheMouse_GivesTheTextAndIsSolved()
    {
        using ElectricalForm form = DrawTask2();
        CircuitTask? expected = CircuitScript.Parse("e1 1 0\nR1 1 2\nC1 2 0\nwyjście: uC1", out ImmutableArray<CircuitScriptError> errors);
        Assert.Empty(errors);

        Assert.Equal(ElectricalForm.WithoutAsk(CircuitScript.Print(expected!).Replace("\n", "\r\n", StringComparison.Ordinal)), form.ScriptText);
        Assert.True(form.Solve(), string.Join("\n", form.LastResult!.Errors));
        Assert.Empty(form.Canvas.Drawing!.Problems());
    }

    [Fact]
    public void ACapacitorWiredTheOtherWay_StillGivesOnlyPluses_AndThePositiveTransfer()
    {
        using ElectricalForm form = new(Theme.Light);
        CircuitCanvas canvas = form.Canvas;
        canvas.PressKey(Keys.E);
        Click(canvas, new(100, 200));
        canvas.PressKey(Keys.R);
        Click(canvas, new(200, 120));
        canvas.PressKey(Keys.C);
        Click(canvas, new(300, 200));
        canvas.PressKey(Keys.Space);
        canvas.PressKey(Keys.G);
        Click(canvas, new(200, 300));
        canvas.PressKey(Keys.Escape);
        Drag(canvas, At(Part(form, "e1").Plus), At(Part(form, "R1").Plus));
        Drag(canvas, At(Part(form, "R1").Minus), At(Part(form, "C1").Minus));
        Drag(canvas, At(Part(form, "e1").Minus), new(200, 300));
        Drag(canvas, At(Part(form, "C1").Plus), new(200, 300));
        form.Editor.SetOutput(CircuitOutput.VoltageOf("C1"));

        Assert.True(form.Solve(), string.Join("\n", form.LastResult!.Errors));

        Assert.Contains(form.StepTexts, text => text.Contains("e_1(t) = u_R1 + u_C1", StringComparison.Ordinal));
        Assert.Contains(form.StepTexts, text => text.Contains("G(s) = U_C1(s)/E_1(s) = 1/(R1*C1*s + 1)", StringComparison.Ordinal));
    }

    [Fact]
    public void ThePlacedElement_OpensTheValueWindow_WithUnits_AndTheValueGoesIn()
    {
        using ElectricalForm form = new(Theme.Light);
        string[]? units = null;
        form.ShowPartValue = dialog =>
        {
            units = [.. dialog.Units];
            dialog.InputText = "4,7";
            dialog.Unit = "kΩ";
            return dialog.TryRead() ? DialogResult.OK : DialogResult.Cancel;
        };

        form.Canvas.PressKey(Keys.R);
        Click(form.Canvas, new(200, 120));

        Assert.Equal(["Ω", "kΩ", "MΩ"], units!);
        Assert.Contains("R1 = 4700", form.ScriptText, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyValueWindow_KeepsTheSymbol_AndASourceAsksNothing()
    {
        using ElectricalForm form = new(Theme.Light);
        int asked = 0;
        form.ShowPartValue = dialog =>
        {
            asked++;
            return dialog.TryRead() ? DialogResult.OK : DialogResult.Cancel;
        };

        form.Canvas.PressKey(Keys.E);
        Click(form.Canvas, new(100, 200));
        form.Canvas.PressKey(Keys.C);
        Click(form.Canvas, new(300, 200));

        Assert.Equal(1, asked);
        Assert.DoesNotContain("C1 =", form.ScriptText, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLetters_ChooseTheTool_AndTheBarFollows()
    {
        using ElectricalForm form = new(Theme.Light);

        Assert.True(form.Canvas.PressKey(Keys.L));

        Assert.Equal(CircuitTool.Inductor, form.Canvas.Tool);
        Assert.True(form.ToolButtons.Single(item => item.Tool == CircuitTool.Inductor).Button.Checked);
        Assert.Equal(1, form.ToolButtons.Count(item => item.Button.Checked));
        Assert.True(form.Canvas.PressKey(Keys.Escape));
        Assert.Equal(CircuitTool.Select, form.Canvas.Tool);
        Assert.False(form.Canvas.PressKey(Keys.Q));
    }

    [Fact]
    public void TheBar_HasEveryToolWithAnIconAndItsKey()
    {
        using ElectricalForm form = new(Theme.Dark);

        Assert.Equal(CircuitTools.All, form.ToolButtons.Select(item => item.Tool));
        Assert.All(form.ToolButtons, item =>
        {
            Assert.NotNull(item.Button.Image);
            Assert.False(string.IsNullOrEmpty(item.Button.Text));
            Assert.Contains(CircuitTools.Key(item.Tool), item.Button.ToolTipText, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void AClickOnTheBarButton_ChoosesTheTool()
    {
        using ElectricalForm form = new(Theme.Light);

        form.ToolButtons.Single(item => item.Tool == CircuitTool.Capacitor).Button.PerformClick();

        Assert.Equal(CircuitTool.Capacitor, form.Canvas.Tool);
    }

    [Fact]
    public void Placing_WritesTheText()
    {
        using ElectricalForm form = new(Theme.Light);
        form.Canvas.PressKey(Keys.R);

        Click(form.Canvas, new(120, 80));

        Assert.StartsWith("R1 1 2", form.ScriptText, StringComparison.Ordinal);
        Assert.Single(form.Canvas.Drawing!.Parts);
    }

    [Fact]
    public void Space_TurnsAndDelete_RemovesTheSelection()
    {
        using ElectricalForm form = DrawTask2();
        Click(form.Canvas, At(Part(form, "R1").Center));
        Assert.Equal(["R1"], form.Editor.SelectedElements);

        form.Canvas.PressKey(Keys.Space);
        Assert.Equal(1, Part(form, "R1").Rotation);

        form.Canvas.PressKey(Keys.Delete);
        Assert.Null(form.Editor.Sketch.Find("R1"));
        Assert.DoesNotContain("R1 ", form.ScriptText, StringComparison.Ordinal);
    }

    [Fact]
    public void Dragging_MovesThePart_AndTheWiresFollow()
    {
        using ElectricalForm form = DrawTask2();
        string text = form.ScriptText;
        LayoutPoint center = Part(form, "R1").Center;

        Drag(form.Canvas, At(center), new(center.X, center.Y - 40));

        Assert.Equal(new LayoutPoint(center.X, center.Y - 40), Part(form, "R1").Center);
        Assert.Equal(text, form.ScriptText);
    }

    [Fact]
    public void DraggingOnAnEmptyPlace_SelectsWithARectangle()
    {
        using ElectricalForm form = DrawTask2();

        Drag(form.Canvas, new(150, 20), new(350, 250));

        Assert.Equal(["C1", "R1"], form.Editor.SelectedElements);
    }

    [Fact]
    public void TypingTheText_RedrawsTheSketch_AndKeepsTheText()
    {
        using ElectricalForm form = DrawTask2();

        form.ScriptText = Ui.ElectricalExample5Task;

        Assert.Equal(4, form.Editor.Sketch.Parts.Count());
        Assert.Equal(Ui.ElectricalExample5Task, form.ScriptText);
        Assert.Equal(4, form.Canvas.Drawing!.Parts.Length);
    }

    [Fact]
    public void AnEditedCanvas_IsDrawnInBothThemes()
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            using ElectricalForm form = DrawTask2();
            form.Canvas.ApplyTheme(palette);
            Click(form.Canvas, At(Part(form, "R1").Center));

            using Bitmap picture = form.Canvas.Render();

            Assert.True(picture.Width > 300);
        }
    }
}
