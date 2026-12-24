// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>The diagram elements of the reference under the mouse; empty when the mouse left the reference.</summary>
// Dane zdarzenia najechania na odwołanie; dziedziczy po EventArgs.
public sealed class ReferenceHoverEventArgs(ImmutableArray<string> elementIds) : EventArgs
{
    /// <summary>The ids of the referenced elements (empty: nothing to highlight).</summary>
    // Id elementów odwołania.
    public ImmutableArray<string> ElementIds { get; } = elementIds;
}
