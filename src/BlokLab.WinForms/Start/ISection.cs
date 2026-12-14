namespace BlokLab.WinForms.Start;

/// <summary>A section of the app (a department: block diagrams, electrical circuits, ...) as the start screen sees it.</summary>
public interface ISection
{
    /// <summary>A short stable id, unique among the sections (e.g. <c>blocks</c>).</summary>
    string Id { get; }

    /// <summary>The Polish name shown on the card.</summary>
    string Title { get; }

    /// <summary>The Polish description (up to two lines) shown on the card.</summary>
    string Description { get; }

    /// <summary>The kind the start screen and its tiles know the section by.</summary>
    StartSection Kind { get; }

    /// <summary>False for a section that is only announced („wkrótce”).</summary>
    bool IsAvailable { get; }

    /// <summary>Makes the main window of the section, or null when the section is not available.</summary>
    Form? CreateWindow();
}
