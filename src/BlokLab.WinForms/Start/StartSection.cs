// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>The sections of the app offered on the start screen (the same as on the website's start page).</summary>
// Wyliczenie: rodzaj działu.
public enum StartSection
{
    /// <summary>Block diagrams: the editor and the solution (drawn and solved in the main window).</summary>
    // Schematy blokowe.
    Blocks,

    /// <summary>Electrical circuits.</summary>
    // Układy elektryczne.
    Electrical,

    /// <summary>Mechanical systems.</summary>
    // Układy mechaniczne.
    Mechanical,

    /// <summary>Time characteristics.</summary>
    // Odpowiedź czasowa.
    Time,

    /// <summary>Frequency characteristics.</summary>
    // Częstotliwość.
    Frequency,

    /// <summary>The Laplace transform: originals, transforms and differential equations (the first card, D23).</summary>
    // Laplace.
    Laplace,
}
