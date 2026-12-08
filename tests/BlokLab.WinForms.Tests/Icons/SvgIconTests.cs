using System.Xml.Linq;
using BlokLab.WinForms.Icons;

namespace BlokLab.WinForms.Tests.Icons;

/// <summary>The website's icons in the Windows Forms app (docs/UX.md §9.2): the same files, drawn as paths.</summary>
public class SvgIconTests
{
    [Fact]
    public void EveryIconOfTheWebsite_IsEmbedded_AndLoads()
    {
        string[] files = [.. Directory.GetFiles(RepositoryFiles.PathOf("src/BlokLab.Web/wwwroot/icons"), "*.svg").Select(f => Path.GetFileNameWithoutExtension(f)!).Order(StringComparer.Ordinal)];

        Assert.Equal(files, SvgIcon.Names);
        Assert.All(SvgIcon.Names, name => Assert.NotEmpty(SvgIcon.Load(name).Shapes));
    }

    [Fact]
    public void Path_RelativeMovesAndImplicitLines_AreUnderstood()
    {
        // input.svg: a line to the right and an arrow head drawn with a relative move and implicit line pairs.
        var figures = SvgIcon.ParsePath("M4 12h15m-6-6 6 6-6 6");

        Assert.Equal(2, figures.Length);
        Assert.Equal([new PointF(4, 12), new PointF(19, 12)], figures[0]);
        Assert.Equal([new PointF(13, 6), new PointF(19, 12), new PointF(13, 18)], figures[1]);
    }

    [Fact]
    public void Path_VerticalAndAbsoluteCommands()
    {
        var figures = SvgIcon.ParsePath("M12 7v10M7 12h10");

        Assert.Equal([new PointF(12, 7), new PointF(12, 17)], figures[0]);
        Assert.Equal([new PointF(7, 12), new PointF(17, 12)], figures[1]);
    }

    [Fact]
    public void Shapes_RectCircleAndFill()
    {
        SvgIcon block = SvgIcon.Load("block");
        SvgIcon branch = SvgIcon.Load("branch");

        var rect = Assert.IsType<SvgShape.Rectangle>(Assert.Single(block.Shapes));
        Assert.Equal(new RectangleF(4, 6, 16, 12), rect.Bounds);
        Assert.Equal(2F, block.StrokeWidth);
        Assert.Contains(branch.Shapes, s => s is SvgShape.Circle { Filled: true, Radius: 1.5F });
    }

    [Fact]
    public void Draw_PaintsInTheGivenColour()
    {
        using var bitmap = new Bitmap(48, 48);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            SvgIcon.Load("sum").Draw(g, new RectangleF(0, 0, 48, 48), Color.Red);
        }

        // The vertical bar of the plus sign goes through the centre.
        Color centre = bitmap.GetPixel(24, 24);
        Assert.True(centre.R > 200 && centre.G < 80, $"centre is {centre}");
    }

    [Fact]
    public void UnknownElement_IsRejectedWithItsName()
    {
        var svg = XDocument.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\"><ellipse /></svg>");

        var error = Assert.Throws<NotSupportedException>(() => SvgIcon.Parse("x", svg));
        Assert.Contains("ellipse", error.Message, StringComparison.Ordinal);
    }
}
