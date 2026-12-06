using System.Collections.Immutable;
using Microsoft.JSInterop;

namespace BlokLab.Web.Services;

/// <summary>Registers editor actions and dispatches matching keyboard shortcuts.</summary>
public sealed class Shortcuts : IAsyncDisposable
{
    private readonly Dictionary<string, RegisteredAction> _registered = new(StringComparer.Ordinal);
    private DotNetObjectReference<Shortcuts>? _reference;
    private BrowserApi? _browser;

    /// <summary>Registered actions, ordered for stable display in the help view.</summary>
    public ImmutableArray<ShortcutAction> Actions => [.. _registered.Values
        .Select(item => item.Metadata)
        .OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
        .ThenBy(item => item.RequiresControlOrMeta)
        .ThenBy(item => item.RequiresShift)
        .ThenBy(item => item.Id, StringComparer.Ordinal)];

    /// <summary>Registers an action and its keyboard combination.</summary>
    public void Register(
        string id,
        string key,
        string description,
        Action action,
        bool requiresControlOrMeta = false,
        bool requiresShift = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(action);
        if (_registered.ContainsKey(id))
        {
            throw new ArgumentException($"Skrót „{id}” jest już zarejestrowany.", nameof(id));
        }

        ShortcutAction metadata = new(id, key, description, requiresControlOrMeta, requiresShift);
        if (_registered.Values.Any(item => SameCombination(item.Metadata, metadata)))
        {
            throw new ArgumentException("Ten skrót klawiszowy jest już przypisany do innej akcji.", nameof(key));
        }

        _registered.Add(id, new(metadata, action));
    }

    /// <summary>Removes a registered action by id.</summary>
    public bool Unregister(string id) => _registered.Remove(id);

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

    /// <summary>Dispatches a keydown event to its registered action, unless focus is in a text field.</summary>
    [JSInvokable]
    public bool OnKeyDown(string key, bool ctrlKey, bool metaKey, bool shiftKey, bool isTextInput)
    {
        if (isTextInput)
        {
            return false;
        }

        bool modifierPressed = ctrlKey || metaKey;
        RegisteredAction? match = _registered.Values
            .OrderBy(item => item.Metadata.Id, StringComparer.Ordinal)
            .FirstOrDefault(item =>
                string.Equals(item.Metadata.Key, key, StringComparison.OrdinalIgnoreCase)
                && item.Metadata.RequiresControlOrMeta == modifierPressed
                && item.Metadata.RequiresShift == shiftKey);
        if (match is null)
        {
            return false;
        }

        match.Action();
        return true;
    }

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

    private static bool SameCombination(ShortcutAction left, ShortcutAction right) =>
        string.Equals(left.Key, right.Key, StringComparison.OrdinalIgnoreCase)
        && left.RequiresControlOrMeta == right.RequiresControlOrMeta
        && left.RequiresShift == right.RequiresShift;

    private sealed record RegisteredAction(ShortcutAction Metadata, Action Action);
}
