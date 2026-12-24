// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>A section of the app (a department: block diagrams, electrical circuits, ...) as the start screen sees it.</summary>
// Interfejs działu (każdy dział tworzy swoje okno).
public interface ISection
{
    /// <summary>A short stable id, unique among the sections (e.g. <c>blocks</c>).</summary>
    // Identyfikator.
    string Id { get; }

    /// <summary>The Polish name shown on the card.</summary>
    // Tytuł.
    string Title { get; }

    /// <summary>The Polish description (up to two lines) shown on the card.</summary>
    // Opis.
    string Description { get; }

    /// <summary>The kind the start screen and its tiles know the section by.</summary>
    // Rodzaj działu.
    StartSection Kind { get; }

    /// <summary>False for a section that is only announced („wkrótce”).</summary>
    // Czy dostępny.
    bool IsAvailable { get; }

    /// <summary>Makes the main window of the section, or null when the section is not available.</summary>
    // Tworzy okno działu (albo null).
    Form? CreateWindow();
}
