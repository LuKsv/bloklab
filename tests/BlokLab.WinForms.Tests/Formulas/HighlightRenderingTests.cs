using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>What changed in a step is marked with the colours of the palette (LDZ-008); in high contrast only underlined.</summary>
public sealed class HighlightRenderingTests
{
    private const float Left = 10;
    private const float Size = 40;

    private static MathNode Marked(HighlightKind kind) => MathNode.SumOf(
        MathNode.Plus(new MathNode.Symbol("s")),
        MathNode.Minus(new MathNode.Highlight(new MathNode.Number(new BigRational(2)), kind)));

    // Draws the formula and gives the picture with the rectangle of the mark in its pixels.
    private static (Bitmap Picture, RectangleF Mark) Draw(ThemePalette palette, HighlightKind kind)
    {
        using var view = new MathView(_ => true);
        view.ApplyTheme(palette);
        MathBox box = view.Renderer.Measure(Marked(kind), Size);
        MathPrimitive.Mark mark = box.Items.OfType<MathPrimitive.Mark>().Single();
        var origin = new PointF(Left, Left + box.Ascent);
        var picture = new Bitmap((int)(box.Width + (2 * Left)), (int)(box.Height + (2 * Left)));
        using (Graphics g = Graphics.FromImage(picture))
        {
            g.Clear(Color.White);
            view.Renderer.Draw(g, box, origin, Color.Black);
        }

        return (picture, new RectangleF(origin.X + mark.X, origin.Y + mark.Top, mark.Width, mark.Height));
    }

    private static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 40;

    private static Color Underline(Bitmap picture, RectangleF mark) => picture.GetPixel((int)(mark.X + (mark.Width / 2)), (int)(mark.Bottom - 1));

    private static Color Corner(Bitmap picture, RectangleF mark) => picture.GetPixel((int)mark.X + 1, (int)mark.Y + 1);

    [Theory]
    [InlineData(HighlightKind.New)]
    [InlineData(HighlightKind.Replaced)]
    public void TheMark_HasTheColourOfThePalette(HighlightKind kind)
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            (Bitmap picture, RectangleF mark) = Draw(palette, kind);
            using (picture)
            {
                Color expected = kind == HighlightKind.New ? palette.HlNew : palette.HlReplaced;

                Assert.True(Near(Underline(picture, mark), expected), $"{Underline(picture, mark)} vs {expected}");
                Assert.NotEqual(Color.White.ToArgb(), Corner(picture, mark).ToArgb());
            }
        }
    }

    [Fact]
    public void InHighContrast_OnlyAnUnderline()
    {
        ThemePalette contrast = Theme.HighContrastPalette();
        (Bitmap picture, RectangleF mark) = Draw(contrast, HighlightKind.New);
        using (picture)
        {
            Assert.True(Near(Underline(picture, mark), contrast.HlNew), $"{Underline(picture, mark)} vs {contrast.HlNew}");
            Assert.Equal(Color.White.ToArgb(), Corner(picture, mark).ToArgb());
        }
    }
}
