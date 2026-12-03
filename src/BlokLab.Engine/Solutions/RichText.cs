using System.Collections.Immutable;
using System.Text;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>Immutable rich text made of prose, formulas, element references and emphasized text.</summary>
public sealed class RichText
{
    internal RichText(ImmutableArray<Segment> segments) => Segments = segments;

    /// <summary>The segments in display order.</summary>
    public ImmutableArray<Segment> Segments { get; }

    /// <summary>Returns readable Unicode text, with block formulas on separate lines.</summary>
    public string ToPlainText()
    {
        StringBuilder text = new();
        for (int index = 0; index < Segments.Length; index++)
        {
            Segment segment = Segments[index];
            if (segment is MathSegment { Mode: MathDisplayMode.Block })
            {
                AddLineBreak(text);
                text.Append(UnicodeFormatter.Format(((MathSegment)segment).Node));
                if (index + 1 < Segments.Length)
                {
                    AddLineBreak(text);
                }

                continue;
            }

            text.Append(segment switch
            {
                TextSegment plain => plain.Text,
                MathSegment math => UnicodeFormatter.Format(math.Node),
                ReferenceSegment reference => reference.Label,
                StrongSegment strong => strong.Text,
                _ => throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}."),
            });
        }

        return text.ToString();
    }

    /// <summary>A rich text segment.</summary>
    public abstract record Segment;

    /// <summary>Plain prose.</summary>
    public sealed record TextSegment(string Text) : Segment
    {
        /// <summary>The text.</summary>
        public string Text { get; init; } = Text ?? throw new ArgumentNullException(nameof(Text));
    }

    /// <summary>A formula shown inline or on its own line.</summary>
    public sealed record MathSegment(MathNode Node, MathDisplayMode Mode) : Segment
    {
        /// <summary>The formula display tree.</summary>
        public MathNode Node { get; init; } = Node ?? throw new ArgumentNullException(nameof(Node));
    }

    /// <summary>A labeled reference that can highlight one or more diagram elements.</summary>
    public sealed record ReferenceSegment(ImmutableArray<string> ElementIds, string Label) : Segment
    {
        /// <summary>Referenced diagram element Ids.</summary>
        public ImmutableArray<string> ElementIds { get; init; } = ElementIds.IsDefault
            ? throw new ArgumentException("Element Ids must be initialized.", nameof(ElementIds))
            : ElementIds;

        /// <summary>Visible text for the reference.</summary>
        public string Label { get; init; } = Label ?? throw new ArgumentNullException(nameof(Label));
    }

    /// <summary>Text emphasized as strong.</summary>
    public sealed record StrongSegment(string Text) : Segment
    {
        /// <summary>The emphasized text.</summary>
        public string Text { get; init; } = Text ?? throw new ArgumentNullException(nameof(Text));
    }

    private static void AddLineBreak(StringBuilder text)
    {
        if (text.Length > 0 && text[^1] != '\n')
        {
            text.Append('\n');
        }
    }
}
