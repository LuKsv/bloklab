using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Pdf;

/// <summary>One piece of a document that <see cref="PdfFlowComposer"/> puts on pages, top to bottom.</summary>
public abstract record PdfBlock
{
    // Only the nested records derive from PdfBlock.
    private PdfBlock()
    {
    }

    /// <summary>A heading; level 1 is the biggest.</summary>
    public sealed record Heading(string Text, int Level) : PdfBlock;

    /// <summary>A line of plain text (it wraps), grey when muted.</summary>
    public sealed record Line(string Text, bool Muted = false) : PdfBlock;

    /// <summary>A paragraph of rich text with inline and block formulas.</summary>
    public sealed record Prose(RichText Content) : PdfBlock;

    /// <summary>A formula on its own line, centred.</summary>
    public sealed record Formula(MathNode Node) : PdfBlock;

    /// <summary>A diagram; the elements and wires with the given ids are drawn in red.</summary>
    public sealed record Picture(Diagram Diagram, IReadOnlySet<string> Highlighted) : PdfBlock;
}
