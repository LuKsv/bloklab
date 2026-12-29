using BlokLab.Algebra.Display;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>Input, output and values on the drawing (ELE-012): the menu of an element, the value window and the tip.</summary>
public class CircuitPartMenuTests
{
    private const string Task3 = "e 1 0\r\nC 1 2\r\nR 2 0\r\nwyjście: uC\r\n";

    private static ElectricalForm Form()
    {
        ElectricalForm form = new(Theme.Light);
        form.ScriptText = Task3;
        return form;
    }

    private static ToolStripMenuItem Item(ElectricalForm form, string text) =>
        form.PartMenu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == text);

    private static Point Center(ElectricalForm form, string name)
    {
        LayoutPoint center = form.Editor.Sketch.Find(name)!.Center;
        return new Point(center.X, center.Y);
    }

    [Fact]
    public void TheMenu_ShowsOnlyWhatFitsThePart()
    {
        using ElectricalForm form = Form();

        Assert.True(form.OpenPartMenu("e"));
        Assert.True(Item(form, Ui.ElectricalMenuForcing).Available);
        Assert.False(Item(form, Ui.ElectricalMenuValue).Available);
        Assert.False(Item(form, Ui.ElectricalMenuInitial).Available);

        form.OpenPartMenu("C");
        Assert.True(Item(form, Ui.ElectricalMenuValue).Available);
        Assert.True(Item(form, Ui.ElectricalMenuInitial).Available);
        Assert.False(Item(form, Ui.ElectricalMenuForcing).Available);

        form.OpenPartMenu("R");
        Assert.False(Item(form, Ui.ElectricalMenuInitial).Available);
        Assert.False(form.OpenPartMenu("X"));
    }

    [Fact]
    public void ChoosingTheOutputVoltage_ChangesTheText()
    {
        using ElectricalForm form = Form();
        form.OpenPartMenu("R");

        Item(form, Ui.ElectricalMenuOutputVoltage).PerformClick();

        Assert.Contains("wyjście: u(R)", form.ScriptText, StringComparison.Ordinal);
        Assert.Equal("u_R(t)", form.Canvas.Drawing!.Output!.Label);

        Item(form, Ui.ElectricalMenuOutputCurrent).PerformClick();
        Assert.Contains("wyjście: i(R)", form.ScriptText, StringComparison.Ordinal);
    }

    [Fact]
    public void AValueWithAUnit_GivesANumber()
    {
        using ElectricalForm form = Form();

        Assert.True(form.ApplyPartText(PartValueKind.Value, "C", "100 µF", out string? error), error);

        Assert.Contains("C = 1/10000", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains("C = 1/10000", form.Canvas.Drawing!.Parts.Single(part => part.Part.Name == "C").Label, StringComparison.Ordinal);
    }

    [Fact]
    public void AWrongFormula_GivesAMessage_AndChangesNothing()
    {
        using ElectricalForm form = Form();
        string before = form.ScriptText;

        Assert.False(form.ApplyPartText(PartValueKind.Forcing, "e", "u0*(", out string? error));

        Assert.StartsWith("Nie rozumiem wzoru", error, StringComparison.Ordinal);
        Assert.Equal(before, form.ScriptText);
    }

    [Fact]
    public void Task3_WithTheForcingAndTheOutputUR_IsSolved()
    {
        using ElectricalForm form = Form();
        form.OpenPartMenu("R");
        Item(form, Ui.ElectricalMenuOutputVoltage).PerformClick();

        Assert.True(form.ApplyPartText(PartValueKind.Forcing, "e", "u0*e^(-t/(R*C))", out string? error), error);
        Assert.True(form.ApplyPartText(PartValueKind.InitialValue, "C", "0", out error), error);

        Assert.True(form.Solve(), string.Join("\n", form.LastResult!.Errors));
        Assert.Contains(form.StepTexts, text => text.Contains("u_R", StringComparison.Ordinal));
    }

    [Fact]
    public void TheValueWindow_ShowsAPreview_AndAMessage()
    {
        using PartValueForm dialog = new(PartValueKind.Value, new InductorPart("L", 1, 2), string.Empty, Theme.Dark);
        Assert.True(dialog.TryRead());
        Assert.Null(dialog.Value);
        Assert.Contains("symbol L", dialog.Error, StringComparison.Ordinal);

        dialog.InputText = "10 mH";
        Assert.True(dialog.TryRead());
        Assert.Equal("1/100", TextFormatter.Format(dialog.Preview!));
        Assert.Equal(string.Empty, dialog.Error);

        dialog.InputText = "10 F";
        Assert.False(dialog.TryRead());
        Assert.Contains("H", dialog.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void TheValueWindow_OffersUnits_AndAppendsTheChosenOne_ToABareNumber()
    {
        using PartValueForm dialog = new(PartValueKind.Value, new ResistorPart("R", 1, 2), string.Empty, Theme.Light);
        Assert.Equal(["Ω", "kΩ", "MΩ"], dialog.Units);

        dialog.InputText = "4,7";
        dialog.Unit = "kΩ";
        Assert.True(dialog.TryRead());
        Assert.Equal("4700", TextFormatter.Format(dialog.Preview!));

        using PartValueForm capacitor = new(PartValueKind.Value, new CapacitorPart("C", 1, 2), "100", Theme.Light) { Unit = "µF" };
        Assert.True(capacitor.TryRead());
        Assert.Equal("1/10000", TextFormatter.Format(capacitor.Preview!));
    }

    [Fact]
    public void TheForcingWindow_ShowsTheFormula()
    {
        using PartValueForm dialog = new(PartValueKind.Forcing, new VoltageSourcePart("e", 1, 0), "5", Theme.Light);

        Assert.True(dialog.TryRead());
        Assert.NotNull(dialog.Forcing);
        Assert.NotNull(dialog.Preview);
        Assert.Equal(Ui.ElectricalForcingTitle, dialog.Text);

        dialog.InputText = string.Empty;
        Assert.True(dialog.TryRead());
        Assert.Null(dialog.Forcing);
    }

    [Fact]
    public void ARightClick_SelectsThePart_AndAsksForTheMenu()
    {
        using ElectricalForm form = Form();
        string? asked = null;
        form.Canvas.PartMenuRequested += (_, e) => asked = e.Element;

        Assert.True(form.Canvas.MenuAt(Center(form, "C")));

        Assert.Equal("C", asked);
        Assert.Equal(["C"], form.Editor.SelectedElements);
        Assert.False(form.Canvas.MenuAt(new Point(2000, 2000)));
    }

    [Fact]
    public void Resting_OnAPart_ShowsItsEquation()
    {
        using ElectricalForm form = Form();

        form.Canvas.MoveTo(Center(form, "C"));
        Assert.Equal("i_C = C·du_C/dt;  Z = 1/(Cs)", form.Canvas.HoverText);

        form.Canvas.MoveTo(new Point(2000, 2000));
        Assert.Equal(string.Empty, form.Canvas.HoverText);
    }
}
