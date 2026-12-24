// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>The three looks of the program mark (D21).</summary>
// Wyliczenie: styl znaku.
public enum BrandStyle
{
    /// <summary>Blue rounded square with white blocks, for light backgrounds and the icon.</summary>
    // Jasny.
    Light,

    /// <summary>The lighter blue of the dark theme.</summary>
    // Ciemny.
    Dark,

    /// <summary>One colour, no square: blocks and arrow only (print, watermark).</summary>
    // Jednobarwny.
    Mono,
}
