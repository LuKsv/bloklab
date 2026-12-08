namespace BlokLab.Web.Tests.Hosting;

/// <summary>The static page that starts the app (wwwroot/index.html).</summary>
public sealed class IndexPageTests
{
    [Fact]
    public void IndexPage_LinksGlobalAndComponentStyles()
    {
        // Without the bundle of the components' *.razor.css files the canvas is black and the palette icons are huge.
        string html = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.Web/wwwroot/index.html"));

        Assert.Contains("href=\"css/app.css\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"BlokLab.Web.styles.css\"", html, StringComparison.Ordinal);
    }
}
