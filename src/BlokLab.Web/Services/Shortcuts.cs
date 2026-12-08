using BlokLab.Editing;
using Microsoft.JSInterop;

namespace BlokLab.Web.Services;

/// <summary>The shortcut registry of the web app: adds the browser keydown listener (interop.js) to <see cref="ShortcutRegistry"/>.</summary>
public sealed class Shortcuts : ShortcutRegistry, IAsyncDisposable
{
    private DotNetObjectReference<Shortcuts>? _reference;
    private BrowserApi? _browser;

    /// <summary>Attaches or refreshes the browser keydown listener using the current action list.</summary>
    public async ValueTask AttachAsync(BrowserApi browser)
    {
        ArgumentNullException.ThrowIfNull(browser);
        _browser = browser;
        _reference ??= DotNetObjectReference.Create(this);
        try
        {
            await browser.RegisterShortcutsAsync(_reference, Actions);
        }
        catch
        {
            if (_reference is not null)
            {
                _reference.Dispose();
                _reference = null;
            }

            _browser = null;
            throw;
        }
    }

    /// <summary>Called by interop.js for a keydown that matches a registered combination.</summary>
    [JSInvokable]
    public bool OnKeyDown(string key, bool ctrlKey, bool metaKey, bool shiftKey, bool isTextInput) =>
        Dispatch(key, ctrlKey, metaKey, shiftKey, isTextInput);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_reference is null)
        {
            return;
        }

        try
        {
            if (_browser is not null)
            {
                await _browser.UnregisterShortcutsAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // The browser is already gone, so there is no listener left to remove.
        }
        finally
        {
            _reference.Dispose();
            _reference = null;
            _browser = null;
        }
    }
}
