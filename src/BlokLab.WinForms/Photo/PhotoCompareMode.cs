// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>How the photo is shown next to the recognised diagram.</summary>
// Wyliczenie: tryb porównania zdjęcia ze schematem.
public enum PhotoCompareMode
{
    /// <summary>The photo is not shown.</summary>
    // Wyłączone.
    Off,

    /// <summary>The photo, half transparent, under the diagram on the canvas.</summary>
    // Nałożone.
    Overlay,

    /// <summary>The photo in a panel beside the canvas.</summary>
    // Obok siebie.
    SideBySide,
}
