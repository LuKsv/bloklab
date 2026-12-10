using System.Reflection;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests;

public class MainFormDesignerTests
{
    [Fact]
    public void DesignerFile_ExistsNextToTheWindow_AndDeclaresTheLayoutControls()
    {
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "BlokLab.WinForms"));
        Assert.True(File.Exists(Path.Combine(folder, "MainForm.Designer.cs")));

        string[] fields = ["menuStrip", "toolStrip", "statusStrip", "body", "workspace", "palettePanel", "canvasArea", "solveButton", "undoMenuItem"];
        foreach (string name in fields)
        {
            FieldInfo? field = typeof(MainForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.True(field is not null, $"MainForm.Designer.cs should declare {name}.");
        }
    }

    [Fact]
    public void Window_UsesTheDesignerControls_ThroughItsPublicProperties()
    {
        using MainForm form = new(() => false);

        Assert.Same(form.Controls.OfType<MenuStrip>().Single(), form.MainMenuStrip);
        Assert.Contains(form.Toolbar, form.Controls.Cast<Control>());
        Assert.Contains(form.StatusBar, form.Controls.Cast<Control>());
        Assert.Contains(form.Canvas, form.CanvasArea.Controls.Cast<Control>());
        Assert.Contains(form.SolutionPanel, form.Workspace.Panel2.Controls.Cast<Control>());
        Assert.Equal(Ui.AppName, form.Text);
    }
}
