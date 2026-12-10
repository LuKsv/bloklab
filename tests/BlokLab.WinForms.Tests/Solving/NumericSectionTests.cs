using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Plots;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Solving;

public class NumericSectionTests
{
    private static MainForm Numbers(string example = "09-liczbowy.blok")
    {
        var form = new MainForm(() => false);
        form.OpenExample(example);
        Assert.True(form.Solve());
        form.Solutions.Show(SolutionTab.Numeric);
        return form;
    }

    private static NumericSection Section(MainForm form) => form.SolutionPanel.Content.Controls.OfType<NumericSection>().Single();

    // PerformClick does nothing on a control whose window was never shown.
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    [Fact]
    public void Tab_IsListedAfterEquations_AndShowsTheValuesOfTheBlocks()
    {
        using MainForm form = Numbers();

        Assert.Equal(Ui.SolutionTabNumeric, form.SolutionPanel.TabButtons[^1].Text);
        NumericSection section = Section(form);
        Assert.Equal(["G1", "G2"], section.Rows.Select(row => row.Name));
        Assert.Equal("1/(s+1)", section.Rows[0].Field.Text);
        Assert.Equal(Ui.NumericValueOk, section.Rows[0].StatusText);
    }

    [Fact]
    public void WithAllValues_ShowsResultRootsStabilityGainAndPlots()
    {
        using MainForm form = Numbers();
        NumericSection section = Section(form);

        Assert.Contains(section.Texts, text => text.StartsWith(Ui.NumericResultTitle, StringComparison.Ordinal));
        Assert.Contains(section.Texts, text => text.StartsWith(Ui.NumericPolesTitle + ":", StringComparison.Ordinal));
        Assert.Contains(section.Texts, text => text.StartsWith(Ui.NumericGainTitle, StringComparison.Ordinal));
        Assert.Contains(section.Texts, text => text.StartsWith(Ui.StepMeasureOvershoot, StringComparison.Ordinal));
        Assert.NotNull(section.ResponseChart);
        Assert.NotNull(section.ResponseChart!.Frame);
        Assert.Equal(2, section.Map!.Markers.Count);
    }

    [Fact]
    public void WithoutValues_SaysWhichSymbolsAreMissing_AndDrawsNothing()
    {
        using MainForm form = Numbers("01-pojedyncza-petla.blok");
        NumericSection section = Section(form);

        Assert.Contains(section.Texts, text => text.StartsWith("Podaj wartości wszystkich symboli", StringComparison.Ordinal) && text.Contains("G1", StringComparison.Ordinal));
        Assert.Null(section.ResponseChart);
        Assert.Null(section.Map);
    }

    [Fact]
    public void ChangingAValue_WritesItIntoTheDiagram_AndRecomputes()
    {
        using MainForm form = Numbers();
        NumericSection section = Section(form);

        section.Rows[1].Field.Text = "4/s";
        section.SetValue("G2", "4/s");

        BlockElement g2 = form.Editor.Diagram.Elements.OfType<BlockElement>().Single(block => block.Name == "G2");
        Assert.Equal("4/s", g2.Value);
        Assert.Contains(section.Texts, text => text.Contains("4", StringComparison.Ordinal));
        Assert.Equal("4/s", Section(form).Rows[1].Field.Text);
    }

    [Fact]
    public void WrongValue_IsReportedInTheRow_AndStopsTheResults()
    {
        using MainForm form = Numbers();
        NumericSection section = Section(form);

        section.SetValue("G1", "1/(");

        Assert.NotEqual(Ui.NumericValueOk, section.Rows[0].StatusText);
        Assert.Null(section.ResponseChart);
    }

    [Fact]
    public void Slider_ChangesTheValueByTheStepOfItsRange()
    {
        using MainForm form = Numbers("20-liczbowy-dwa-obiekty.blok");
        NumericSection section = Section(form);
        section.DebounceMilliseconds = 0;
        NumericSection.ValueRow row = section.Rows.First(item => item.Slider is not null);
        double before = double.Parse(row.Field.Text, System.Globalization.CultureInfo.InvariantCulture);

        row.Slide(row.Slider!.Value + 1);

        double after = double.Parse(form.Editor.Diagram.Elements.OfType<BlockElement>().Select(block => block.Value).First(value => value is not null && value == row.Field.Text)!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(before + row.Range!.Step, after, 6);
        Assert.Same(row, Section(form).Rows.First(item => item.Name == row.Name));
    }

    [Fact]
    public void Buttons_SwitchFactoredDecimalsAndImpulse()
    {
        using MainForm form = Numbers();
        NumericSection section = Section(form);
        section.SetValue("G2", "1/(4*s)");
        string expanded = string.Join("|", section.Texts);

        section.Decimals = true;
        Assert.NotEqual(expanded, string.Join("|", section.Texts));
        section.Decimals = false;
        section.Factored = true;
        section.Impulse = true;

        Assert.Equal(Ui.ImpulseResponseTitle, section.ResponseChart!.AccessibleName);
        Assert.Contains(Ui.StepModeStep, ButtonTexts(section));
    }

    private static IEnumerable<string> ButtonTexts(NumericSection section)
    {
        IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => All(child).Prepend(child));
        return All(section.Results).OfType<Button>().Select(button => button.Text);
    }
}
