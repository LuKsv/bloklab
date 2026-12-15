using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Start;

/// <summary>The order of the sections on the start screen and the Laplace card (LDZ-001, D23).</summary>
public class SectionOrderTests
{
    [Fact]
    public void TheCards_AreNumberedOneToSix_InTheOrderOfTheRegistry()
    {
        using StartForm form = new(Theme.Light);

        Assert.Equal(
            [StartSection.Laplace, StartSection.Electrical, StartSection.Mechanical, StartSection.Blocks, StartSection.Time, StartSection.Frequency],
            form.Cards.Select(card => card.Section!.Kind));
        Assert.Equal([1, 2, 3, 4, 5, 6], form.Cards.Select(card => card.Number));
    }

    [Fact]
    public void TheLaplaceCard_IsAnnounced_UntilItHasAWindow()
    {
        using StartForm form = new(Theme.Light);
        form.Show();

        Assert.Equal(Ui.SectionLaplace, form.TileOf(StartSection.Laplace).Section!.Title);
        Assert.True(form.TileOf(StartSection.Laplace).BadgeVisible);
        Assert.True(form.HandleKey(Keys.D1));
        Assert.Null(form.Chosen);
    }

    [Fact]
    public void Digit4_OpensTheBlockDiagrams()
    {
        using StartForm form = new(Theme.Light, SectionRegistry.Default(() => new Form()));
        form.Show();

        Assert.True(form.HandleKey(Keys.D4));

        Assert.Equal(StartSection.Blocks, form.Chosen);
    }

    [Fact]
    public void TheStartScreen_DoesNotTellToStartWithBlockDiagrams()
    {
        string ui = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.WinForms/Ui.cs"));

        Assert.DoesNotContain("Zacznij od schematów", ui, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("schemat", Ui.SectionsLead, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheLaplaceIcon_DrawsSomething()
    {
        using Bitmap icon = SectionIcons.Render(StartSection.Laplace, 32, Color.Black);

        int inked = 0;
        for (int x = 0; x < icon.Width; x++)
        {
            for (int y = 0; y < icon.Height; y++)
            {
                inked += icon.GetPixel(x, y).A > 0 ? 1 : 0;
            }
        }

        Assert.InRange(inked, 30, 600);
    }
}
