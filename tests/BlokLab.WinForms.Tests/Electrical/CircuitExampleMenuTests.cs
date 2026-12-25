using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The menu „Przykłady” of the electrical section shows the files of examples/obwody, in their order (ELE-014).</summary>
public sealed class CircuitExampleMenuTests
{
    private static (string Title, string Task) Read(string path)
    {
        string[] lines = File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal).Trim('\n').Split('\n');
        string title = lines[0]["# tytuł: ".Length..];
        string task = string.Concat(lines.Where(line => !line.StartsWith('#')).Select(line => line + "\r\n"));
        return (title, task);
    }

    [Fact]
    public void TheMenu_HasTheFilesOfTheExamples_InOrder()
    {
        using ElectricalForm form = new(Theme.Light);
        (string Title, string Task)[] files = [.. Directory.EnumerateFiles(RepositoryFiles.PathOf("examples/obwody"), "*.obw").Order(StringComparer.Ordinal).Select(Read)];

        Assert.Equal(14, form.Examples.Count);
        Assert.Equal(files.Select(file => file.Task), form.Examples.Select(example => example.Task));
        Assert.Equal(files.Select(file => file.Title), form.Examples.Select(example => example.Item.Text));
    }

    [Fact]
    public void TheTasksOfTheSet_AreSeparatedFromTheOtherCircuits()
    {
        using ElectricalForm form = new(Theme.Light);
        ToolStripMenuItem menu = form.MenuBar.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuExamples);

        Assert.IsType<ToolStripSeparator>(menu.DropDownItems[4]);
        Assert.Equal(15, menu.DropDownItems.Count);
    }
}
