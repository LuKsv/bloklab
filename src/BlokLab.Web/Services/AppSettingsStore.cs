using Microsoft.JSInterop;

namespace BlokLab.Web.Services;

/// <summary>The current <see cref="AppSettings"/>, loaded from and saved to browser local storage (WEB-017).</summary>
public sealed class AppSettingsStore(BrowserApi browser)
{
    /// <summary>The local storage key.</summary>
    public const string StorageKey = "bloklab.settings";

    /// <summary>The current settings (the defaults until <see cref="LoadAsync"/> has run).</summary>
    public AppSettings Current { get; private set; } = new();

    /// <summary>Raised after the settings changed.</summary>
    public event EventHandler? Changed;

    /// <summary>Reads the saved settings; damaged or missing data gives the defaults.</summary>
    public async Task LoadAsync()
    {
        try
        {
            Current = AppSettingsJson.Read(await browser.GetStorageItemAsync(StorageKey));
        }
        catch (JSException)
        {
            Current = new AppSettings();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Applies a change and saves it; without local storage the change lasts until the page is closed.</summary>
    /// <param name="change">Makes the new settings from the current ones.</param>
    public async Task UpdateAsync(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        Current = change(Current);
        Changed?.Invoke(this, EventArgs.Empty);
        try
        {
            await browser.SetStorageItemAsync(StorageKey, AppSettingsJson.Write(Current));
        }
        catch (JSException)
        {
            // Not remembered after a refresh.
        }
    }
}
