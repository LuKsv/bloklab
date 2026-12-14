using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Start;

namespace BlokLab.WinForms.Tests.Icons;

public class SectionIconsTests
{
    public static TheoryData<StartSection, int> Cases()
    {
        TheoryData<StartSection, int> data = [];
        foreach (StartSection kind in Enum.GetValues<StartSection>())
        {
            foreach (int size in new[] { 24, 48, 64, 128 })
            {
                data.Add(kind, size);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Icon_DrawsSomething_ButNotEverything(StartSection kind, int size)
    {
        using Bitmap bitmap = SectionIcons.Render(kind, size, Color.White);

        int drawn = Count(bitmap);

        Assert.True(drawn > size, $"{kind} {size}: {drawn} pixels");
        Assert.True(drawn < size * size / 2, $"{kind} {size}: {drawn} pixels");
    }

    [Fact]
    public void EveryIcon_LooksDifferent_AndFollowsTheInk()
    {
        List<byte[]> pictures = [];
        foreach (StartSection kind in Enum.GetValues<StartSection>())
        {
            using Bitmap bitmap = SectionIcons.Render(kind, 48, Color.FromArgb(200, 30, 30));
            pictures.Add(Bytes(bitmap));
            Color pixel = Enumerable.Range(0, 48 * 48).Select(i => bitmap.GetPixel(i % 48, i / 48)).First(color => color.A == 255);
            Assert.Equal(Color.FromArgb(200, 30, 30).ToArgb(), pixel.ToArgb());
        }

        Assert.Equal(pictures.Count, pictures.Select(Convert.ToBase64String).Distinct().Count());
    }

    [Fact]
    public void Render_RejectsSizesOutsideTheRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SectionIcons.Render(StartSection.Blocks, 8, Color.Black));
        Assert.Throws<ArgumentOutOfRangeException>(() => SectionIcons.Render(StartSection.Blocks, 1000, Color.Black));
    }

    private static int Count(Bitmap bitmap)
    {
        int count = 0;
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A > 60)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static byte[] Bytes(Bitmap bitmap)
    {
        using MemoryStream stream = new();
        bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
        return stream.ToArray();
    }
}
