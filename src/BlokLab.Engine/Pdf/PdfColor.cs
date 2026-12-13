namespace BlokLab.Engine.Pdf;

/// <summary>An RGB colour for PDF drawing, each part 0–255.</summary>
public readonly record struct PdfColor(byte R, byte G, byte B)
{
    /// <summary>Black.</summary>
    public static PdfColor Black => new(0, 0, 0);

    /// <summary>White.</summary>
    public static PdfColor White => new(255, 255, 255);

    /// <summary>A grey with the same level in all three parts.</summary>
    public static PdfColor Grey(byte level) => new(level, level, level);
}
