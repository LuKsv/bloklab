// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// One placed piece of laid-out rich text. Coordinates are pixels from the top-left corner of the text:
/// x to the right, the baseline downwards.
/// </summary>
// Abstrakcyjny rekord bazowy: element ułożonego tekstu (słowa albo wzór).
public abstract record RichTextItem
{
    // Only the nested records derive from RichTextItem.
    private RichTextItem()
    {
    }

    /// <summary>
    /// A run of prose with its baseline at (<paramref name="X"/>, <paramref name="Baseline"/>); <paramref name="Reference"/>
    /// is the index in <see cref="LaidOutRichText.References"/> for a reference, otherwise -1.
    /// </summary>
    // Słowa.
    public sealed record Words(string Text, float X, float Baseline, float Size, float Width, RichTextStyle Style, int Reference = -1) : RichTextItem;

    /// <summary>A formula with the left end of its baseline at (<paramref name="X"/>, <paramref name="Baseline"/>).</summary>
    // Wzór.
    public sealed record Formula(MathBox Box, float X, float Baseline, bool Block) : RichTextItem;
}
