// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>One page of a PDF that is a single JPEG picture filling the whole page.</summary>
/// <param name="Jpeg">The JPEG bytes of the picture.</param>
/// <param name="PixelWidth">Width of the picture in pixels.</param>
/// <param name="PixelHeight">Height of the picture in pixels.</param>
// Strona-obraz: bajty JPEG i rozmiar w pikselach.
public sealed record PdfImagePage(byte[] Jpeg, int PixelWidth, int PixelHeight);
