using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Controls;

public class SectionCardTests
{
    private static readonly Section Available = new("blocks", "Schematy blokowe", "Opis", StartSection.Blocks, () => new Form());
    private static readonly Section Soon = new("electrical", "Układy elektryczne", "Opis", StartSection.Electrical);

    private static SectionCard Card(ISection section, Func<bool>? animations = null)
    {
        SectionCard card = new(animations ?? (() => false)) { Section = section, Number = 1 };
        card.ApplyTheme(Theme.Light);
        return card;
    }

    [Fact]
    public void AnAvailableCard_RaisesTheEvent_OnClickAndOnEnterAndSpace()
    {
        using SectionCard card = Card(Available);
        int chosen = 0;
        card.SectionChosen += (_, _) => chosen++;

        Assert.True(card.TryChoose());
        Call(card, "OnClick", EventArgs.Empty);
        SendKey(card, Keys.Enter);
        SendKey(card, Keys.Space);
        SendKey(card, Keys.A);

        Assert.Equal(4, chosen);
        Assert.True(card.IsAvailable);
        Assert.False(card.BadgeVisible);
    }

    [Fact]
    public void ACardOfAnAnnouncedSection_ChoosesNothing_AndShowsTheBadge()
    {
        using SectionCard card = Card(Soon);
        int chosen = 0;
        card.SectionChosen += (_, _) => chosen++;

        Assert.False(card.TryChoose());
        SendKey(card, Keys.Enter);

        Assert.Equal(0, chosen);
        Assert.True(card.BadgeVisible);
        Assert.Contains(Ui.SectionSoon, card.AccessibleDescription);
    }

    [Fact]
    public void TheCard_HasANameAndADescription_ForScreenReaders()
    {
        using SectionCard card = Card(Available);

        Assert.Equal("Schematy blokowe", card.AccessibleName);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SectionShortcutFormat, "Opis", 1), card.AccessibleDescription);
        Assert.True(card.TabStop);
    }

    [Fact]
    public void Hover_LiftsTheCard_AtOnceWithoutAnimations_AndSmoothlyWithThem()
    {
        using SectionCard still = Card(Available);
        Call(still, "OnMouseEnter", EventArgs.Empty);
        Assert.True(still.IsHot);
        Assert.Equal(1, still.Lift);
        Call(still, "OnMouseLeave", EventArgs.Empty);
        Assert.Equal(0, still.Lift);

        using SectionCard animated = Card(Available, () => true);
        Call(animated, "OnMouseEnter", EventArgs.Empty);
        Assert.True(animated.Lift < 1);
    }

    [Fact]
    public void AnAnnouncedCard_DoesNotRise()
    {
        using SectionCard card = Card(Soon);

        Call(card, "OnMouseEnter", EventArgs.Empty);

        Assert.Equal(0, card.Lift);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Paint_DrawsEveryState_InBothThemes(bool dark)
    {
        foreach (ISection section in new ISection[] { Available, Soon })
        {
            using SectionCard card = Card(section);
            card.ApplyTheme(dark ? Theme.Dark : Theme.Light);
            card.Size = new Size(260, 190);
            using var bitmap = new Bitmap(260, 190);
            card.DrawToBitmap(bitmap, new Rectangle(0, 0, 260, 190));
            bool drawn = Enumerable.Range(0, 190).Any(y => Enumerable.Range(0, 260).Any(x => bitmap.GetPixel(x, y) != bitmap.GetPixel(0, 0)));
            Assert.True(drawn);
        }
    }

    private static void Call(SectionCard card, string method, EventArgs args) =>
        typeof(Control).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(card, [args]);

    private static void SendKey(SectionCard card, Keys key) => Call(card, "OnKeyDown", new KeyEventArgs(key));
}
