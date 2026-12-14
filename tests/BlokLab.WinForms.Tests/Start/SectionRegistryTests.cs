using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Start;

public class SectionRegistryTests
{
    [Fact]
    public void Default_ListsTheSectionsInOrder_BlocksFirst()
    {
        SectionRegistry registry = SectionRegistry.Default(() => new Form());

        Assert.Equal(["blocks", "electrical", "mechanical", "time", "frequency"], registry.All.Select(section => section.Id));
        Assert.Equal(Ui.SectionBlocks, registry.All[0].Title);
        Assert.Equal([StartSection.Blocks, StartSection.Electrical, StartSection.Mechanical, StartSection.Time, StartSection.Frequency], registry.All.Select(section => section.Kind));
        Assert.All(registry.All, section => Assert.NotEmpty(section.Description));
    }

    [Fact]
    public void OnlyTheBlocksSection_IsAvailable_Now()
    {
        SectionRegistry registry = SectionRegistry.Default(() => new Form());

        Assert.Equal(["blocks"], registry.Available.Select(section => section.Id));
        Assert.False(SectionRegistry.Default().Find("blocks")!.IsAvailable);
    }

    [Fact]
    public void ASectionThatIsNotAvailable_OpensNoWindow()
    {
        SectionRegistry registry = SectionRegistry.Default(() => new Form());

        Assert.Null(registry.Open("electrical"));
        Assert.Null(registry.Open("no-such-section"));
        using Form? window = registry.Open("blocks");
        Assert.NotNull(window);
    }

    [Fact]
    public void Ids_MustBeUnique()
    {
        Section[] sections = [new("a", "A", "x", StartSection.Blocks), new("a", "B", "y", StartSection.Time)];

        Assert.Throws<ArgumentException>(() => new SectionRegistry(sections));
    }

    [Fact]
    public void ANewSection_AppearsOnTheStartScreen_WithoutChangingIt()
    {
        SectionRegistry registry = new(
        [
            new Section("blocks", "Schematy", "opis", StartSection.Blocks, () => new Form()),
            new Section("electrical", "Obwody", "opis obwodów", StartSection.Electrical, () => new Form()),
        ]);
        using StartForm form = new(Theme.Light, registry);

        Assert.True(form.TileOf(StartSection.Electrical).IsAvailable);
        form.Choose(StartSection.Electrical);
        Assert.Equal(StartSection.Electrical, form.Chosen);
    }

    [Fact]
    public void TheStartScreen_ReadsTitlesAndAvailability_FromTheRegistry()
    {
        using StartForm form = new(Theme.Light);

        Assert.True(form.TileOf(StartSection.Blocks).IsAvailable);
        Assert.False(form.TileOf(StartSection.Electrical).IsAvailable);
        Assert.True(form.TileOf(StartSection.Electrical).BadgeVisible);
        form.Choose(StartSection.Electrical);
        Assert.Null(form.Chosen);
    }
}
