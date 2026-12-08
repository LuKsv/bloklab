using System.Collections.Immutable;

namespace BlokLab.WinForms.Formulas;

/// <summary>A reference in laid-out rich text: the diagram elements it points at and where its label was placed.</summary>
public sealed record RichTextReference(ImmutableArray<string> ElementIds, string Label, ImmutableArray<RectangleF> Areas)
{
    /// <summary>Whether <paramref name="point"/> lies on the label.</summary>
    public bool Contains(PointF point) => Areas.Any(area => area.Contains(point));
}
