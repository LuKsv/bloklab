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

    [Fact]
    public void IndexPage_ShowsALoadingScreenWithAProgressBarDrivenByBlazor()
    {
        // WEB-016: logo, name and a bar filled from --blazor-load-percentage, themed with the --bl-* tokens.
        string html = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.Web/wwwroot/index.html"));
        string css = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.Web/wwwroot/css/app.css"));

        Assert.Contains("class=\"loading-screen\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"loading-bar-fill\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"loading-progress-text\"", html, StringComparison.Ordinal);
        Assert.Contains("width: var(--blazor-load-percentage, 0%)", css, StringComparison.Ordinal);
        Assert.Contains("var(--blazor-load-percentage-text,", css, StringComparison.Ordinal);
    }
}
