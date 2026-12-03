using System.Collections.Immutable;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>Builds a <see cref="RichText"/> value in segment order.</summary>
public sealed class RichTextBuilder
{
    private readonly ImmutableArray<RichText.Segment>.Builder _segments = ImmutableArray.CreateBuilder<RichText.Segment>();

    /// <summary>Adds prose.</summary>
    public RichTextBuilder AddText(string text)
    {
        _segments.Add(new RichText.TextSegment(text));
        return this;
    }

    /// <summary>Adds a formula in the requested display mode.</summary>
    public RichTextBuilder AddMath(MathNode node, MathDisplayMode mode = MathDisplayMode.Inline)
    {
        _segments.Add(new RichText.MathSegment(node, mode));
        return this;
    }

    /// <summary>Adds a labeled reference to diagram elements.</summary>
    public RichTextBuilder AddReference(IEnumerable<string> elementIds, string label)
    {
        ArgumentNullException.ThrowIfNull(elementIds);
        ImmutableArray<string> ids = [.. elementIds];
        if (ids.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Element Ids cannot be empty.", nameof(elementIds));
        }

        _segments.Add(new RichText.ReferenceSegment(ids, label));
        return this;
    }

    /// <summary>Adds a labeled reference to one diagram element.</summary>
    public RichTextBuilder AddReference(string elementId, string label) => AddReference([elementId], label);

    /// <summary>Adds emphasized text.</summary>
    public RichTextBuilder AddStrong(string text)
    {
        _segments.Add(new RichText.StrongSegment(text));
        return this;
    }

    /// <summary>Creates an immutable value containing the segments added so far.</summary>
    public RichText Build() => new(_segments.ToImmutable());
}
