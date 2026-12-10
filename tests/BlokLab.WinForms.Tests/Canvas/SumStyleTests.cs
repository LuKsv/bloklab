using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>EDI-032 in Forms (WIN-033): the style of summing junctions, its menu and its memory.</summary>
public sealed class SumStyleTests : IDisposable
{
    private const string Feedback = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-sumstyle-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    // A point inside the circle of the sum, 0.6 grid units from its centre towards the negative input.
    private static Color PixelInsideNegativeQuarter(SumStyle style)
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(800, 600) };
        editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(Feedback)), "test");
        canvas.FitToView();
        canvas.ApplyTheme(Theme.Light);
        canvas.SumStyle = style;
        SumElement sum = editor.Diagram.Elements.OfType<SumElement>().Single();
        Side side = sum.Inputs.Single(input => input.Sign == Sign.Minus).Side;
        (double dx, double dy) = side switch
        {
            Side.Left => (-0.6, 0.0),
            Side.Right => (0.6, 0.0),
            Side.Top => (0.0, -0.6),
            _ => (0.0, 0.6),
        };

        using var bitmap = new Bitmap(800, 600);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Theme.Light.Surface);
            canvas.Render(g);
        }

        PointF at = canvas.GridToScreen(sum.Position.X + 1 + dx, sum.Position.Y + 1 + dy);
        return bitmap.GetPixel((int)Math.Round(at.X), (int)Math.Round(at.Y));
    }

    [Fact]
    public void FilledFieldStyle_BlackensTheQuarterOfTheNegativeInput_ButTheSignsStyleDoesNot()
    {
        Assert.Equal(Theme.Light.Text.ToArgb(), PixelInsideNegativeQuarter(SumStyle.FilledField).ToArgb());
        Assert.NotEqual(Theme.Light.Text.ToArgb(), PixelInsideNegativeQuarter(SumStyle.Signs).ToArgb());
    }

    [Fact]
    public void MenuViewSumStyle_HasBothStyles_AndChoosingOneChangesTheCanvas()
    {
        using MainForm form = new(() => false);
        ToolStripMenuItem[] items = [.. form.SumStyleMenuItems];

        Assert.Equal([Ui.SettingsSumSigns, Ui.SettingsSumFilled], items.Select(item => item.Text));
        Assert.True(items[0].Checked);
        Assert.False(items[1].Checked);

        items[1].PerformClick();

        Assert.Equal(SumStyle.FilledField, form.Canvas.SumStyle);
        Assert.False(items[0].Checked);
        Assert.True(items[1].Checked);
    }

    [Fact]
    public void TheStyle_IsRememberedBetweenRuns_AndAnOldFileWithoutItMeansSigns()
    {
        var store = new WindowSettingsStore(Path.Combine(_directory, "okno.json"));
        using (MainForm first = new(() => false))
        {
            first.SumStyle = SumStyle.FilledField;
            Assert.True(store.Save(first.CurrentSettings()));
        }

        using MainForm second = new(() => false);
        second.Restore(Assert.IsType<WindowSettings>(store.Load()));
        Assert.Equal(SumStyle.FilledField, second.SumStyle);

        File.WriteAllText(store.Path, """{ "Left": 10, "Top": 10, "Width": 900, "Height": 700, "Maximized": false, "PaletteWidth": 104, "SolutionWidth": 360, "SolutionCollapsed": false, "Theme": "Light" }""");
        Assert.Equal(SumStyle.Signs, Assert.IsType<WindowSettings>(store.Load()).SumStyle);
    }
}
