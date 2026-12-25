// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>An RGB colour for PDF drawing, each part 0–255.</summary>
// Kolor RGB (0–255).
public readonly record struct PdfColor(byte R, byte G, byte B)
{
    /// <summary>Black.</summary>
    // Czarny.
    public static PdfColor Black => new(0, 0, 0);

    /// <summary>White.</summary>
    // Biały.
    public static PdfColor White => new(255, 255, 255);

    /// <summary>A grey with the same level in all three parts.</summary>
    // Szary o podanej jasności.
    public static PdfColor Grey(byte level) => new(level, level, level);
}
