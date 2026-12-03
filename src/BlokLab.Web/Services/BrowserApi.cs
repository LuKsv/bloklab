using Microsoft.JSInterop;

namespace BlokLab.Web.Services;

/// <summary>
/// The only place that talks to the browser through <see cref="IJSRuntime"/> (docs/ARCHITECTURE.md §7).
/// For now only the clipboard, through the browser's own <c>navigator.clipboard</c>; WEB-009 adds the
/// <c>wwwroot/js/interop.js</c> module and the remaining functions.
/// </summary>
public sealed class BrowserApi(IJSRuntime js)
{
    /// <summary>Puts <paramref name="text"/> on the clipboard; false when the browser refused (no permission, no clipboard).</summary>
    public async Task<bool> CopyTextAsync(string text)
    {
        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", text);
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }
}
