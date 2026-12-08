namespace BlokLab.Web.Services;

/// <summary>Groups of the shortcut help list, in the order of docs/UX.md §2.</summary>
public enum ShortcutGroup
{
    /// <summary>Adding elements to the diagram.</summary>
    Elements,

    /// <summary>Editing the diagram: connecting, moving, deleting, history, clipboard.</summary>
    Editing,

    /// <summary>Zoom, fitting and alternative views.</summary>
    View,

    /// <summary>Solving the diagram.</summary>
    Solving,

    /// <summary>Help.</summary>
    Help,
}
