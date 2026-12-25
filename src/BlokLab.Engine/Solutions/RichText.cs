// Biblioteki: niezmienne tablice, budowanie tekstu i wzory.
using System.Collections.Immutable;
using System.Text;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>Immutable rich text made of prose, formulas, element references and emphasized text.</summary>
// Tekst sformatowany: fragmenty tekstu, wzorów, odwołań i pogrubień.
public sealed class RichText
{
    // Konstruktor z fragmentami.
    internal RichText(ImmutableArray<Segment> segments) => Segments = segments;

    /// <summary>The segments in display order.</summary>
    // Fragmenty.
    public ImmutableArray<Segment> Segments { get; }

    /// <summary>Returns readable Unicode text, with block formulas on separate lines.</summary>
    // Tekst bez formatowania (wzory jako Unicode).
    public string ToPlainText()
    {
        // Wynik.
        StringBuilder text = new();
        // Każdy fragment.
        for (int index = 0; index < Segments.Length; index++)
        {
            // Fragment.
            Segment segment = Segments[index];
            // Wzór blokowy w osobnej linii.
            if (segment is MathSegment { Mode: MathDisplayMode.Block })
            {
                // Nowa linia przed.
                AddLineBreak(text);
                // Wzór.
                text.Append(UnicodeFormatter.Format(((MathSegment)segment).Node));
                // Gdy nie ostatni.
                if (index + 1 < Segments.Length)
                {
                    // Nowa linia po.
                    AddLineBreak(text);
                }

                // Dalej.
                continue;
            }

            // Tekst fragmentu zależny od rodzaju.
            text.Append(segment switch
            {
                TextSegment plain => plain.Text,
                MathSegment math => UnicodeFormatter.Format(math.Node),
                ReferenceSegment reference => reference.Label,
                StrongSegment strong => strong.Text,
                _ => throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}."),
            });
        }

        // Tekst.
        return text.ToString();
    }

    /// <summary>A rich text segment.</summary>
    // Fragment (klasa bazowa).
    public abstract record Segment;

    /// <summary>Plain prose.</summary>
    // Zwykły tekst.
    public sealed record TextSegment(string Text) : Segment
    {
        /// <summary>The text.</summary>
        // Tekst nie może być pusty (null).
        public string Text { get; init; } = Text ?? throw new ArgumentNullException(nameof(Text));
    }

    /// <summary>A formula shown inline or on its own line.</summary>
    // Wzór z trybem.
    public sealed record MathSegment(MathNode Node, MathDisplayMode Mode) : Segment
    {
        /// <summary>The formula display tree.</summary>
        // Wzór musi być podany.
        public MathNode Node { get; init; } = Node ?? throw new ArgumentNullException(nameof(Node));
    }

    /// <summary>A labeled reference that can highlight one or more diagram elements.</summary>
    // Odwołanie do elementów schematu z podpisem.
    public sealed record ReferenceSegment(ImmutableArray<string> ElementIds, string Label) : Segment
    {
        /// <summary>Referenced diagram element Ids.</summary>
        // Lista elementów musi być utworzona.
        public ImmutableArray<string> ElementIds { get; init; } = ElementIds.IsDefault
            ? throw new ArgumentException("Element Ids must be initialized.", nameof(ElementIds))
            : ElementIds;

        /// <summary>Visible text for the reference.</summary>
        // Podpis musi być podany.
        public string Label { get; init; } = Label ?? throw new ArgumentNullException(nameof(Label));
    }

    /// <summary>Text emphasized as strong.</summary>
    // Pogrubiony tekst.
    public sealed record StrongSegment(string Text) : Segment
    {
        /// <summary>The emphasized text.</summary>
        // Tekst musi być podany.
        public string Text { get; init; } = Text ?? throw new ArgumentNullException(nameof(Text));
    }

    // Dodaje nową linię, gdy tekst nie kończy się nią.
    private static void AddLineBreak(StringBuilder text)
    {
        // Tekst niepusty bez nowej linii.
        if (text.Length > 0 && text[^1] != '\n')
        {
            // Nowa linia.
            text.Append('\n');
        }
    }
}
