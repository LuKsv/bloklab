using BlokLab.WinForms.Icons;

namespace BlokLab.WinForms.Tests.Icons;

/// <summary>The toolbar icons drawn in code (UX-022).</summary>
public class ToolIconsTests
{
    public static TheoryData<ToolIcon> AllIcons => [.. Enum.GetValues<ToolIcon>()];

    [Theory]
    [MemberData(nameof(AllIcons))]
    public void EveryIcon_DrawsSomething_AtSmallAndLargeSizes(ToolIcon icon)
    {
        foreach (int size in new[] { 16, 24, 32 })
        {
            using Bitmap bitmap = ToolIcons.Render(icon, size, Color.Black);
            Assert.Equal(size, bitmap.Width);
            Assert.True(HasInk(bitmap), $"{icon} at {size}px is empty");
        }
    }

    [Theory]
    [MemberData(nameof(AllIcons))]
    public void EveryIcon_UsesOnlyTheColourItWasGiven(ToolIcon icon)
    {
        using Bitmap bitmap = ToolIcons.Render(icon, 24, Color.FromArgb(10, 200, 30));
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                if (pixel.A > 200)
                {
                    Assert.True(Math.Abs(pixel.R - 10) < 12 && Math.Abs(pixel.G - 200) < 12 && Math.Abs(pixel.B - 30) < 12, $"{icon}: {pixel}");
                }
            }
        }
    }

    [Fact]
    public void TheIcons_AreDifferentFromEachOther()
    {
        var shapes = new HashSet<string>();
        foreach (ToolIcon icon in Enum.GetValues<ToolIcon>())
        {
            using Bitmap bitmap = ToolIcons.Render(icon, 24, Color.Black);
            var sb = new System.Text.StringBuilder();
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    sb.Append(bitmap.GetPixel(x, y).A > 100 ? '1' : '0');
                }
            }

            Assert.True(shapes.Add(sb.ToString()), $"{icon} looks like another icon");
        }
    }

    [Fact]
    public void Render_RejectsATooSmallSize() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ToolIcons.Render(ToolIcon.New, 4, Color.Black));

    private static bool HasInk(Bitmap bitmap)
    {
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A > 0)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
