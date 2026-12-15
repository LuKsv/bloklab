namespace BlokLab.WinForms.Start;

/// <summary>The sections of the app offered on the start screen (the same as on the website's start page).</summary>
public enum StartSection
{
    /// <summary>Block diagrams: the editor and the solution (drawn and solved in the main window).</summary>
    Blocks,

    /// <summary>Electrical circuits.</summary>
    Electrical,

    /// <summary>Mechanical systems.</summary>
    Mechanical,

    /// <summary>Time characteristics.</summary>
    Time,

    /// <summary>Frequency characteristics.</summary>
    Frequency,

    /// <summary>The Laplace transform: originals, transforms and differential equations (the first card, D23).</summary>
    Laplace,
}
