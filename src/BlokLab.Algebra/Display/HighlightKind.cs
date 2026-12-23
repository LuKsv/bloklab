// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>What a <see cref="MathNode.Highlight"/> marks.</summary>
// Typ wyliczeniowy: rodzaj wyróżnienia fragmentu wzoru.
public enum HighlightKind
{
    /// <summary>A part that appeared in this step.</summary>
    // Część, która pojawiła się w tym kroku.
    New,

    /// <summary>A part that was replaced in this step.</summary>
    // Część, która została zastąpiona.
    Replaced,

    /// <summary>A part to which the reader should pay attention.</summary>
    // Część, na którą warto zwrócić uwagę.
    Note,
}
