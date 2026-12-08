using System.Collections.Immutable;
using Microsoft.JSInterop;

namespace BlokLab.Web.Services;

/// <summary>Registers editor actions and dispatches matching keyboard shortcuts.</summary>
public sealed class Shortcuts : IAsyncDisposable
{
    private readonly Dictionary<string, RegisteredAction> _registered = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DescribedShortcut> _described = new(StringComparer.Ordinal);
    private int _sequence;
    private DotNetObjectReference<Shortcuts>? _reference;
    private BrowserApi? _browser;

    /// <summary>Registered actions, ordered for stable display in the help view.</summary>
    public ImmutableArray<ShortcutAction> Actions => [.. _registered.Values
        .Select(item => item.Metadata)
        .OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
        .ThenBy(item => item.RequiresControlOrMeta)
        .ThenBy(item => item.RequiresShift)
        .ThenBy(item => item.Id, StringComparer.Ordinal)];

    /// <summary>
    /// Lines of the shortcut help: registered actions and described keys, ordered by group and then by registration.
    /// Lines of one group with the same description are merged, e.g. <c>Ctrl+Y / Ctrl+Shift+Z</c>.
    /// </summary>
    public ImmutableArray<ShortcutHelpItem> Help => [.. _registered.Values
        .Select(item => (item.Group, Keys: Display(item.Metadata), item.Metadata.Description, item.Sequence))
        .Concat(_described.Values.Select(item => (item.Group, item.Keys, item.Description, item.Sequence)))
        .GroupBy(item => (item.Group, item.Description))
        .Select(lines => (
            Group: lines.Key.Group,
            Sequence: lines.Min(line => line.Sequence),
            Item: new ShortcutHelpItem(
                lines.Key.Group,
                string.Join(" / ", lines.OrderBy(line => line.Sequence).Select(line => line.Keys)),
                lines.Key.Description)))
        .OrderBy(line => line.Group)
        .ThenBy(line => line.Sequence)
        .Select(line => line.Item)];

    /// <summary>Registers an action and its keyboard combination.</summary>
    public void Register(
        string id,
        string key,
        string description,
        Action action,
        bool requiresControlOrMeta = false,
        bool requiresShift = false,
        ShortcutGroup group = ShortcutGroup.Editing)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(action);
        if (_registered.ContainsKey(id) || _described.ContainsKey(id))
        {
            throw new ArgumentException($"Skrót „{id}” jest już zarejestrowany.", nameof(id));
        }

        ShortcutAction metadata = new(id, key, description, requiresControlOrMeta, requiresShift);
        if (_registered.Values.Any(item => SameCombination(item.Metadata, metadata)))
        {
            throw new ArgumentException("Ten skrót klawiszowy jest już przypisany do innej akcji.", nameof(key));
        }

        _registered.Add(id, new(metadata, action, group, _sequence++));
    }

    /// <summary>
    /// Adds a help line for keys a component handles itself (for example the canvas, which reacts only when focused).
    /// Described keys are not dispatched by this registry.
    /// </summary>
    /// <param name="id">Stable id, removed with <see cref="Unregister"/>.</param>
    /// <param name="keys">Keys as displayed, such as <c>Delete</c>.</param>
    /// <param name="description">Polish description of the action.</param>
    /// <param name="group">Help group.</param>
    public void Describe(string id, string keys, string description, ShortcutGroup group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(keys);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (_registered.ContainsKey(id) || _described.ContainsKey(id))
        {
            throw new ArgumentException($"Skrót „{id}” jest już zarejestrowany.", nameof(id));
        }

        _described.Add(id, new(keys, description, group, _sequence++));
    }

    /// <summary>Removes a registered action or a described shortcut by id.</summary>
    public bool Unregister(string id) => _registered.Remove(id) | _described.Remove(id);

    /// <summary>Formats a key combination for display, such as <c>Ctrl+Shift+Z</c> or <c>?</c>.</summary>
    public static string Display(ShortcutAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        bool symbol = action.Key.Length == 1 && !char.IsLetterOrDigit(action.Key[0]);
        string key = action.Key.Length == 1 ? action.Key.ToUpperInvariant() : action.Key;
        return (action.RequiresControlOrMeta ? "Ctrl+" : "")
            + (action.RequiresShift && !symbol ? "Shift+" : "")
            + key;
    }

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

    private sealed record RegisteredAction(ShortcutAction Metadata, Action Action, ShortcutGroup Group, int Sequence);

    private sealed record DescribedShortcut(string Keys, string Description, ShortcutGroup Group, int Sequence);
}
