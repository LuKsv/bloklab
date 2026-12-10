using BlokLab.Editing;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlokLab.Web.Services;

/// <summary>
/// The only place that talks to the browser through <see cref="IJSRuntime"/> (docs/ARCHITECTURE.md §7).
/// Loads the <c>wwwroot/js/interop.js</c> module on first use.
/// </summary>
public sealed class BrowserApi(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./js/interop.js";
    private IJSObjectReference? _module;
    private Task<IJSObjectReference>? _moduleLoading;

    /// <summary>Gets the rendered size of an element in CSS pixels.</summary>
    public async ValueTask<ElementSize> GetElementSizeAsync(ElementReference element) =>
        await (await GetModuleAsync()).InvokeAsync<ElementSize>("getElementSize", element);

    /// <summary>Captures pointer events for an element until the pointer is released.</summary>
    public async ValueTask CapturePointerAsync(ElementReference element, long pointerId) =>
        await (await GetModuleAsync()).InvokeVoidAsync("capturePointer", element, pointerId);

    /// <summary>Releases pointer capture when the element currently owns it.</summary>
    public async ValueTask ReleasePointerAsync(ElementReference element, long pointerId) =>
        await (await GetModuleAsync()).InvokeVoidAsync("releasePointer", element, pointerId);

    /// <summary>Starts the global keyboard listener with the currently registered shortcut bindings.</summary>
    public async ValueTask RegisterShortcutsAsync(DotNetObjectReference<Shortcuts> reference, IReadOnlyCollection<ShortcutAction> actions) =>
        await (await GetModuleAsync()).InvokeVoidAsync("registerShortcuts", reference, actions);

    /// <summary>Shows frames per second in <paramref name="element"/> (a Debug measuring aid); <paramref name="format"/> has a <c>{0}</c> slot.</summary>
    public async ValueTask StartFrameCounterAsync(ElementReference element, string format) =>
        await (await GetModuleAsync()).InvokeVoidAsync("startFrameCounter", element, format);

    /// <summary>Stops the global keyboard listener.</summary>
    public async ValueTask UnregisterShortcutsAsync() =>
        await (await GetModuleAsync()).InvokeVoidAsync("unregisterShortcuts");

    /// <summary>Puts <paramref name="text"/> on the clipboard; false when the browser refused (no permission, no clipboard).</summary>
    public async Task<bool> CopyTextAsync(string text)
    {
        try
        {
            await (await GetModuleAsync()).InvokeVoidAsync("copyText", text);
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    /// <summary>Reads text from the clipboard, or null when the browser refused access.</summary>
    public async Task<string?> ReadTextAsync()
    {
        try
        {
            return await (await GetModuleAsync()).InvokeAsync<string>("readText");
        }
        catch (JSException)
        {
            return null;
        }
    }


    /// <summary>
    /// Opens the content of <paramref name="element"/> in a print window (the browser's "Save as PDF" writes the file).
    /// Best effort: false when the browser blocked the window or cannot print.
    /// </summary>
    public async Task<bool> PrintElementAsync(ElementReference element, string title)
    {
        try
        {
            return await (await GetModuleAsync()).InvokeAsync<bool>("printElement", element, title);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return false;
        }
    }
    /// <summary>Downloads a UTF-8 text file through the browser.</summary>
    public async ValueTask DownloadTextAsync(string fileName, string text, string contentType = "text/plain;charset=utf-8") =>
        await (await GetModuleAsync()).InvokeVoidAsync("downloadText", fileName, text, contentType);

    /// <summary>Downloads a byte array through the browser.</summary>
    public async ValueTask DownloadBytesAsync(string fileName, byte[] content, string contentType = "application/octet-stream")
    {
        ArgumentNullException.ThrowIfNull(content);
        await (await GetModuleAsync()).InvokeVoidAsync("downloadBytes", fileName, content, contentType);
    }

    /// <summary>Reads a value from browser local storage, or returns null when the key is absent.</summary>
    public async ValueTask<string?> GetStorageItemAsync(string key) =>
        await (await GetModuleAsync()).InvokeAsync<string?>("getStorageItem", key);

    /// <summary>Stores a value in browser local storage.</summary>
    public async ValueTask SetStorageItemAsync(string key, string value) =>
        await (await GetModuleAsync()).InvokeVoidAsync("setStorageItem", key, value);

    /// <summary>Removes a value from browser local storage.</summary>
    public async ValueTask RemoveStorageItemAsync(string key) =>
        await (await GetModuleAsync()).InvokeVoidAsync("removeStorageItem", key);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync()
    {
        if (_module is not null)
        {
            return _module;
        }

        _moduleLoading ??= js.InvokeAsync<IJSObjectReference>("import", ModulePath).AsTask();
        try
        {
            _module = await _moduleLoading;
            return _module;
        }
        catch
        {
            _moduleLoading = null;
            throw;
        }
    }
}
