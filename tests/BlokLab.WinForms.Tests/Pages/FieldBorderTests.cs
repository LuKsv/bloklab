using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>
/// Every text field of the pages has the same whole frame: Cambria Math in a one-line box hid its top and bottom lines,
/// so no field uses it.
/// </summary>
public sealed class FieldBorderTests
{
    [Fact]
    public void CircuitArms_HaveTheSameFrameAndHeight()
    {
        using var window = new CircuitsForm(Theme.Light);
        var series = (TextBox)window.Controls.Find("seriesTextBox", true).Single();
        var shunt = (TextBox)window.Controls.Find("shuntTextBox", true).Single();

        Assert.Equal(BorderStyle.FixedSingle, series.BorderStyle);
        Assert.Equal(shunt.BorderStyle, series.BorderStyle);
        Assert.Equal(shunt.Height, series.Height);
        Assert.Equal(shunt.Font, series.Font);
    }

    public static TheoryData<string> Windows => ["practice", "tasks", "text", "circuits", "photo"];

    [Theory]
    [MemberData(nameof(Windows))]
    public void NoTextField_UsesTheFormulaFont(string name)
    {
        using Form window = name switch
        {
            "practice" => new PracticeForm(Theme.Light),
            "tasks" => new TasksForm(Theme.Light),
            "text" => new TextForm(Theme.Light),
            "circuits" => new CircuitsForm(Theme.Light),
            _ => new PhotoForm(Theme.Light, null, null),
        };

        foreach (TextBox box in Descendants(window).OfType<TextBox>())
        {
            Assert.NotEqual(Theme.MathFontFamily, box.Font.FontFamily.Name);
            Assert.Equal(BorderStyle.FixedSingle, box.BorderStyle);
        }
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control inner in Descendants(child))
            {
                yield return inner;
            }
        }
    }
}
