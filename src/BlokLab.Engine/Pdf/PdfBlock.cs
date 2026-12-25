// Biblioteki: wzory, schemat i rozwiązania.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>One piece of a document that <see cref="PdfFlowComposer"/> puts on pages, top to bottom.</summary>
// Element treści PDF; zamknięta hierarchia rekordów (dziedziczenie).
public abstract record PdfBlock
{
    // Only the nested records derive from PdfBlock.
    private PdfBlock()
    {
    }

    /// <summary>A heading; level 1 is the biggest.</summary>
    // Nagłówek z poziomem.
    public sealed record Heading(string Text, int Level) : PdfBlock;

    /// <summary>A line of plain text (it wraps), grey when muted.</summary>
    // Jedna linia tekstu (może być wyszarzona).
    public sealed record Line(string Text, bool Muted = false) : PdfBlock;

    /// <summary>A paragraph of rich text with inline and block formulas.</summary>
    // Akapit z tekstem sformatowanym.
    public sealed record Prose(RichText Content) : PdfBlock;

    /// <summary>A formula on its own line, centred.</summary>
    // Wzór.
    public sealed record Formula(MathNode Node) : PdfBlock;

    /// <summary>A diagram; the elements and wires with the given ids are drawn in red.</summary>
    // Rysunek schematu z zaznaczonymi elementami.
    public sealed record Picture(Diagram Diagram, IReadOnlySet<string> Highlighted) : PdfBlock;

    /// <summary>
    /// A vector drawing of another kind (a circuit, ELE-020): its size in units and a painter that gets the page, the regular
    /// font, the left and top corner and the scale (points per unit).
    /// </summary>
    // Rysunek wektorowy innego rodzaju: rozmiar i funkcja rysująca.
    public sealed record Drawing(double Width, double Height, Action<PdfPage, PdfFont, double, double, double> Paint) : PdfBlock;
}
