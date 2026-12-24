// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// Registers editor actions and dispatches matching keyboard shortcuts, without any UI technology.
/// The web app adds the browser listener in a subclass; Windows Forms calls <see cref="Dispatch"/> from its key handler.
/// </summary>
// Rejestr skrótów klawiszowych: rejestracja, pomoc i wywołanie akcji.
public class ShortcutRegistry
{
    // Skróty z akcją (słownik po id).
    private readonly Dictionary<string, RegisteredAction> _registered = new(StringComparer.Ordinal);
    // Skróty tylko opisane (obsługiwane gdzie indziej, np. przez kontrolkę).
    private readonly Dictionary<string, DescribedShortcut> _described = new(StringComparer.Ordinal);
    // Licznik kolejności rejestracji.
    private int _sequence;

    /// <summary>Registered actions, ordered for stable display in the help view.</summary>
    // Zarejestrowane akcje w kolejności rejestracji.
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
    // Wiersze pomocy w kolejności grup i rejestracji.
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
    // Rejestruje skrót z akcją.
    public void Register(
        string id,
        string key,
        string description,
        Action action,
        bool requiresControlOrMeta = false,
        bool requiresShift = false,
        ShortcutGroup group = ShortcutGroup.Editing)
    {
        // Id nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        // Klawisz nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        // Opis nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        // Akcja nie może być null.
        ArgumentNullException.ThrowIfNull(action);
        // To samo id już jest…
        if (_registered.ContainsKey(id) || _described.ContainsKey(id))
        {
            // …błąd.
            throw new ArgumentException($"Skrót „{id}” jest już zarejestrowany.", nameof(id));
        }

        // Opis skrótu.
        ShortcutAction metadata = new(id, key, description, requiresControlOrMeta, requiresShift);
        // Ta sama kombinacja klawiszy już jest…
        if (_registered.Values.Any(item => SameCombination(item.Metadata, metadata)))
        {
            // …błąd.
            throw new ArgumentException("Ten skrót klawiszowy jest już przypisany do innej akcji.", nameof(key));
        }

        // Dodajemy z kolejnym numerem.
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
    // Dodaje skrót tylko do pomocy (bez akcji).
    public void Describe(string id, string keys, string description, ShortcutGroup group)
    {
        // Id nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        // Klawisze nie mogą być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(keys);
        // Opis nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        // To samo id już jest…
        if (_registered.ContainsKey(id) || _described.ContainsKey(id))
        {
            // …błąd.
            throw new ArgumentException($"Skrót „{id}” jest już zarejestrowany.", nameof(id));
        }

        // Dodajemy z kolejnym numerem.
        _described.Add(id, new(keys, description, group, _sequence++));
    }

    /// <summary>Removes a registered action or a described shortcut by id.</summary>
    // Usuwa skrót (z obu słowników; | liczy obie strony).
    public bool Unregister(string id) => _registered.Remove(id) | _described.Remove(id);

    /// <summary>Formats a key combination for display, such as <c>Ctrl+Shift+Z</c> or <c>?</c>.</summary>
    // Tekst skrótu do pomocy, np. Ctrl+Z.
    public static string Display(ShortcutAction action)
    {
        // Skrót nie może być null.
        ArgumentNullException.ThrowIfNull(action);
        // Czy klawisz to znak (nie litera i nie cyfra).
        bool symbol = action.Key.Length == 1 && !char.IsLetterOrDigit(action.Key[0]);
        // Litera wielka.
        string key = action.Key.Length == 1 ? action.Key.ToUpperInvariant() : action.Key;
        // Ctrl+, Shift+ i klawisz.
        return (action.RequiresControlOrMeta ? "Ctrl+" : "")
            + (action.RequiresShift && !symbol ? "Shift+" : "")
            + key;
    }

    /// <summary>Dispatches a keydown event to its registered action, unless focus is in a text field.</summary>
    /// <returns>True when an action ran.</returns>
    // Wywołuje akcję dla naciśniętych klawiszy; zwraca, czy coś obsłużono.
    public bool Dispatch(string key, bool ctrlKey, bool metaKey, bool shiftKey, bool isTextInput)
    {
        // W polu tekstowym…
        if (isTextInput)
        {
            // …skróty nie działają.
            return false;
        }

        // Czy wciśnięto Ctrl albo Cmd.
        bool modifierPressed = ctrlKey || metaKey;
        // Szukamy pasującej akcji.
        RegisteredAction? match = _registered.Values
            .OrderBy(item => item.Metadata.Id, StringComparer.Ordinal)
            .FirstOrDefault(item =>
                string.Equals(item.Metadata.Key, key, StringComparison.OrdinalIgnoreCase)
                && item.Metadata.RequiresControlOrMeta == modifierPressed
                && item.Metadata.RequiresShift == shiftKey);
        // Brak…
        if (match is null)
        {
            // …nic nie obsłużono.
            return false;
        }

        // Wywołujemy akcję.
        match.Action();
        // Obsłużono.
        return true;
    }

    // Czy dwa skróty mają tę samą kombinację klawiszy.
    private static bool SameCombination(ShortcutAction left, ShortcutAction right) =>
        string.Equals(left.Key, right.Key, StringComparison.OrdinalIgnoreCase)
        && left.RequiresControlOrMeta == right.RequiresControlOrMeta
        && left.RequiresShift == right.RequiresShift;

    // Rekord wewnętrzny: skrót z akcją, grupą i numerem.
    private sealed record RegisteredAction(ShortcutAction Metadata, Action Action, ShortcutGroup Group, int Sequence);

    // Rekord wewnętrzny: skrót tylko opisany.
    private sealed record DescribedShortcut(string Keys, string Description, ShortcutGroup Group, int Sequence);
}
