using BlokLab.Web.Pages;
using BlokLab.Web.Services;

namespace BlokLab.Web.Tests.Pages;

public class HomePageTests : BunitContext
{
    [Fact]
    public void ShowsATilePerSection_BlocksIsALink_TheRestAreMarkedSoon()
    {
        IRenderedComponent<HomePage> page = Render<HomePage>();

        Assert.Equal("Wybierz dział", page.Find("h1").TextContent);
        Assert.Equal(AppSection.All.Select(section => section.Id), page.FindAll(".section-tile").Select(tile => tile.GetAttribute("data-section")));
        Assert.Equal("schematy", page.Find(".section-tile[data-section=blocks] a").GetAttribute("href"));
        Assert.Equal(4, page.FindAll(".section-tile-soon").Count);
        Assert.All(page.FindAll(".section-tile-soon"), tile => Assert.Contains("wkrótce", tile.TextContent, StringComparison.Ordinal));
        Assert.Empty(page.FindAll(".section-tile-soon a"));
    }

    [Theory]
    [InlineData("schematy", "blocks")]
    [InlineData("tekst", "blocks")]
    [InlineData("wyrazenie", "blocks")]
    [InlineData("przyklady", "blocks")]
    [InlineData("schematy?x=1", "blocks")]
    [InlineData("", null)]
    [InlineData("pomoc", null)]
    public void AppSection_For_FindsTheSectionOfAnAddress(string path, string? expected)
    {
        Assert.Equal(expected, AppSection.For(path)?.Id);
    }
}
