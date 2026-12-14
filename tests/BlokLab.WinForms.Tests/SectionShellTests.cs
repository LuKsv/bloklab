namespace BlokLab.WinForms.Tests;

public class SectionShellTests
{
    [Fact]
    public void AnEmptyShell_HasTheFrame_MenuToolBarStatusBarAndThreeAreas()
    {
        using SectionShell shell = new();

        Assert.Same(shell.MenuBar, shell.MainMenuStrip);
        Assert.Contains(shell.MenuBar, shell.Controls.Cast<Control>());
        Assert.Contains(shell.ToolBar, shell.Controls.Cast<Control>());
        Assert.Contains(shell.StatusBar, shell.Controls.Cast<Control>());
        Assert.Contains(shell.ToolSplit, shell.Controls.Cast<Control>());
        Assert.Same(shell.ToolSplit.Panel1, shell.ToolPanel.Parent);
        Assert.Same(shell.SideSplit.Panel1, shell.ContentArea.Parent);
        Assert.Same(shell.SideSplit, shell.ToolSplit.Panel2.Controls[0]);
        Assert.Same(shell.SideSplit.Panel2, shell.SidePanelHost);
    }

    [Fact]
    public void ADerivedSection_CanFillTheFrame_WithoutRewritingIt()
    {
        using ElectricalLikeShell shell = new();

        Assert.Equal("Obwód", shell.ToolPanel.Controls[0].Text);
        Assert.Equal("Schemat", shell.ContentArea.Controls[0].Text);
        Assert.Equal("Wynik", shell.SidePanelHost.Controls[0].Text);
        Assert.Single(shell.MenuBar.Items);
    }

    [Fact]
    public void TheBlockDiagramWindow_IsASectionShell_AndUsesItsFrame()
    {
        using MainForm form = new(() => false);

        SectionShell shell = form;

        Assert.Same(shell.MenuBar, form.MainMenuStrip);
        Assert.Same(shell.ToolPanel, form.PalettePanel);
        Assert.Same(shell.ContentArea, form.CanvasArea);
        Assert.Same(shell.ToolSplit, form.Body);
        Assert.Same(shell.SideSplit, form.Workspace);
        Assert.Contains(form.Canvas, form.ContentArea.Controls.Cast<Control>());
        Assert.Contains(form.SolutionPanel, shell.SidePanelHost.Controls.Cast<Control>());
        Assert.True(form.PaletteTools.Count > 0);
    }

    // A second section only fills the slots of the frame.
    private sealed class ElectricalLikeShell : SectionShell
    {
        public ElectricalLikeShell()
        {
            ToolPanel.Controls.Add(new Label { Text = "Obwód" });
            ContentArea.Controls.Add(new Label { Text = "Schemat" });
            SidePanelHost.Controls.Add(new Label { Text = "Wynik" });
            MenuBar.Items.Add(new ToolStripMenuItem("Plik"));
        }
    }
}
