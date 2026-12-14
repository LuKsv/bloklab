using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests;

/// <summary>The layout of the main window (WIN-004, docs/UX.md §1 and §9).</summary>
public class MainWindowLayoutTests
{
    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => Descendants(child).Prepend(child));

    private static IEnumerable<ToolStripItem> Items(ToolStripItemCollection items) =>
        items.Cast<ToolStripItem>().SelectMany(item => item is ToolStripDropDownItem drop ? Items(drop.DropDownItems).Prepend(item) : [item]);

    [Fact]
    public void EveryControl_HasAnAccessibleName()
    {
        using var form = new MainForm(() => false);

        Control[] unnamed = [.. Descendants(form).Where(c => string.IsNullOrWhiteSpace(c.AccessibleName))];

        Assert.True(unnamed.Length == 0, "Without AccessibleName: " + string.Join(", ", unnamed.Select(c => $"{c.GetType().Name} „{c.Text}”")));
        Assert.All(form.Toolbar.Items.OfType<ToolStripButton>(), b => Assert.False(string.IsNullOrWhiteSpace(b.AccessibleName)));
    }

    [Fact]
    public void Layout_IsPaletteCanvasSolution_WithToolbarAndStatusBar()
    {
        using var form = new MainForm(() => false);

        Assert.Equal([Ui.MenuFile, Ui.MenuEdit, Ui.MenuView, Ui.MenuHelpWindows], form.MainMenuStrip!.Items.Cast<ToolStripItem>().Select(i => i.Text));
        Assert.Equal(DockStyle.Top, form.Toolbar.Dock);
        Assert.Equal(DockStyle.Bottom, form.StatusBar.Dock);
        Assert.Same(form.PalettePanel.Parent, form.Body.Panel1);
        Assert.Same(form.CanvasArea.Parent, form.Workspace.Panel1);
        Assert.Same(form.SolutionPanel.Parent, form.Workspace.Panel2);
        Assert.True(form.Workspace.Panel1.Width > form.Workspace.Panel2.Width, "The canvas is the largest panel.");
        Assert.True(form.Body.SplitterWidth <= 4, "Thin splitters.");
        Assert.Equal(form.LogicalToDeviceUnits(MainForm.DefaultPaletteWidth), form.PaletteWidth);
        Assert.Equal(form.LogicalToDeviceUnits(MainForm.DefaultSolutionWidth), form.SolutionWidth);
    }

    [Fact]
    public void Menus_HaveTheWindowsCommands()
    {
        using var form = new MainForm(() => false);

        string[] texts = [.. Items(form.MainMenuStrip!.Items).Select(i => i.Text ?? "")];

        Assert.Contains(Ui.MenuNew, texts);
        Assert.Contains(Ui.MenuExit, texts);
        Assert.Contains(Ui.ShortcutUndo, texts);
        Assert.Contains(Ui.ShortcutRedo, texts);
        Assert.Contains(Ui.ThemeLabel, texts);
        Assert.Contains(Ui.MenuSolutionPanel, texts);
        Assert.Contains(Ui.MenuExpression, texts);
        Assert.Contains(Ui.MenuAbout, texts);
    }

    [Fact]
    public void Palette_HasTheFiveToolsOfTheWebsite_WithIconsLabelsAndShortcuts()
    {
        using var form = new MainForm(() => false);

        IReadOnlyList<PaletteTool> tools = form.PaletteTools;

        Assert.Equal([Ui.EditorToolInput, Ui.EditorToolOutput, Ui.EditorToolBlock, Ui.EditorToolSum, Ui.EditorToolBranch], tools.Select(t => t.Label));
        Assert.Equal(["input", "output", "block", "sum", "branch"], tools.Select(t => t.IconName));
        Assert.Equal([Ui.EditorToolInputShortcut, Ui.EditorToolOutputShortcut, Ui.EditorToolBlockShortcut, Ui.EditorToolSumShortcut, Ui.EditorToolBranchShortcut], tools.Select(t => t.Shortcut));
        Assert.All(tools, t => Assert.Equal(t.Hint, t.AccessibleDescription));
    }

    [Fact]
    public void PaletteClick_ChoosesTheTool_SecondClickGoesBackToSelect()
    {
        using var form = new MainForm(() => false);
        PaletteTool block = form.PaletteTools.Single(t => t.Tool == EditorTool.AddBlock);

        block.PerformClick();
        Assert.Equal(EditorTool.AddBlock, form.Editor.Tool);
        Assert.True(block.Checked);
        Assert.Single(form.PaletteTools, t => t.Checked);

        block.PerformClick();
        Assert.Equal(EditorTool.Select, form.Editor.Tool);
        Assert.DoesNotContain(form.PaletteTools, t => t.Checked);
    }

    [Fact]
    public void SolveButton_IsTheAccentAction_EnabledOnlyForACompleteDiagram()
    {
        using var form = new MainForm(() => false);
        int requests = 0;
        form.SolveRequested += (_, _) => requests++;

        Assert.Same(ThemeRenderer.PrimaryItem, form.SolveButton.Tag);
        Assert.False(form.SolveButton.Enabled);
        Assert.Equal(Ui.EditorSolveNeedsDiagram, form.SolveButton.ToolTipText);
        Assert.Equal((string.Format(Ui.StatusLine, Ui.EditorPropertiesLabel, Ui.EditorNothingSelected), string.Format(Ui.StatusLine, Ui.EditorStatusLabel, Ui.EditorStatusEmpty)), form.StatusTexts);

        form.Editor.Load(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"), "test");

        Assert.True(form.SolveButton.Enabled);
        Assert.Equal(string.Format(Ui.StatusLine, Ui.EditorStatusLabel, Ui.EditorStatusOk), form.StatusTexts.State);
        form.SolveButton.PerformClick();
        Assert.Equal(1, requests);
    }

    [Fact]
    public void IncompleteDiagram_BlocksSolving_AndCountsTheProblems()
    {
        using var form = new MainForm(() => false);

        form.Editor.Apply(d => d.AddElement(new BlockElement("e1", "G1", default, null, BlokLab.Engine.Diagrams.Orientation.Right)), "Dodaj blok");

        Assert.False(form.SolveButton.Enabled);
        Assert.StartsWith(Ui.EditorStatusLabel + ": " + Ui.EditorIssuesCount[..^3], form.StatusTexts.State, StringComparison.Ordinal);
    }

    [Fact]
    public void UndoButton_FollowsTheEditorHistory()
    {
        using var form = new MainForm(() => false);
        Assert.False(form.UndoButton.Enabled);

        form.Editor.Apply(d => d.WithTitle("A"), "Zmień tytuł");
        Assert.True(form.UndoButton.Enabled);
        Assert.Equal(string.Format(Ui.EditorUndoTooltip, "Zmień tytuł", Ui.EditorUndoShortcut), form.UndoButton.ToolTipText);

        form.UndoButton.PerformClick();
        Assert.Equal("", form.Editor.Diagram.Title);
        Assert.False(form.UndoButton.Enabled);
    }

    [Fact]
    public void Resizing_KeepsThePanelsInsideTheWindow()
    {
        using var form = new MainForm(() => false);

        foreach (Size size in new[] { new Size(640, 480), new Size(1920, 1080), new Size(800, 600) })
        {
            form.ClientSize = size;
            form.PerformLayout();
            Assert.True(form.Workspace.Panel1.Width >= form.Workspace.Panel1MinSize, $"canvas at {size}");
            Assert.True(form.Body.Right <= form.ClientSize.Width);
            Assert.Equal(form.LogicalToDeviceUnits(MainForm.DefaultPaletteWidth), form.PaletteWidth);
        }
    }

    [Fact]
    public void SolutionPanel_CanBeHiddenFromTheViewMenu()
    {
        using var form = new MainForm(() => false);

        form.SolutionCollapsed = true;

        Assert.True(form.Workspace.Panel2Collapsed);
        Assert.Equal(form.LogicalToDeviceUnits(MainForm.DefaultSolutionWidth), form.LogicalToDeviceUnits(form.CurrentSettings().SolutionWidth));
    }

    [Fact]
    public void Settings_AreSavedOnClose_AndRestoredNextTime()
    {
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}", "okno.json");
        try
        {
            var store = new WindowSettingsStore(path);
            using (var first = new MainForm(() => false, store))
            {
                first.SetPaletteWidth(first.LogicalToDeviceUnits(130));
                first.SetSolutionWidth(first.LogicalToDeviceUnits(420));
                first.ThemeMode = ThemeMode.Dark;
                _ = first.Handle; // a window without a handle never closes
                first.Close();
            }

            WindowSettings saved = Assert.IsType<WindowSettings>(store.Load());
            Assert.Equal((130, 420, ThemeMode.Dark), (saved.PaletteWidth, saved.SolutionWidth, saved.Theme));

            using var second = new MainForm(() => false, store);
            Assert.Equal(second.LogicalToDeviceUnits(130), second.PaletteWidth);
            Assert.Equal(second.LogicalToDeviceUnits(420), second.SolutionWidth);
            Assert.Equal(ThemeMode.Dark, second.ThemeMode);
            Assert.Same(Theme.Dark, second.Palette);
        }
        finally
        {
            if (Directory.Exists(Path.GetDirectoryName(path)))
            {
                Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
            }
        }
    }

    [Fact]
    public void Restore_IgnoresAPositionOffEveryScreen()
    {
        using var form = new MainForm(() => false);
        Rectangle before = form.Bounds;

        form.Restore(new WindowSettings(-50000, -50000, 900, 700, false, 100, 360, false, ThemeMode.System));

        Assert.Equal(before.Location, form.Location);
    }

    [Fact]
    public void SettingsStore_TreatsADamagedFileAsNoSettings()
    {
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, "{ to nie jest JSON");

            Assert.Null(new WindowSettingsStore(path).Load());
            Assert.Null(new WindowSettingsStore(path + ".brak").Load());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void NewDiagram_ClearsTheEditor_AndCanBeUndone()
    {
        using var form = new MainForm(() => false);
        form.Editor.Load(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"), "test");
        ToolStripItem item = Items(form.MainMenuStrip!.Items).Single(i => i.Text == Ui.MenuNew);

        item.PerformClick();

        Assert.Empty(form.Editor.Diagram.Elements);
        Assert.True(form.Editor.Undo());
        Assert.NotEmpty(form.Editor.Diagram.Elements);
    }

    [Fact]
    public void StatusBar_HasNoLightIslandInTheDarkTheme()
    {
        using var form = new MainForm(() => true);

        var renderer = Assert.IsType<ThemeRenderer>(form.StatusBar.Renderer);
        var colors = Assert.IsType<ThemeColorTable>(renderer.ColorTable);
        Assert.Equal(Theme.Dark.Surface, colors.StatusStripGradientBegin);
        Assert.Equal(Theme.Dark.Surface, colors.StatusStripGradientEnd);
        Assert.Equal(Theme.Dark.Surface, form.StatusBar.BackColor);
    }

    [Fact]
    public void ExamplesMenu_ListsEveryExample_AndOpensOneIntoTheCanvas()
    {
        using var form = new MainForm(() => false);
        ToolStripMenuItem examples = Items(form.MainMenuStrip!.Items).OfType<ToolStripMenuItem>().Single(i => i.Text == Ui.MenuExamples);

        Assert.Equal(Examples.ExampleFiles.FileNames.Length, examples.DropDownItems.Count);
        Assert.True(Examples.ExampleFiles.FileNames.Length >= 20);
        examples.DropDownItems.Cast<ToolStripItem>().Single(i => (string?)i.Tag == "07-ogata-zazebione.blok").PerformClick();

        Assert.Equal("Trzy zazębione pętle (Ogata)", form.Editor.Diagram.Title);
        Assert.Equal(string.Format(Ui.WindowTitleWithDiagram, "Trzy zazębione pętle (Ogata)"), form.Text);
        Assert.Same(form.Editor, form.Canvas.Editor);
        Assert.True(form.SolveButton.Enabled);
        Assert.True(form.Editor.Undo());
        Assert.Empty(form.Editor.Diagram.Elements);
    }

    [Fact]
    public void ExpressionWindow_HostsTheExpressionView()
    {
        using var window = new WinForms.Pages.ExpressionForm(Theme.Dark);

        Assert.Equal(Ui.ExpressionPageTitle, window.Text);
        Assert.Same(window.Page.Input, window.ActiveControl);
        Assert.Equal(Theme.Dark.Bg, window.BackColor);
    }

    [Fact]
    public void EveryToolbarButton_HasAPictureAName_AToolTipAndAShortcut()
    {
        using var form = new MainForm(() => false);
        ToolStripButton[] buttons = [.. form.ToolBar.Items.OfType<ToolStripButton>()];
        Assert.Equal(7, buttons.Length);
        foreach (ToolStripButton button in buttons)
        {
            Assert.NotNull(button.Image);
            Assert.False(string.IsNullOrWhiteSpace(button.Text));
            Assert.Equal(button.Text, button.AccessibleName);
            Assert.Equal(ToolStripItemDisplayStyle.ImageAndText, button.DisplayStyle);
        }

        // A button that is not usable now explains why instead of showing a shortcut.
        foreach (ToolStripButton button in buttons.Where(button => button.Enabled))
        {
            Assert.Contains("Ctrl", button.ToolTipText, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheToolbar_GroupsFileEditPhotoAndSolve_WithSeparators()
    {
        using var form = new MainForm(() => false);
        string[] layout = [.. form.ToolBar.Items.Cast<ToolStripItem>().Select(item => item is ToolStripSeparator ? "|" : item.Name ?? "")];
        Assert.Equal(
            ["newButton", "openButton", "saveButton", "|", "undoButton", "redoButton", "|", "photoButton", "|", "solveButton"],
            layout);
    }

    [Fact]
    public void TheToolbarPictures_FollowTheTheme()
    {
        using var form = new MainForm(() => false);
        form.ThemeMode = ThemeMode.Dark;
        using var picture = new Bitmap(form.ToolBar.Items.OfType<ToolStripButton>().First().Image!);
        Color ink = Color.Empty;
        for (int y = 0; y < picture.Height && ink == Color.Empty; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (picture.GetPixel(x, y).A == 255)
                {
                    ink = picture.GetPixel(x, y);
                    break;
                }
            }
        }

        Assert.Equal(Theme.Dark.Text.ToArgb(), ink.ToArgb());
    }
}
