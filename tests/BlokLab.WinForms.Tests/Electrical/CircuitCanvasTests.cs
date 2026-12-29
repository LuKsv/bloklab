using System.Collections.Immutable;
using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The drawing of a circuit: the symbols of the classes on a clean layout, in the light and the dark theme.</summary>
public class CircuitCanvasTests
{
    public static TheoryData<string, string> Tasks => new()
    {
        { "zadanie2", "e 1 0\nR 1 2\nC 2 0\nwyjście: uC" },
        { "zadanie3", "e 1 0\nC 1 2\nR 2 0\nwyjście: uR" },
        { "zadanie4", "e 1 0\nL 1 2\nR 2 0\nwyjście: uR" },
        { "zadanie5", "e 1 0\nC 1 2\nR 2 3\nL 3 0\nwyjście: uR" },
        { "drabinka", "e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2" },
        { "mostek", "e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)" },
        { "zrodlo-pradu", "j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: i(C1)" },
    };

    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => error.Message)));
        return task.Circuit;
    }

    private static int Ink(Bitmap bitmap, Color background)
    {
        int count = 0;
        for (int y = 0; y < bitmap.Height; y += 2)
        {
            for (int x = 0; x < bitmap.Width; x += 2)
            {
                Color pixel = bitmap.GetPixel(x, y);
                if (Math.Abs(pixel.R - background.R) + Math.Abs(pixel.G - background.G) + Math.Abs(pixel.B - background.B) > 60)
                {
                    count++;
                }
            }
        }

        return count;
    }

    [Theory]
    [MemberData(nameof(Tasks))]
    public void TheTasks_AreDrawnCleanly_InBothThemes(string name, string script)
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            using CircuitCanvas canvas = new();
            canvas.ApplyTheme(palette);
            canvas.Circuit = Parse(script);

            using Bitmap picture = canvas.Render();

            Assert.Empty(canvas.Drawing!.Problems());
            Assert.True(Ink(picture, palette.Surface) > 150, name);
        }
    }

    [Theory]
    [InlineData("e 1 0\nR 1 2\nC 2 0\nwyjście: uC", "e", true)]
    [InlineData("j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: i(C1)", "j", false)]
    public void AVoltageSource_HasAnArrowInsideTheCircle_ACurrentSource_ALineAcross(string script, string source, bool arrowInside)
    {
        using CircuitCanvas canvas = new();
        canvas.ApplyTheme(Theme.Light);
        canvas.Circuit = Parse(script);
        using Bitmap picture = canvas.Render();
        BlokLab.Editing.Circuits.PlacedPart part = canvas.Drawing!.Parts.Single(item => item.Part.Name == source);
        bool horizontal = part.Orientation == BlokLab.Editing.Circuits.PartOrientation.Horizontal;

        bool Inked(int along, int across)
        {
            Color pixel = picture.GetPixel(part.Center.X + (horizontal ? along : across), part.Center.Y + (horizontal ? across : along));
            Color back = Theme.Light.Surface;
            return Math.Abs(pixel.R - back.R) + Math.Abs(pixel.G - back.G) + Math.Abs(pixel.B - back.B) > 60;
        }

        Assert.Equal(arrowInside, Inked(5, 0) && Inked(-5, 0));
        Assert.Equal(!arrowInside, Inked(0, 7) && Inked(0, -7));
    }

    [Fact]
    public void AnEmptyCanvas_ShowsTheHint()
    {
        using CircuitCanvas canvas = new() { Size = new Size(300, 100) };

        using Bitmap picture = canvas.Render();

        Assert.Null(canvas.Drawing);
        Assert.True(Ink(picture, Theme.Light.Surface) > 0);
    }

    [Fact]
    public void TheWindow_DrawsTheCircuitOfTheText()
    {
        using ElectricalForm form = new(Theme.Light);

        form.ScriptText = Ui.ElectricalExample5Task;

        Assert.Equal(4, form.Canvas.Drawing?.Parts.Length);
        Assert.Equal(Ui.ElectricalCanvas, form.Canvas.AccessibleName);
    }
}
