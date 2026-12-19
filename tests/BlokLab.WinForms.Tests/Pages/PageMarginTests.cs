using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>No control of the pages „Ćwiczenia”, „Zadania”, „Tekst”, „Obwody” and „Zdjęcie” touches the left edge of the window.</summary>
public sealed class PageMarginTests
{
    public static TheoryData<string> Windows => ["practice", "tasks", "text", "circuits", "photo"];

    [Theory]
    [MemberData(nameof(Windows))]
    public void EveryControl_StartsAtThePageMargin(string name)
    {
        using Form window = Open(name);
        window.PerformLayout();
        int margin = Theme.Space(3);

        Assert.Equal(margin, window.Padding.Left);
        foreach (Control control in Descendants(window))
        {
            int left = control.Left;
            for (Control? parent = control.Parent; parent is not null && parent != window; parent = parent.Parent)
            {
                left += parent.Left;
            }

            Assert.True(left >= margin, $"{name}: {control.Name} ({control.GetType().Name}) starts at x = {left}, before the margin {margin}.");
        }
    }

    private static Form Open(string name) => name switch
    {
        "practice" => new PracticeForm(Theme.Light),
        "tasks" => new TasksForm(Theme.Light),
        "text" => new TextForm(Theme.Light),
        "circuits" => new CircuitsForm(Theme.Light),
        _ => new PhotoForm(Theme.Light, null, null),
    };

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
