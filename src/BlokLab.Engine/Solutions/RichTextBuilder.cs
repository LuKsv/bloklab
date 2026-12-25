// Biblioteki: niezmienne tablice i wzory.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>Builds a <see cref="RichText"/> value in segment order.</summary>
// Budowniczy tekstu sformatowanego (metody zwracają budowniczego, żeby łączyć wywołania).
public sealed class RichTextBuilder
{
    // Fragmenty w budowie.
    private readonly ImmutableArray<RichText.Segment>.Builder _segments = ImmutableArray.CreateBuilder<RichText.Segment>();

    /// <summary>Adds prose.</summary>
    // Dodaje zwykły tekst.
    public RichTextBuilder AddText(string text)
    {
        // Fragment tekstu.
        _segments.Add(new RichText.TextSegment(text));
        // Budowniczy.
        return this;
    }

    /// <summary>Adds a formula in the requested display mode.</summary>
    // Dodaje wzór.
    public RichTextBuilder AddMath(MathNode node, MathDisplayMode mode = MathDisplayMode.Inline)
    {
        // Fragment wzoru.
        _segments.Add(new RichText.MathSegment(node, mode));
        // Budowniczy.
        return this;
    }

    /// <summary>Adds a labeled reference to diagram elements.</summary>
    // Dodaje odwołanie do elementów.
    public RichTextBuilder AddReference(IEnumerable<string> elementIds, string label)
    {
        // Lista musi być podana.
        ArgumentNullException.ThrowIfNull(elementIds);
        // Kopia listy.
        ImmutableArray<string> ids = [.. elementIds];
        // Puste identyfikatory są błędem.
        if (ids.Any(string.IsNullOrWhiteSpace))
        {
            // Błąd programu.
            throw new ArgumentException("Element Ids cannot be empty.", nameof(elementIds));
        }

        // Fragment odwołania.
        _segments.Add(new RichText.ReferenceSegment(ids, label));
        // Budowniczy.
        return this;
    }

    /// <summary>Adds a labeled reference to one diagram element.</summary>
    // Odwołanie do jednego elementu.
    public RichTextBuilder AddReference(string elementId, string label) => AddReference([elementId], label);

    /// <summary>Adds emphasized text.</summary>
    // Dodaje pogrubienie.
    public RichTextBuilder AddStrong(string text)
    {
        // Fragment pogrubiony.
        _segments.Add(new RichText.StrongSegment(text));
        // Budowniczy.
        return this;
    }

    /// <summary>Creates an immutable value containing the segments added so far.</summary>
    // Gotowy tekst.
    public RichText Build() => new(_segments.ToImmutable());
}
