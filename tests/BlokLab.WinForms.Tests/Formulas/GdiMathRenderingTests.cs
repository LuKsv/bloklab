using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>The real font: Cambria Math is used, and what GDI+ draws stays inside the laid-out box.</summary>
public sealed class GdiMathRenderingTests : IDisposable
{
    private readonly MathNodeRenderer _renderer = new();

    public void Dispose() => _renderer.Dispose();

    [Fact]
    public void Font_IsCambriaMath()
    {
        using var font = new GdiMathFont();

        Assert.Equal("Cambria Math", font.FamilyName);
        Assert.True(font.Width("𝐺", 40) > 10);
        Assert.True(font.Width("𝐺𝐺", 40) > font.Width("𝐺", 40));
    }

    [Theory]
    [InlineData("G1G2/(1+G1G2H1)")]
    [InlineData("ω_n^2/(s^2+2ζω_n s+ω_n^2)")]
    [InlineData("(1/(s+1))^2 - 3/4*G1")]
    [InlineData("K_p")]
    public void Ink_StaysInsideTheBox(string formula)
    {
        const float Size = 40;
        MathNode node = DisplayBuilder.FromExpr(ExprParser.Parse(formula).Value!);
        MathBox box = _renderer.Measure(node, Size, block: true);
        const int Margin = 40;
        using var image = new Bitmap((int)box.Width + (2 * Margin), (int)box.Height + (2 * Margin));
        using (Graphics g = Graphics.FromImage(image))
        {
            g.Clear(Color.White);
            _renderer.Draw(g, box, new PointF(Margin, Margin + box.Ascent), Color.Black);
        }

        Rectangle ink = InkBounds(image);

        // Glyphs may reach a little beyond the estimated letter extents (italic overhang, accents): 0.12 em.
        float slack = 0.12F * Size;
        Assert.True(ink.Left >= Margin - slack && ink.Right <= Margin + box.Width + slack, $"Ink {ink} outside the box width {box.Width}.");
        Assert.True(ink.Top >= Margin - slack && ink.Bottom <= Margin + box.Height + slack, $"Ink {ink} outside the box height {box.Height}.");
        // And the box is not much larger than the ink.
        Assert.True(ink.Height >= box.Height * 0.8F, $"Ink height {ink.Height}, box height {box.Height}.");
    }

    [Fact]
    public void MathView_PaintsInTheForegroundColor()
    {
        using var view = new MathView { Node = DisplayBuilder.FromExpr(ExprParser.Parse("1/(s+1)").Value!), Size = new Size(200, 80), ForeColor = Color.FromArgb(200, 0, 0), BackColor = Color.White };
        using var image = new Bitmap(200, 80);

        view.DrawToBitmap(image, new Rectangle(0, 0, 200, 80));

        Rectangle ink = InkBounds(image);
        Assert.False(ink.IsEmpty);
        Assert.InRange(ink.Left + (ink.Width / 2), 97, 103); // centred block formula
        Assert.Contains(Pixels(image), c => c.R > 150 && c.G < 60 && c.B < 60);
    }

    [Fact]
    public void MathView_PreferredSizeFitsTheFormula()
    {
        using var view = new MathView { Node = DisplayBuilder.FromExpr(ExprParser.Parse("1/(s+1)").Value!) };

        Size preferred = view.GetPreferredSize(Size.Empty);

        Assert.Equal((int)MathF.Ceiling(view.Box!.Width), preferred.Width);
        Assert.Equal(MathView.BlockPoints * view.DeviceDpi / 72F, view.FormulaPixels, 0.01F);
        Assert.Equal("ułamek, licznik: jeden, mianownik: s plus jeden", view.AccessibleName);
        Assert.Equal("1/(s + 1)", view.AccessibleDescription);
    }

    private static IEnumerable<Color> Pixels(Bitmap image)
    {
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                yield return image.GetPixel(x, y);
            }
        }
    }

    private static Rectangle InkBounds(Bitmap image)
    {
        int left = int.MaxValue, top = int.MaxValue, right = -1, bottom = -1;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                Color c = image.GetPixel(x, y);
                if (c.R < 200 || c.G < 200 || c.B < 200)
                {
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }
        }

        return right < 0 ? Rectangle.Empty : Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }
}
