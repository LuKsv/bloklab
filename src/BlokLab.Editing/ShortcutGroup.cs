// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Groups of the shortcut help list, in the order of docs/UX.md §2.</summary>
// Wyliczenie: grupy skrótów w oknie pomocy.
public enum ShortcutGroup
{
    /// <summary>Adding elements to the diagram.</summary>
    // Elementy.
    Elements,

    /// <summary>Editing the diagram: connecting, moving, deleting, history, clipboard.</summary>
    // Edycja.
    Editing,

    /// <summary>Zoom, fitting and alternative views.</summary>
    // Widok.
    View,

    /// <summary>Solving the diagram.</summary>
    // Rozwiązywanie.
    Solving,

    /// <summary>Help.</summary>
    // Pomoc.
    Help,
}
