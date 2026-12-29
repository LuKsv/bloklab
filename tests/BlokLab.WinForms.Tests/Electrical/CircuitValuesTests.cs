using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>„Rozwiąż” first asks for the values of all the elements in one window; empty fields keep the symbols.</summary>
public class CircuitValuesTests
{
    private const string Circuit = "e 1 0\r\nR 1 2\r\nC 2 0\r\nwyjście: uC\r\n";

    [Fact]
    public void TheWindow_HasARowPerElement_AndTheValuesGoIntoTheCircuit()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Circuit;
        string[]? names = null;
        form.ShowValues = dialog =>
        {
            names = [.. dialog.Names];
            Assert.Equal("", dialog.Field("R").Text);
            dialog.Field("R").Text = "2";
            dialog.Field("C").Text = "1/2";
            Assert.True(dialog.TryRead());
            return DialogResult.OK;
        };

        Assert.True(form.AskValuesAndSolve());

        Assert.Equal(["R", "C"], names!);
        Assert.Contains("R = 2", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains("C = 1/2", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains(form.StepTexts, text => text.Contains("G(s) = 1/(s + 1)", StringComparison.Ordinal));
    }

    [Fact]
    public void EmptyFields_KeepTheSymbols()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Circuit;
        form.ShowValues = dialog => dialog.TryRead() ? DialogResult.OK : DialogResult.Cancel;

        Assert.True(form.AskValuesAndSolve());

        Assert.Contains(form.StepTexts, text => text.Contains("R*C", StringComparison.Ordinal) || text.Contains("C*R", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryRow_HasAUnitList_AndABareNumberTakesTheChosenUnit()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Circuit;
        string[]? units = null;
        form.ShowValues = dialog =>
        {
            units = [.. dialog.UnitList("C").Items.Cast<string>()];
            dialog.Field("R").Text = "1";
            dialog.UnitList("R").SelectedItem = "kΩ";
            dialog.Field("C").Text = "1";
            dialog.UnitList("C").SelectedItem = "mF";
            return dialog.TryRead() ? DialogResult.OK : DialogResult.Cancel;
        };

        Assert.True(form.AskValuesAndSolve());

        Assert.Equal(["F", "mF", "µF", "nF", "pF"], units!);
        Assert.Contains("R = 1000", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains("C = 1/1000", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains(form.StepTexts, text => text.Contains("G(s) = 1/(s + 1)", StringComparison.Ordinal));
    }

    [Fact]
    public void Cancel_SolvesNothing()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Circuit;
        form.ShowValues = _ => DialogResult.Cancel;

        Assert.False(form.AskValuesAndSolve());
        Assert.Null(form.LastResult);
    }

    [Fact]
    public void AWrongValue_SaysWhichElement()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Circuit;
        bool read = true;
        string error = "";
        form.ShowValues = dialog =>
        {
            dialog.Field("C").Text = "abc$";
            read = dialog.TryRead();
            error = dialog.Error;
            return DialogResult.Cancel;
        };

        _ = form.AskValuesAndSolve();

        Assert.False(read);
        Assert.StartsWith("C: ", error, StringComparison.Ordinal);
    }
}
