using System.Collections.Immutable;

namespace BlokLab.WinForms.Formulas;

/// <summary>Rich text laid out for a width: its size in pixels, the placed pieces and the references.</summary>
public sealed record LaidOutRichText(float Width, float Height, ImmutableArray<RichTextItem> Items, ImmutableArray<RichTextReference> References)
{
    /// <summary>Empty text.</summary>
    public static LaidOutRichText Empty { get; } = new(0, 0, [], []);

    /// <summary>The reference under <paramref name="point"/>, or null.</summary>
    public RichTextReference? ReferenceAt(PointF point) => References.FirstOrDefault(reference => reference.Contains(point));
}
