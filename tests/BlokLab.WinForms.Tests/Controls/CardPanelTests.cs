using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Controls;

public class CardPanelTests
{
    public static TheoryData<int> Dpis => new() { 96, 120, 144, 192 };

    private sealed class Probe : CardPanel
    {
        public void MouseIn() => OnMouseEnter(EventArgs.Empty);

        public void MouseOut() => OnMouseLeave(EventArgs.Empty);
    }

    [Fact]
    public void Elevation_RefusesValuesOutsideOneToThree()
    {
        using var card = new CardPanel();

        Assert.Throws<ArgumentOutOfRangeException>(() => card.Elevation = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => card.Elevation = 4);
        card.Elevation = 3;
        Assert.Equal(3, card.Elevation);
    }

    [Fact]
    public void Hover_RaisesTheShadowOnlyOfAnInteractiveCard()
    {
        using var plain = new Probe();
        using var interactive = new Probe { Interactive = true };

        plain.MouseIn();
        interactive.MouseIn();

        Assert.False(plain.IsHot);
        Assert.Equal(1, plain.DrawnElevation);
        Assert.True(interactive.IsHot);
        Assert.Equal(2, interactive.DrawnElevation);
        interactive.MouseOut();
        Assert.Equal(1, interactive.DrawnElevation);
    }

    [Fact]
    public void Interactive_MakesTheCardFocusable()
    {
        using var card = new CardPanel();
        Assert.False(card.TabStop);

        card.Interactive = true;

        Assert.True(card.TabStop);
    }

    [Theory]
    [MemberData(nameof(Dpis))]
    public void Room_LeavesSpaceForTheHigherShadow_AtEveryDpi(int dpi)
    {
        (int offset, int blur) = ThemeLook.Elevation(2);

        Assert.Equal(AccentButton.Scale(offset + blur, dpi), CardPanel.RoomAt(dpi, 1));
        Assert.True(CardPanel.RoomAt(dpi, 2) >= CardPanel.RoomAt(dpi, 1));
    }

    [Fact]
    public void DisplayRectangle_IsInsideTheShape()
    {
        using var card = new CardPanel { Size = new Size(300, 200) };
        int room = CardPanel.RoomAt(card.DeviceDpi, 1);

        Rectangle inside = card.DisplayRectangle;

        Assert.True(inside.X >= room + card.Padding.Left);
        Assert.True(inside.Right <= 300 - room);
        Assert.True(inside.Bottom <= 200 - room);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Paint_UsesTheSurfaceColour_AndTheHoverColourUnderTheMouse(bool hot)
    {
        using var card = new Probe { Size = new Size(200, 120), Interactive = true };
        card.ApplyTheme(Theme.Light);
        if (hot)
        {
            card.MouseIn();
        }

        using var bitmap = new Bitmap(200, 120);
        card.DrawToBitmap(bitmap, new Rectangle(0, 0, 200, 120));

        Color expected = hot ? ThemeLook.Light.CardHover : Theme.Light.Surface;
        Assert.Equal(expected.ToArgb(), bitmap.GetPixel(100, 60).ToArgb());
    }

    [Fact]
    public void Paint_DrawsAShadowOutsideTheShape()
    {
        using var card = new CardPanel { Size = new Size(200, 120) };
        card.ApplyTheme(Theme.Light);

        using var bitmap = new Bitmap(200, 120);
        card.DrawToBitmap(bitmap, new Rectangle(0, 0, 200, 120));
        int room = CardPanel.RoomAt(card.DeviceDpi, 1);

        Color below = bitmap.GetPixel(100, 120 - room + 1);
        Assert.True(below.R < Theme.Light.Bg.R || below.R < 255);
        Assert.NotEqual(Theme.Light.Surface.ToArgb(), below.ToArgb());
    }
}
