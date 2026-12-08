using System.Collections.Immutable;

namespace BlokLab.WinForms.Formulas;

/// <summary>The diagram elements of the reference under the mouse; empty when the mouse left the reference.</summary>
public sealed class ReferenceHoverEventArgs(ImmutableArray<string> elementIds) : EventArgs
{
    /// <summary>The ids of the referenced elements (empty: nothing to highlight).</summary>
    public ImmutableArray<string> ElementIds { get; } = elementIds;
}
