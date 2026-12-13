namespace BlokLab.WinForms.Photo;

/// <summary>How the photo is shown next to the recognised diagram.</summary>
public enum PhotoCompareMode
{
    /// <summary>The photo is not shown.</summary>
    Off,

    /// <summary>The photo, half transparent, under the diagram on the canvas.</summary>
    Overlay,

    /// <summary>The photo in a panel beside the canvas.</summary>
    SideBySide,
}
