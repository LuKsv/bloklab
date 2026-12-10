using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.Theming;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class SettingsTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;
    private string? _written;

    public SettingsTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddScoped<AppSettingsStore>();
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        _module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
    }

    [Fact]
    public async Task Defaults_WhenNothingIsSaved()
    {
        AppSettingsStore store = Services.GetRequiredService<AppSettingsStore>();

        await store.LoadAsync();

        Assert.Equal(new AppSettings(), store.Current);
        Assert.True(store.Current.ShowGrid);
        Assert.Equal(',', store.Current.SeparatorChar);
    }

    [Fact]
    public void Json_RoundTripsEverySetting_AndReadsDamagedTextAsDefaults()
    {
        AppSettings changed = new(ThemeMode.Dark, SumStyle.FilledField, DecimalSeparator.Dot, Decimals: true, ShowGrid: false);

        string json = AppSettingsJson.Write(changed);

        Assert.Equal(changed, AppSettingsJson.Read(json));
        Assert.Contains("\"theme\":\"Dark\"", json, StringComparison.Ordinal);
        Assert.Equal(new AppSettings(), AppSettingsJson.Read("{ nie json"));
        Assert.Equal(new AppSettings(), AppSettingsJson.Read(null));
        Assert.Equal(new AppSettings(), AppSettingsJson.Read("  "));
    }

    [Fact]
    public async Task Update_SavesToLocalStorage_AndLoadReadsItBack()
    {
        BunitContext other = new();
        other.Services.AddScoped<BrowserApi>();
        other.Services.AddScoped<AppSettingsStore>();
        Bunit.BunitJSModuleInterop module = other.JSInterop.SetupModule("./js/interop.js");
        string? saved = null;
        module.SetupVoid("setStorageItem", invocation => { saved = (string)invocation.Arguments[1]!; return true; }).SetVoidResult();
        module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        await other.Services.GetRequiredService<AppSettingsStore>().UpdateAsync(settings => settings with { Theme = ThemeMode.Light, ShowGrid = false, Decimals = true });
        Assert.NotNull(saved);

        // A new "visit": the saved text comes back from storage.
        BunitContext again = new();
        again.Services.AddScoped<BrowserApi>();
        again.Services.AddScoped<AppSettingsStore>();
        again.JSInterop.SetupModule("./js/interop.js").Setup<string?>("getStorageItem", _ => true).SetResult(saved);
        AppSettingsStore store = again.Services.GetRequiredService<AppSettingsStore>();
        await store.LoadAsync();

        Assert.Equal(new AppSettings(ThemeMode.Light, SumStyle.Signs, DecimalSeparator.Comma, Decimals: true, ShowGrid: false), store.Current);
    }

    [Fact]
    public void Page_ShowsTheCurrentSettings_AndSavesAChange()
    {
        _module.SetupVoid("setStorageItem", invocation => { _written = (string)invocation.Arguments[1]!; return true; }).SetVoidResult();
        IRenderedComponent<SettingsPage> page = Render<SettingsPage>();

        Assert.True(page.Find("input[name=theme][value=System]").HasAttribute("checked"));
        Assert.True(page.Find(".settings-grid-toggle").HasAttribute("checked"));

        page.Find("input[name=separator][value=Dot]").Change("Dot");
        page.Find(".settings-grid-toggle").Change(false);

        page.WaitForAssertion(() =>
        {
            Assert.NotNull(_written);
            AppSettings saved = AppSettingsJson.Read(_written);
            Assert.Equal(DecimalSeparator.Dot, saved.Separator);
            Assert.False(saved.ShowGrid);
        });
        Assert.True(page.Find("input[name=separator][value=Dot]").HasAttribute("checked"));
    }

    [Fact]
    public void ResetButton_RestoresTheDefaults()
    {
        IRenderedComponent<SettingsPage> page = Render<SettingsPage>();
        page.Find(".settings-grid-toggle").Change(false);
        Assert.False(page.Find(".settings-grid-toggle").HasAttribute("checked"));

        page.Find(".settings-reset").Click();

        page.WaitForAssertion(() => Assert.True(page.Find(".settings-grid-toggle").HasAttribute("checked")));
    }
}
